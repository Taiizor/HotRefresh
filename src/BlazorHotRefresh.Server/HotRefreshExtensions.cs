using BlazorHotRefresh.Core.Interfaces;
using BlazorHotRefresh.Server.Middleware;
using BlazorHotRefresh.Server.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace BlazorHotRefresh.Server;

public static class HotRefreshExtensions
{
    public static IServiceCollection AddBlazorHotRefresh(this IServiceCollection services)
    {
        services.AddSingleton<HotRefreshService>();
        services.AddSingleton<IHotRefreshService>(sp => sp.GetRequiredService<HotRefreshService>());
        return services;
    }

    public static IApplicationBuilder UseBlazorHotRefresh(this IApplicationBuilder app, string endpoint = "/_blazor_hotrefresh")
    {
        app.UseWebSockets();
        app.UseMiddleware<HotRefreshMiddleware>(endpoint);
        return app;
    }
}
