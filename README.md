# Blazor Hot Refresh++ 🔥

A development-time tooling for Blazor projects that brings a React Fast Refresh-like experience to Blazor WebAssembly applications.

## Overview

Blazor Hot Refresh++ is an MVP (Minimum Viable Product) that enables automatic code change detection and live updates in Blazor applications without full application restarts.

### Features (MVP)

✅ Automatic file change detection (`.razor`, `.cs`, `.css`)  
✅ WebSocket-based live updates  
✅ Developer-friendly visual overlay  
✅ Easy integration with minimal setup  
✅ Development-only (safe for production builds)  
✅ Cross-platform CLI tool  

## Quick Start

### 1. Installation

Add the NuGet packages to your Blazor project:

```bash
# In your Blazor WASM Server project
dotnet add package BlazorHotRefresh.Server

# In your Blazor WASM Client project  
dotnet add package BlazorHotRefresh.Client
```

### 2. Server Setup

Update your `Program.cs` in the server project:

```csharp
using BlazorHotRefresh.Server;

var builder = WebApplication.CreateBuilder(args);

// Add Hot Refresh services (development only)
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddBlazorHotRefresh();
}

var app = builder.Build();

// Enable Hot Refresh middleware (development only)
if (app.Environment.IsDevelopment())
{
    app.UseBlazorHotRefresh();
}

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

app.Run();
```

### 3. Client Setup

Add the Hot Refresh script to your `index.html`:

```html
<body>
    <!-- Your Blazor app -->
    <div id="app">...</div>
    
    <!-- Blazor script -->
    <script src="_framework/blazor.webassembly.js"></script>
    
    <!-- Hot Refresh script (add this) -->
    <script src="_content/BlazorHotRefresh.Client/blazor-hotrefresh.js"></script>
    <script>
        // Initialize Hot Refresh when Blazor is ready
        // Note: Blazor auto-starts in .NET 8+, no need to call Blazor.start()
        if (location.hostname === "localhost" || location.hostname === "127.0.0.1") {
            window.BlazorHotRefresh.init({
                endpoint: "/_blazor_hotrefresh",
                overlay: true
            });
        }
    </script>
</body>
```

### 4. Run the CLI Watcher

**Important:** Make sure the `--server-url` port matches your server's port. Check your `launchSettings.json` for the correct port (default is usually 5122 for http or 7001 for https).

**For HTTP (recommended for development):**
```bash
cd src/BlazorHotRefresh.Cli
dotnet run -- watch --project /path/to/your/Client.csproj --server-url ws://localhost:5122/_blazor_hotrefresh
```

**For HTTPS:**
```bash
cd src/BlazorHotRefresh.Cli
dotnet run -- watch --project /path/to/your/Client.csproj --server-url wss://localhost:7001/_blazor_hotrefresh
```

**Note:** The CLI includes automatic reconnection logic. If the WebSocket connection drops (common with `wss://` due to certificate validation), it will automatically attempt to reconnect and resend messages.

Or if you're in your project directory with a single `.csproj` file:

```bash
dotnet run --project /path/to/BlazorHotRefresh.Cli/BlazorHotRefresh.Cli.csproj -- watch
```

### 5. Start Your Blazor App

```bash
cd examples/BlazorWasmExample/BlazorWasmExample.Server
dotnet run
```

Now open your browser to `http://localhost:5000` and start editing your `.razor`, `.cs`, or `.css` files!

## How It Works

```
┌─────────────────┐
│  File System    │
│  (.razor, .cs)  │
└────────┬────────┘
         │ Change detected
         ▼
┌─────────────────┐
│  CLI Watcher    │
│  (File Monitor) │
└────────┬────────┘
         │ Trigger build
         ▼
┌─────────────────┐
│  dotnet build   │
└────────┬────────┘
         │ Build complete
         ▼
┌─────────────────┐
│  WebSocket      │
│  Server         │
└────────┬────────┘
         │ Broadcast refresh
         ▼
┌─────────────────┐
│  Browser        │
│  (Client JS)    │
└────────┬────────┘
         │ Reload page
         ▼
┌─────────────────┐
│  Updated UI     │
└─────────────────┘
```

## Configuration

You can create a `hotrefresh.settings.json` file in your project root:

```json
{
  "project": "YourProject.Client.csproj",
  "watch": [
    "**/*.razor",
    "**/*.cs",
    "wwwroot/**/*.css"
  ],
  "ignore": [
    "bin/**",
    "obj/**"
  ],
  "logLevel": "info",
  "fullPageReloadDelayMs": 200,
  "webSocketEndpoint": "/_blazor_hotrefresh"
}
```

Then use it with:

```bash
dotnet run --project /path/to/BlazorHotRefresh.Cli/BlazorHotRefresh.Cli.csproj -- watch --config hotrefresh.settings.json
```

## Example Project

