using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using BlazorHotRefresh.Server.Services;

namespace BlazorHotRefresh.Server.Middleware;

public class HotRefreshMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<HotRefreshMiddleware> _logger;
    private readonly string _endpoint;

    public HotRefreshMiddleware(RequestDelegate next, ILogger<HotRefreshMiddleware> logger, string endpoint = "/_blazor_hotrefresh")
    {
        _next = next;
        _logger = logger;
        _endpoint = endpoint;
    }

    public async Task InvokeAsync(HttpContext context, HotRefreshService hotRefreshService)
    {
        if (context.Request.Path == _endpoint)
        {
            if (context.WebSockets.IsWebSocketRequest)
            {
                var webSocket = await context.WebSockets.AcceptWebSocketAsync();
                var connectionId = Guid.NewGuid().ToString();
                
                _logger.LogInformation("[HotRefresh] WebSocket connection established: {ConnectionId}", connectionId);
                
                await hotRefreshService.RegisterClientAsync(connectionId, webSocket);

                try
                {
                    await ReceiveMessagesAsync(webSocket, connectionId, hotRefreshService);
                }
                finally
                {
                    await hotRefreshService.UnregisterClientAsync(connectionId);
                    
                    if (webSocket.State != WebSocketState.Closed)
                    {
                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
                    }
                    
                    webSocket.Dispose();
                }
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsync("WebSocket connection required");
            }
        }
        else
        {
            await _next(context);
        }
    }

    private async Task ReceiveMessagesAsync(WebSocket webSocket, string connectionId, HotRefreshService hotRefreshService)
    {
        var buffer = new byte[1024 * 4];
        
        while (webSocket.State == WebSocketState.Open)
        {
            try
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger.LogInformation("[HotRefresh] Client requested close: {ConnectionId}", connectionId);
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    _logger.LogDebug("[HotRefresh] Received message from {ConnectionId}: {Message}", connectionId, message);
                    
                    try
                    {
                        var refreshMessage = System.Text.Json.JsonSerializer.Deserialize<BlazorHotRefresh.Core.Models.RefreshMessage>(message);
                        if (refreshMessage != null && refreshMessage.Type == "refresh")
                        {
                            _logger.LogInformation("[HotRefresh] Broadcasting refresh message: {FilePath}", refreshMessage.FilePath);
                            await hotRefreshService.BroadcastRefreshAsync(refreshMessage);
                        }
                    }
                    catch (System.Text.Json.JsonException ex)
                    {
                        _logger.LogWarning(ex, "[HotRefresh] Failed to parse message as RefreshMessage");
                    }
                }
            }
            catch (WebSocketException ex)
            {
                _logger.LogWarning(ex, "[HotRefresh] WebSocket error for connection {ConnectionId}", connectionId);
                break;
            }
        }
    }
}
