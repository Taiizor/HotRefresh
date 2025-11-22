using System.Diagnostics;
using System.Text.Json;
using BlazorHotRefresh.Core.Models;
using Microsoft.Extensions.Logging;

namespace BlazorHotRefresh.Cli.Services;

public class FileWatcherService
{
    private readonly ILogger<FileWatcherService> _logger;
    private readonly HotRefreshSettings _settings;
    private readonly List<FileSystemWatcher> _watchers = new();
    private readonly HttpClient _httpClient;
    private readonly string _projectPath;
    private DateTime _lastBuildTime = DateTime.MinValue;
    private readonly TimeSpan _buildDebounceTime = TimeSpan.FromMilliseconds(500);

    public event EventHandler<FileChangeMessage>? FileChanged;

    public FileWatcherService(ILogger<FileWatcherService> logger, HotRefreshSettings settings, string projectPath)
    {
        _logger = logger;
        _settings = settings;
        _projectPath = projectPath;
        _httpClient = new HttpClient();
    }

    public void Start()
    {
        var projectDirectory = Path.GetDirectoryName(_projectPath) ?? Directory.GetCurrentDirectory();
        
        _logger.LogInformation("[HotRefresh] Starting file watcher for: {ProjectDirectory}", projectDirectory);
        
        // Watch .razor and .cs files
        var codeWatcher = new FileSystemWatcher(projectDirectory)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.CreationTime
        };
        codeWatcher.Filters.Add("*.razor");
        codeWatcher.Filters.Add("*.cs");
        
        codeWatcher.Changed += OnCodeFileChanged;
        codeWatcher.Created += OnCodeFileChanged;
        codeWatcher.Renamed += OnCodeFileRenamed;
        
        codeWatcher.EnableRaisingEvents = true;
        _watchers.Add(codeWatcher);

        // Watch .css files
        var wwwrootPath = Path.Combine(projectDirectory, "wwwroot");
        if (Directory.Exists(wwwrootPath))
        {
            var cssWatcher = new FileSystemWatcher(wwwrootPath)
            {
                IncludeSubdirectories = true,
                Filter = "*.css",
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.CreationTime
            };
            
            cssWatcher.Changed += OnCssFileChanged;
            cssWatcher.Created += OnCssFileChanged;
            cssWatcher.Renamed += OnCssFileRenamed;
            
            cssWatcher.EnableRaisingEvents = true;
            _watchers.Add(cssWatcher);
        }

