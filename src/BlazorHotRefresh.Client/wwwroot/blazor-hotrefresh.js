(function () {
    'use strict';

    window.BlazorHotRefresh = window.BlazorHotRefresh || {};

    let ws = null;
    let config = {
        endpoint: '/_blazor_hotrefresh',
        overlay: true,
        autoReconnect: true,
        reconnectInterval: 3000
    };

    function log(message, ...args) {
        console.log(`%c[BlazorHotRefresh]%c ${message}`, 'color: #0066cc; font-weight: bold', 'color: inherit', ...args);
    }

    function logError(message, ...args) {
        console.error(`%c[BlazorHotRefresh]%c ${message}`, 'color: #cc0000; font-weight: bold', 'color: inherit', ...args);
    }

    function showOverlay(message, filePath) {
        if (!config.overlay) return;

        const overlayId = 'blazor-hotrefresh-overlay';
        let overlay = document.getElementById(overlayId);

        if (!overlay) {
            overlay = document.createElement('div');
            overlay.id = overlayId;
            overlay.style.cssText = `
                position: fixed;
                bottom: 20px;
                right: 20px;
                background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
                color: white;
                padding: 16px 20px;
                border-radius: 8px;
                box-shadow: 0 4px 12px rgba(0, 0, 0, 0.15);
                font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
                font-size: 14px;
                z-index: 999999;
                min-width: 300px;
                animation: slideIn 0.3s ease-out;
                backdrop-filter: blur(10px);
            `;

            const style = document.createElement('style');
            style.textContent = `
                @keyframes slideIn {
                    from {
                        transform: translateX(400px);
                        opacity: 0;
                    }
                    to {
                        transform: translateX(0);
                        opacity: 1;
                    }
                }
                @keyframes slideOut {
                    from {
                        transform: translateX(0);
                        opacity: 1;
                    }
                    to {
                        transform: translateX(400px);
                        opacity: 0;
                    }
                }
            `;
            document.head.appendChild(style);

            document.body.appendChild(overlay);
        }

        overlay.innerHTML = `
            <div style="display: flex; align-items: center; gap: 12px;">
                <div style="font-size: 24px;">🔁</div>
                <div>
                    <div style="font-weight: 600; margin-bottom: 4px;">${message}</div>
                    <div style="font-size: 12px; opacity: 0.9;">Updated: ${filePath}</div>
                    <div style="font-size: 11px; opacity: 0.7; margin-top: 2px;">(full reload – MVP mode)</div>
                </div>
            </div>
        `;

        setTimeout(() => {
            overlay.style.animation = 'slideOut 0.3s ease-out';
            setTimeout(() => {
                if (overlay.parentNode) {
                    overlay.parentNode.removeChild(overlay);
                }
            }, 300);
        }, 3000);
    }

    function connect() {
        const protocol = window.location.protocol === 'https:' ? 'wss:' : 'ws:';
        const wsUrl = `${protocol}//${window.location.host}${config.endpoint}`;

        log('Connecting to', wsUrl);

        try {
            ws = new WebSocket(wsUrl);

            ws.onopen = function () {
                log('Connected to', config.endpoint);
            };

            ws.onmessage = function (event) {
                try {
                    const message = JSON.parse(event.data);
                    log('Message received:', message);

                    if (message.Type === 'refresh' || message.type === 'refresh') {
                        handleRefresh(message);
                    }
                } catch (error) {
                    logError('Error parsing message:', error);
                }
            };

            ws.onerror = function (error) {
                logError('WebSocket error:', error);
            };

            ws.onclose = function () {
                log('Disconnected from server');
                
                if (config.autoReconnect) {
                    log(`Reconnecting in ${config.reconnectInterval / 1000} seconds...`);
                    setTimeout(connect, config.reconnectInterval);
                }
            };
        } catch (error) {
            logError('Failed to create WebSocket:', error);
        }
    }

    function handleRefresh(message) {
        // Support both PascalCase (C# default) and camelCase
        const mode = message.Mode || message.mode;
        const reason = message.Reason || message.reason;
        const filePath = message.FilePath || message.filePath;

        log(`Change detected: ${filePath} (${mode} reload)`);

        if (mode === 'full') {
            showOverlay('Blazor Hot Refresh', filePath);
            
            setTimeout(() => {
                log('Reloading page...');
                window.location.reload();
            }, config.fullPageReloadDelayMs || 200);
        }
    }

    window.BlazorHotRefresh.init = function (options) {
        if (window.location.hostname !== 'localhost' && window.location.hostname !== '127.0.0.1') {
            log('Hot refresh is only available on localhost');
            return;
        }

        config = { ...config, ...options };
        log('Initializing Blazor Hot Refresh++');
        log('Configuration:', config);
        connect();
    };

    window.BlazorHotRefresh.disconnect = function () {
        if (ws) {
            config.autoReconnect = false;
            ws.close();
            ws = null;
            log('Disconnected');
        }
    };

    // Auto-initialize if Blazor is already loaded
    if (window.Blazor) {
        log('Blazor detected, use BlazorHotRefresh.init() to enable hot refresh');
    }
})();
