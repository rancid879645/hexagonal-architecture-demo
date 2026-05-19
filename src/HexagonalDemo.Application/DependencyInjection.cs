// ============================================================
//  LAYER: Application
//  FILE:  DependencyInjection.cs
// ============================================================
//
//  WHAT IS DEPENDENCY INJECTION (DI)?
//  ------------------------------------
//  Dependency Injection is a pattern where objects don't create
//  their own dependencies — they just ASK for them.
//
//  For example, CreateOrderCommandHandler doesn't write:
//    new InMemoryOrderRepository()
//  It just says in its constructor:
//    "Give me something that implements IOrderRepository."
//
//  The DI container (the ASP.NET Core service container) reads
//  all the registrations you make here, and when something asks
//  "give me an IOrderRepository", it knows what to hand over.
//
//  WHAT IS AN EXTENSION METHOD?
//  ------------------------------
//  The "this IServiceCollection services" syntax turns this into
//  an extension method.  That means you can call it like this
//  in Program.cs:
//
//    builder.Services.AddApplication();
//
//  It's like adding a new button to an existing remote control
//  without modifying the remote itself.
//
//  WHY A SEPARATE FILE PER LAYER?
//  --------------------------------
//  Each layer registers its OWN services:
//    • Application/DependencyInjection.cs  →  AddApplication()
//    • Infrastructure/DependencyInjection.cs → AddInfrastructure()
//
//  Program.cs then just calls both and never needs to know the details.
//  This keeps the composition root clean and each layer self-contained.
// ============================================================

using HexagonalDemo.Application.Orders.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HexagonalDemo.Application;

/// <summary>
/// Registers all Application-layer services with the DI container.
/// Call builder.Services.AddApplication() in Program.cs.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // --------------------------------------------------------
        //  REGISTER MEDIATR
        // --------------------------------------------------------
        //  AddMediatR scans the Application assembly (this project)
        //  and automatically finds every class that implements
        //  IRequestHandler<,> — that includes:
        //    • CreateOrderCommandHandler
        //    • GetOrderByIdQueryHandler
        //    • (and any future handlers you add here)
        //
        //  You never have to register them one by one.
        //  MediatR discovers them on its own — just write the handler
        //  and it's automatically wired up.  ✓
        //
        //  typeof(DependencyInjection).Assembly means:
        //    "the Assembly that contains this class" = Application project.
        // --------------------------------------------------------
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        // --------------------------------------------------------
        //  REGISTER ORDERSERVICE
        // --------------------------------------------------------
        //  OrderService handles the use cases not yet migrated to
        //  MediatR (GetAllOrders, ConfirmOrder).  We move it here
        //  from Program.cs so the Application layer owns its own
        //  service registrations — Program.cs stays clean.
        //
        //  Scoped = one instance per HTTP request.
        // --------------------------------------------------------
        services.AddScoped<OrderService>();

        return services;
    }
}
