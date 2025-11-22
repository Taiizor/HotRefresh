using BlazorHotRefresh.Server;

var builder = WebApplication.CreateBuilder(args);

// Add Blazor Hot Refresh services (only in development)
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddBlazorHotRefresh();
}

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.UseBlazorHotRefresh();
}

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.MapFallbackToFile("index.html");

app.Run();
