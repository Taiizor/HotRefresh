# Blazor WASM Example with Hot Refresh++

This is a complete example demonstrating how to integrate Blazor Hot Refresh++ into a Blazor WebAssembly application.

## Project Structure

- **BlazorWasmExample.Client** - Blazor WebAssembly client application
- **BlazorWasmExample.Server** - ASP.NET Core host server with Hot Refresh middleware
- **hotrefresh.settings.json** - Configuration file for the CLI watcher

## Running the Example

### Step 1: Start the Server

Open a terminal and run:

```bash
cd BlazorWasmExample.Server
dotnet run
```

The server will start on `http://localhost:5122` or `https://localhost:7001` (check the console output for the actual port).

### Step 2: Start the CLI Watcher

Open another terminal and run (make sure to use the correct port from Step 1):

```bash
cd ../../src/BlazorHotRefresh.Cli
dotnet run -- watch --project ../../examples/BlazorWasmExample/BlazorWasmExample.Client/BlazorWasmExample.Client.csproj --server-url ws://localhost:5122/_blazor_hotrefresh
```

**Note:** If using HTTPS (port 7001), you'll need to use `wss://localhost:7001/_blazor_hotrefresh` instead.

Or use the configuration file (update the port in the file first):

```bash
cd ../../src/BlazorHotRefresh.Cli
dotnet run -- watch --config ../../examples/BlazorWasmExample/hotrefresh.settings.json
```

### Step 3: Open Browser

Navigate to `http://localhost:5122` or `https://localhost:7001` in your browser (use the same URL the server is running on).

### Step 4: Make Changes!

Try editing these files and watch the magic happen:

1. **Edit a Razor Component**
   - Open `BlazorWasmExample.Client/Pages/Counter.razor`
   - Change the text "Click me" to "Press here"
   - Save the file
   - Watch the browser reload automatically with a nice overlay!

2. **Edit CSS**
   - Open `BlazorWasmExample.Client/wwwroot/css/app.css`
   - Change some colors or styles
   - Save the file
   - See the changes applied immediately!

3. **Edit C# Code**
   - Open `BlazorWasmExample.Client/Pages/Counter.razor`
   - Change the `currentCount` increment from `currentCount++` to `currentCount += 5`
   - Save and watch it rebuild and reload!

## What You'll See

When you make changes, you'll see:

1. **In the CLI Terminal:**
   ```
   [HotRefresh] Changed: Pages/Counter.razor
   [HotRefresh] Rebuilding project...
   [HotRefresh] Build Succeeded (1.2s). Notifying browser...
   ```

2. **In the Browser:**
   - A beautiful gradient overlay appears in the bottom-right corner
   - Shows which file was updated
   - The page automatically refreshes after a short delay

## Integration Details

### Server Configuration (Program.cs)

```csharp
using BlazorHotRefresh.Server;

// Add services
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddBlazorHotRefresh();
}

// Add middleware
if (app.Environment.IsDevelopment())
{
    app.UseBlazorHotRefresh();
}
```

### Client Configuration (index.html)

```html
<script src="_content/BlazorHotRefresh/blazor-hotrefresh.js"></script>
<script>
    Blazor.start().then(() => {
        if (location.hostname === "localhost" || location.hostname === "127.0.0.1") {
            window.BlazorHotRefresh.init({
                endpoint: "/_blazor_hotrefresh",
                overlay: true
            });
        }
    });
</script>
```

## Troubleshooting

### Browser Shows "Could not connect to WebSocket"

Make sure both the server and CLI watcher are running. The CLI needs to connect to the server's WebSocket endpoint.

### Changes Not Detected

- Verify the CLI watcher is running
- Check that you're editing files in the Client project
- Ensure the file extension matches the watch patterns (`.razor`, `.cs`, `.css`)

### Build Errors

If you see build errors in the CLI:
- Make sure the project builds successfully with `dotnet build`
- Check for syntax errors in your code

## Next Steps

Now that you've seen it in action:

1. Try integrating it into your own Blazor project
2. Customize the `hotrefresh.settings.json` configuration
3. Experiment with different file types and changes
4. Share your feedback!

## Notes

- Hot Refresh is **development-only** - it won't be included in production builds
- Current MVP does full page reloads - future versions will support component-level patching
- The overlay can be disabled by setting `overlay: false` in the init options
