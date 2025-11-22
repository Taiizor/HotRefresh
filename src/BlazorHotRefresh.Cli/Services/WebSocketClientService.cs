using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using BlazorHotRefresh.Core.Models;
using Microsoft.Extensions.Logging;

namespace BlazorHotRefresh.Cli.Services;

public class WebSocketClientService : IDisposable
{
    private readonly ILogger<WebSocketClientService> _logger;
    private ClientWebSocket? _webSocket;
    private readonly string _serverUrl;
    private CancellationTokenSource? _cancellationTokenSource;
    private readonly SemaphoreSlim _reconnectLock = new(1, 1);
    private bool _isDisposed;

    public WebSocketClientService(ILogger<WebSocketClientService> logger, string serverUrl)
    {
        _logger = logger;
        _serverUrl = serverUrl;
    }

    public async Task ConnectAsync()
    {
        await _reconnectLock.WaitAsync();
        try
        {
            _webSocket = new ClientWebSocket();
            
            // Skip certificate validation for localhost development
            if (_serverUrl.StartsWith("wss://localhost", StringComparison.OrdinalIgnoreCase) ||
                _serverUrl.StartsWith("wss://127.0.0.1", StringComparison.OrdinalIgnoreCase))
            {
                _webSocket.Options.RemoteCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors) => true;
            }
            
            _cancellationTokenSource = new CancellationTokenSource();

            var uri = new Uri(_serverUrl);
            await _webSocket.ConnectAsync(uri, _cancellationTokenSource.Token);
            _logger.LogInformation("[HotRefresh] Connected to WebSocket server: {ServerUrl}", _serverUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[HotRefresh] Failed to connect to WebSocket server: {ServerUrl}", _serverUrl);
            throw;
        }
        finally
        {
            _reconnectLock.Release();
        }
    }

    private async Task<bool> EnsureConnectedAsync()
    {
        if (_isDisposed)
            return false;

        if (_webSocket != null && _webSocket.State == WebSocketState.Open)
            return true;

        // Connection is not open, try to reconnect
        _logger.LogWarning("[HotRefresh] WebSocket connection lost. Attempting to reconnect...");
        
        await _reconnectLock.WaitAsync();
        try
        {
            // Double-check after acquiring lock
            if (_webSocket != null && _webSocket.State == WebSocketState.Open)
                return true;

            // Dispose old connection
            _webSocket?.Dispose();
            _cancellationTokenSource?.Dispose();

            // Create new connection
            _webSocket = new ClientWebSocket();
            
            // Skip certificate validation for localhost development
            if (_serverUrl.StartsWith("wss://localhost", StringComparison.OrdinalIgnoreCase) ||
                _serverUrl.StartsWith("wss://127.0.0.1", StringComparison.OrdinalIgnoreCase))
            {
                _webSocket.Options.RemoteCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors) => true;
            }
            
            _cancellationTokenSource = new CancellationTokenSource();

            var uri = new Uri(_serverUrl);
            await _webSocket.ConnectAsync(uri, _cancellationTokenSource.Token);
            
            _logger.LogInformation("[HotRefresh] Reconnected to WebSocket server: {ServerUrl}", _serverUrl);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[HotRefresh] Failed to reconnect to WebSocket server");
            return false;
        }
        finally
        {
            _reconnectLock.Release();
        }
    }

    public async Task SendRefreshMessageAsync(RefreshMessage message)
    {
        if (_isDisposed)
            return;

        // Ensure we're connected before sending
        if (!await EnsureConnectedAsync())
        {
            _logger.LogWarning("[HotRefresh] Cannot send message - unable to establish connection.");
            return;
        }

        try
        {
            var json = JsonSerializer.Serialize(message);
            var bytes = Encoding.UTF8.GetBytes(json);
            var segment = new ArraySegment<byte>(bytes);

            await _webSocket!.SendAsync(segment, WebSocketMessageType.Text, true, _cancellationTokenSource?.Token ?? CancellationToken.None);
            _logger.LogInformation("[HotRefresh] Sent refresh message: {FilePath}", message.FilePath);
        }
        catch (WebSocketException ex)
        {
            _logger.LogError(ex, "[HotRefresh] WebSocket error sending refresh message. Connection may have been closed.");
            
            // Try to reconnect and resend once
            if (await EnsureConnectedAsync())
            {
                try
                {
                    var json = JsonSerializer.Serialize(message);
                    var bytes = Encoding.UTF8.GetBytes(json);
                    var segment = new ArraySegment<byte>(bytes);
                    
                    await _webSocket!.SendAsync(segment, WebSocketMessageType.Text, true, _cancellationTokenSource?.Token ?? CancellationToken.None);
                    _logger.LogInformation("[HotRefresh] Resent refresh message after reconnect: {FilePath}", message.FilePath);
                }
                catch (Exception retryEx)
                {
                    _logger.LogError(retryEx, "[HotRefresh] Failed to resend message after reconnect");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[HotRefresh] Error sending refresh message");
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        
        if (_webSocket != null)
        {
            if (_webSocket.State == WebSocketState.Open)
            {
                try
                {
                    _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client shutting down", CancellationToken.None).Wait(TimeSpan.FromSeconds(2));
                }
                catch
                {
                    // Ignore errors during disposal
                }
            }
            _webSocket.Dispose();
        }
        
        _reconnectLock.Dispose();
    }
}
