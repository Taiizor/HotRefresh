using System.Net.WebSockets;
using BlazorHotRefresh.Core.Models;

namespace BlazorHotRefresh.Core.Interfaces;

public interface IHotRefreshService
{
    Task BroadcastRefreshAsync(RefreshMessage message);
    Task RegisterClientAsync(string connectionId, WebSocket webSocket);
    Task UnregisterClientAsync(string connectionId);
}
