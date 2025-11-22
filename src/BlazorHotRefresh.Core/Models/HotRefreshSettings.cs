namespace BlazorHotRefresh.Core.Models;

public class HotRefreshSettings
{
    public string Project { get; set; } = string.Empty;
    public List<string> Watch { get; set; } = new()
    {
        "**/*.razor",
        "**/*.cs",
        "wwwroot/**/*.css"
    };
    public List<string> Ignore { get; set; } = new()
    {
        "bin/**",
        "obj/**"
    };
    public string LogLevel { get; set; } = "info";
    public int FullPageReloadDelayMs { get; set; } = 200;
    public string WebSocketEndpoint { get; set; } = "/_blazor_hotrefresh";
}
