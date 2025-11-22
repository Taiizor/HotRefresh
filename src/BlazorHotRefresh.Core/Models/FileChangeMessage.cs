namespace BlazorHotRefresh.Core.Models;

public class FileChangeMessage
{
    public string Type { get; set; } = "file-change";
    public string Path { get; set; } = string.Empty;
    public string ChangeKind { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
