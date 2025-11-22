namespace BlazorHotRefresh.Core.Models;

public class RefreshMessage
{
    public string Type { get; set; } = "refresh";
    public string Mode { get; set; } = "full";
    public string Reason { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
