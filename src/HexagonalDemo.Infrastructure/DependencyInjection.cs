// ============================================================
//  LAYER: Infrastructure
//  FILE:  DependencyInjection.cs
// ============================================================
//
//  THE COMPOSITION ROOT PATTERN
//  ------------------------------
//  The "composition root" is the single place in the application
//  where all the pieces are wired together. In ASP.NET Core this
//  is Program.cs (or Startup.cs in older versions).
//
//  The composition root is the ONLY place that is allowed to
//  depend on both Application and Infrastructure simultaneously,
//  because its entire job is to connect them.
//
//  HOW THIS FILE FITS
//  -------------------
//  Instead of cluttering Program.cs with Infrastructure-specific
//  registration details, each layer exposes an extension method
//  that registers its own services. Program.cs calls them all.
//
//  This keeps Program.cs clean and prevents the API project from
//  needing to know about InMemoryOrderRepository directly. The API
//  project only needs to call AddInfrastructure() — it does not
//  import or reference InMemoryOrderRepository by name.
//
//  DEPENDENCY RULE CHECK
//  ----------------------
//  ✓  This file is in Infrastructure — it may import any layer
//  ✓  Registers IOrderRepository → InMemoryOrderRepository
// ============================================================

using HexagonalDemo.Application.Orders.Ports;
using HexagonalDemo.Infrastructure.Orders.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace HexagonalDemo.Infrastructure;

/// <summary>
/// Extension methods that register all Infrastructure layer services
/// into the ASP.NET Core DI container.
///
/// Called from Program.cs: builder.Services.AddInfrastructure()
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the adapters (implementations) for all driven ports
    /// defined in the Application layer.
    ///
    /// When the DI container sees a request for IOrderRepository,
    /// it will inject InMemoryOrderRepository. To swap to a SQL
    /// implementation, change only this one line — nothing else changes.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // DRIVEN PORT → ADAPTER binding
        // Singleton: the in-memory store must survive across requests.
        // With EF Core you would use AddScoped (per HTTP request).
        services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();

        return services;
    }
}
