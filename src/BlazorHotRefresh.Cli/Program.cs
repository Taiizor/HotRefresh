using System.CommandLine;
using System.Text.Json;
using BlazorHotRefresh.Cli.Services;
using BlazorHotRefresh.Core.Models;
using Microsoft.Extensions.Logging;

var rootCommand = new RootCommand("Blazor Hot Refresh++ - Development tool for Blazor projects");

var watchCommand = new Command("watch", "Watch for file changes and trigger hot refresh");

var projectOption = new Option<string>(
    aliases: new[] { "--project", "-p" },
    description: "Path to the .csproj file to watch")
{
    IsRequired = false
};

var configOption = new Option<string>(
    aliases: new[] { "--config", "-c" },
    description: "Path to hotrefresh.settings.json configuration file")
{
    IsRequired = false
};

var serverUrlOption = new Option<string>(
    aliases: new[] { "--server-url", "-s" },
    description: "WebSocket server URL",
    getDefaultValue: () => "ws://localhost:5000/_blazor_hotrefresh");

watchCommand.AddOption(projectOption);
watchCommand.AddOption(configOption);
watchCommand.AddOption(serverUrlOption);

watchCommand.SetHandler(async (string? projectPath, string? configPath, string serverUrl) =>
{
    using var loggerFactory = LoggerFactory.Create(builder =>
    {
        builder.AddConsole();
        builder.SetMinimumLevel(LogLevel.Information);
    });

    var logger = loggerFactory.CreateLogger<Program>();

    // Load settings
    var settings = new HotRefreshSettings();
    if (!string.IsNullOrEmpty(configPath) && File.Exists(configPath))
    {
        var json = await File.ReadAllTextAsync(configPath);
        settings = JsonSerializer.Deserialize<HotRefreshSettings>(json) ?? settings;
        logger.LogInformation("[HotRefresh] Loaded configuration from: {ConfigPath}", configPath);
    }

    // Find project file
    if (string.IsNullOrEmpty(projectPath))
    {
        if (!string.IsNullOrEmpty(settings.Project))
        {
            projectPath = settings.Project;
        }
        else
        {
            var csprojFiles = Directory.GetFiles(Directory.GetCurrentDirectory(), "*.csproj");
            if (csprojFiles.Length == 1)
            {
                projectPath = csprojFiles[0];
            }
            else if (csprojFiles.Length > 1)
            {
                logger.LogError("[HotRefresh] Multiple .csproj files found. Please specify with --project option.");
                return;
            }
            else
            {
                logger.LogError("[HotRefresh] No .csproj file found in current directory.");
                return;
            }
        }
    }

    if (!File.Exists(projectPath))
    {
        logger.LogError("[HotRefresh] Project file not found: {ProjectPath}", projectPath);
        return;
    }

    projectPath = Path.GetFullPath(projectPath);
    logger.LogInformation("[HotRefresh] Watching project: {ProjectPath}", projectPath);
    logger.LogInformation("[HotRefresh] WebSocket server: {ServerUrl}", serverUrl);
    logger.LogInformation("[HotRefresh] Press Ctrl+C to stop...");
    logger.LogInformation("");

    var fileWatcherLogger = loggerFactory.CreateLogger<FileWatcherService>();
    var wsLogger = loggerFactory.CreateLogger<WebSocketClientService>();
    
    var fileWatcher = new FileWatcherService(fileWatcherLogger, settings, projectPath);
    var wsClient = new WebSocketClientService(wsLogger, serverUrl);

    try
    {
        await wsClient.ConnectAsync();
    }
    catch (Exception)
    {
        logger.LogWarning("[HotRefresh] Could not connect to WebSocket server. Will continue watching files.");
        logger.LogWarning("[HotRefresh] Make sure your Blazor app is running with UseBlazorHotRefresh() enabled.");
    }

    fileWatcher.FileChanged += async (sender, fileChangeMessage) =>
    {
        var refreshMessage = new RefreshMessage
        {
            Mode = "full",
            Reason = "file-change",
            FilePath = fileChangeMessage.Path
        };

        await wsClient.SendRefreshMessageAsync(refreshMessage);
    };

    fileWatcher.Start();

    var cts = new CancellationTokenSource();
    Console.CancelKeyPress += (sender, e) =>
    {
        e.Cancel = true;
        cts.Cancel();
    };

    try
    {
        await Task.Delay(Timeout.Infinite, cts.Token);
    }
    catch (TaskCanceledException)
    {
        logger.LogInformation("");
        logger.LogInformation("[HotRefresh] Shutting down...");
    }

    fileWatcher.Stop();
    wsClient.Dispose();

}, projectOption, configOption, serverUrlOption);

rootCommand.AddCommand(watchCommand);

return await rootCommand.InvokeAsync(args);
