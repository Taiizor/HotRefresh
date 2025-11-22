using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using BlazorHotRefresh.Core.Interfaces;
using BlazorHotRefresh.Core.Models;
using Microsoft.Extensions.Logging;

namespace BlazorHotRefresh.Server.Services;

public class HotRefreshService : IHotRefreshService
{
    private readonly ConcurrentDictionary<string, WebSocket> _clients = new();
    private readonly ILogger<HotRefreshService> _logger;

    public HotRefreshService(ILogger<HotRefreshService> logger)
    {
        _logger = logger;
    }

    public Task RegisterClientAsync(string connectionId, WebSocket webSocket)
    {
        _clients.TryAdd(connectionId, webSocket);
        _logger.LogInformation("[HotRefresh] Client connected: {ConnectionId}", connectionId);
        return Task.CompletedTask;
    }

    public Task UnregisterClientAsync(string connectionId)
    {
        _clients.TryRemove(connectionId, out _);
        _logger.LogInformation("[HotRefresh] Client disconnected: {ConnectionId}", connectionId);
        return Task.CompletedTask;
    }

    public async Task BroadcastRefreshAsync(RefreshMessage message)
    {
        var json = JsonSerializer.Serialize(message);
        var buffer = Encoding.UTF8.GetBytes(json);
        var segment = new ArraySegment<byte>(buffer);

        _logger.LogInformation("[HotRefresh] Broadcasting refresh: {FilePath}", message.FilePath);

        var disconnectedClients = new List<string>();

        foreach (var (connectionId, webSocket) in _clients)
        {
            if (webSocket.State == WebSocketState.Open)
            {
                try
                {
                    await webSocket.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[HotRefresh] Error sending message to client {ConnectionId}", connectionId);
                    disconnectedClients.Add(connectionId);
                }
            }
            else
            {
                disconnectedClients.Add(connectionId);
            }
        }

        foreach (var connectionId in disconnectedClients)
        {
            _clients.TryRemove(connectionId, out _);
        }
    }
}