        _logger.LogInformation("[HotRefresh] File watcher started. Monitoring {Count} locations.", _watchers.Count);
    }

    private void OnCodeFileChanged(object sender, FileSystemEventArgs e)
    {
        if (ShouldIgnoreFile(e.FullPath))
            return;

        var relativePath = GetRelativePath(e.FullPath);
        var fileType = Path.GetExtension(e.FullPath).TrimStart('.');

        _logger.LogInformation("[HotRefresh] Changed: {RelativePath}", relativePath);

        // Debounce builds
        if ((DateTime.Now - _lastBuildTime) < _buildDebounceTime)
        {
            _logger.LogDebug("[HotRefresh] Debouncing build...");
            return;
        }

        _lastBuildTime = DateTime.Now;

        Task.Run(async () =>
        {
            await BuildProjectAsync();
            
            var message = new FileChangeMessage
            {
                Path = relativePath,
                ChangeKind = e.ChangeType.ToString().ToLowerInvariant(),
                FileType = fileType
            };

            FileChanged?.Invoke(this, message);
        });
    }

    private void OnCssFileChanged(object sender, FileSystemEventArgs e)
    {
        if (ShouldIgnoreFile(e.FullPath))
            return;

        var relativePath = GetRelativePath(e.FullPath);
        
        _logger.LogInformation("[HotRefresh] CSS Changed: {RelativePath}", relativePath);

        var message = new FileChangeMessage
        {
            Path = relativePath,
            ChangeKind = e.ChangeType.ToString().ToLowerInvariant(),
            FileType = "css"
        };

        FileChanged?.Invoke(this, message);
    }

    private void OnCodeFileRenamed(object sender, RenamedEventArgs e)
    {
        if (ShouldIgnoreFile(e.FullPath))
            return;

        var relativePath = GetRelativePath(e.FullPath);
        var fileType = Path.GetExtension(e.FullPath).TrimStart('.');

        _logger.LogInformation("[HotRefresh] Renamed: {OldName} -> {NewName}", e.OldName, e.Name);

        Task.Run(async () =>
        {
            await BuildProjectAsync();
            
            var message = new FileChangeMessage
            {
                Path = relativePath,
                ChangeKind = "renamed",
                FileType = fileType
            };

            FileChanged?.Invoke(this, message);
        });
    }

    private void OnCssFileRenamed(object sender, RenamedEventArgs e)
    {
        if (ShouldIgnoreFile(e.FullPath))
            return;

        var relativePath = GetRelativePath(e.FullPath);
        
        _logger.LogInformation("[HotRefresh] CSS Renamed: {OldName} -> {NewName}", e.OldName, e.Name);

        var message = new FileChangeMessage
        {
            Path = relativePath,
            ChangeKind = "renamed",
            FileType = "css"
        };

        FileChanged?.Invoke(this, message);
    }

    private async Task BuildProjectAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        
        _logger.LogInformation("[HotRefresh] Rebuilding project...");

        try
        {
            var processInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"build \"{_projectPath}\" --no-restore",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(processInfo);
            if (process != null)
            {
                await process.WaitForExitAsync();
                stopwatch.Stop();

                if (process.ExitCode == 0)
                {
                    _logger.LogInformation("[HotRefresh] Build Succeeded ({ElapsedSeconds:F1}s). Notifying browser...", 
                        stopwatch.Elapsed.TotalSeconds);
                }
                else
                {
                    var error = await process.StandardError.ReadToEndAsync();
                    _logger.LogError("[HotRefresh] Build Failed ({ElapsedSeconds:F1}s): {Error}", 
                        stopwatch.Elapsed.TotalSeconds, error);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[HotRefresh] Build error");
        }
    }

    private bool ShouldIgnoreFile(string path)
    {
        var relativePath = GetRelativePath(path);
        
        foreach (var ignorePattern in _settings.Ignore)
        {
            // Simple glob pattern matching for MVP
            // Handles: bin/**, obj/**, *.tmp
            var pattern = ignorePattern.Replace("\\", "/");
            
            if (pattern.EndsWith("/**"))
            {
                // Directory pattern: bin/** matches anything under bin/
                var dirPattern = pattern.Substring(0, pattern.Length - 3);
                if (relativePath.StartsWith(dirPattern + "/") || relativePath == dirPattern)
                {
                    return true;
                }
            }
            else if (pattern.Contains("*"))
            {
                // Wildcard pattern: *.tmp
                var regexPattern = "^" + System.Text.RegularExpressions.Regex.Escape(pattern)
                    .Replace("\\*\\*", ".*")
                    .Replace("\\*", "[^/]*") + "$";
                if (System.Text.RegularExpressions.Regex.IsMatch(relativePath, regexPattern))
                {
                    return true;
                }
            }
            else
            {
                // Exact match
                if (relativePath == pattern || relativePath.StartsWith(pattern + "/"))
                {
                    return true;
                }
            }
        }


        return false;
    }

    private string GetRelativePath(string fullPath)
    {
        var projectDirectory = Path.GetDirectoryName(_projectPath) ?? Directory.GetCurrentDirectory();
        return Path.GetRelativePath(projectDirectory, fullPath).Replace("\\", "/");
    }

    public void Stop()
    {
        foreach (var watcher in _watchers)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        }
        _watchers.Clear();
        _logger.LogInformation("[HotRefresh] File watcher stopped.");
    }
}
