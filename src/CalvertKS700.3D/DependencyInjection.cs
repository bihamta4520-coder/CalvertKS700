using Microsoft.Extensions.DependencyInjection;
using CalvertKS700.Core.Common.Interfaces;
using CalvertKS700.Core.Persistence.SQLite;
using CalvertKS700.Visualization3D.ViewModels;
using CalvertKS700.Visualization3D.SceneGraph;

namespace CalvertKS700.Visualization3D;

/// <summary>
/// Extension methods for registering 3D layer services
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds 3D Visualization layer services to the DI container
    /// </summary>
    public static IServiceCollection AddVisualization3D(this IServiceCollection services)
    {
        // View Models
        services.AddScoped<View3DViewModel>();

        // Scene Graph
        services.AddScoped<SceneGraphManager>();

        // Renderers (created by SceneGraphManager, not registered separately)

        return services;
    }
}