Check out the `examples/BlazorWasmExample` directory for a complete working example.

To run the example:

```bash
# Terminal 1 - Start the server
cd examples/BlazorWasmExample/BlazorWasmExample.Server
dotnet run

# Terminal 2 - Start the CLI watcher
cd src/BlazorHotRefresh.Cli
dotnet run -- watch --project ../../examples/BlazorWasmExample/BlazorWasmExample.Client/BlazorWasmExample.Client.csproj
```

Then open `http://localhost:5000` in your browser and start editing files!

## CLI Commands

### watch

Watch for file changes and trigger hot refresh.

```bash
dotnet run --project /path/to/BlazorHotRefresh.Cli/BlazorHotRefresh.Cli.csproj -- watch [options]
```

**Options:**

- `-p, --project <path>` - Path to the `.csproj` file to watch
- `-c, --config <path>` - Path to `hotrefresh.settings.json` configuration file
- `-s, --server-url <url>` - WebSocket server URL (default: `ws://localhost:5000/_blazor_hotrefresh`)

## Architecture

### Projects

- **BlazorHotRefresh.Core** - Shared models and interfaces
- **BlazorHotRefresh.Server** - WebSocket middleware and services
- **BlazorHotRefresh.Cli** - File watcher and build agent
- **BlazorHotRefresh.Client** - Browser-side JavaScript runtime

### Key Components

1. **FileWatcherService** - Monitors file system for changes
2. **HotRefreshService** - Manages WebSocket connections and broadcasts
3. **HotRefreshMiddleware** - ASP.NET Core middleware for WebSocket endpoint
4. **blazor-hotrefresh.js** - Client-side JavaScript for handling refresh messages

## MVP Completion Criteria

✅ CLI tool watches specified file types  
✅ CLI triggers build on changes  
✅ WebSocket endpoint broadcasts changes  
✅ Client runtime displays overlay on change  
✅ Full page reload on file change  
✅ Example Blazor WASM project included  
✅ README with integration steps  

## Troubleshooting

### WebSocket Connection Issues

**Problem:** "The remote party closed the WebSocket connection without completing the close handshake"

**Solution:** The CLI includes automatic reconnection logic that will detect dropped connections and reconnect automatically. This is common when using `wss://` (secure WebSocket) with self-signed certificates in development.

**Recommendations:**
1. For local development, prefer `ws://` (non-secure) instead of `wss://`
2. The CLI will automatically reconnect if the connection drops
3. Check that your server is running and the port matches your `launchSettings.json`

**Example for HTTP (recommended):**
```bash
dotnet run -- watch --project YourClient.csproj --server-url ws://localhost:5122/_blazor_hotrefresh
```

**Example for HTTPS:**
```bash
dotnet run -- watch --project YourClient.csproj --server-url wss://localhost:7001/_blazor_hotrefresh
```

### Changes Not Detected

Check that:
1. The file you're editing matches the watch patterns
2. The file is not in an ignored directory (bin/obj)
3. The CLI watcher is running

### Build Errors

If builds fail:
1. Check the CLI output for build errors
2. Ensure your project builds successfully with `dotnet build`
3. Check file permissions

## What's NOT in MVP (Future Features)

- ❌ Component-level patching (partial re-render)
- ❌ State preservation across reloads
- ❌ IL-level patching
- ❌ IDE integration (VS/VS Code extensions)
- ❌ Blazor Server support
- ❌ Blazor Hybrid (MAUI) support
- ❌ Production optimizations

## Development

### Building the Solution

```bash
dotnet build
```

### Project Structure

```
HotRefresh/
├── src/
│   ├── BlazorHotRefresh.Core/          # Shared models
│   ├── BlazorHotRefresh.Server/        # Server middleware
│   ├── BlazorHotRefresh.Cli/           # CLI tool
│   └── BlazorHotRefresh.Client/        # Client JS runtime
├── examples/
│   └── BlazorWasmExample/              # Example app
│       ├── BlazorWasmExample.Client/   # WASM client
│       └── BlazorWasmExample.Server/   # Host server
└── README.md
```

## Troubleshooting

### WebSocket Connection Failed

Make sure:
1. Your Blazor app is running with `UseBlazorHotRefresh()` enabled
2. The CLI watcher server URL matches your app's URL
3. You're running on `localhost` (Hot Refresh is disabled on other hosts)

### Changes Not Detected

Check that:
1. The file you're editing matches the watch patterns
2. The file is not in an ignored directory (bin/obj)
3. The CLI watcher is running

### Build Errors

If builds fail:
1. Check the CLI output for build errors
2. Ensure your project builds successfully with `dotnet build`
3. Check file permissions

## Contributing

This is an MVP project. Contributions are welcome! Please see the specification document for the project vision.

## License

MIT License - see LICENSE file for details

## Credits

Created by Taiizor

Inspired by React Fast Refresh and other hot reload tools in the web development ecosystem.
