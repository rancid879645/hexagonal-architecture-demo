// ============================================================
//  LAYER: API (entry point)
//  FILE:  Program.cs — THE COMPOSITION ROOT
// ============================================================
//
//  WHAT IS THE COMPOSITION ROOT?
//  --------------------------------
//  The composition root is the SINGLE place in the application
//  where all the layers are wired together. It is the only place
//  that is allowed to "know about" every layer simultaneously:
//
//    • Domain     (entities, value objects)
//    • Application (use cases, port interfaces)
//    • Infrastructure (adapter implementations)
//
//  Everywhere else in the codebase, only inward dependencies
//  are allowed. The composition root is the exception that
//  makes the rule possible.
//
//  ANALOGY: ELECTRICAL WIRING PANEL
//  ----------------------------------
//  The hexagon defines sockets (ports) and plugs (adapters).
//  The composition root is the wiring panel — it connects the
//  right plug to the right socket. The plugs and sockets do
//  not know about each other; only the panel does.
//
//  HOW IT WORKS WITH .NET DI
//  ---------------------------
//  ASP.NET Core's built-in DI container is an IoC (Inversion
//  of Control) container. When a class declares a constructor
//  parameter, the container automatically resolves and injects
//  the registered implementation.
//
//    1. We tell the container: IOrderRepository → InMemoryOrderRepository
//    2. When OrderService is constructed, the container sees it needs
//       an IOrderRepository and injects InMemoryOrderRepository
//    3. When OrdersController is constructed, it needs an OrderService
//       and the container injects the one it just constructed
//
//  Neither OrderService nor OrdersController knows which concrete
//  class they received. Swapping implementations is a one-line change here.
//
//  PROJECT DEPENDENCY REMINDER
//  ----------------------------
//  API project references:
//    → Application (for service classes and port interfaces)
//    → Infrastructure (for DependencyInjection.AddInfrastructure())
//
//  API does NOT need a direct reference to Domain because it
//  receives Domain types (Order) through the Application layer.
//  If the API project starts referencing Domain types directly
//  (e.g., creating entities), that signals a design smell.
// ============================================================

using HexagonalDemo.Application;
using HexagonalDemo.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ============================================================
//  SERVICE REGISTRATION — The heart of the composition root
// ============================================================

// ── Infrastructure adapters ──────────────────────────────────
// Registers IOrderRepository → InMemoryOrderRepository
// See: src/HexagonalDemo.Infrastructure/DependencyInjection.cs
//
// To switch to a real database later:
//   1. Create EfCoreOrderRepository : IOrderRepository
//   2. Change AddInfrastructure() to register EfCoreOrderRepository
//   3. Nothing else changes — Application and Domain are untouched.
builder.Services.AddInfrastructure();

// ── Application services (use cases) ─────────────────────────
// Registers:
//   • MediatR + all IRequestHandler<,> implementations discovered
//     by scanning the Application assembly (Command/Query handlers)
//   • OrderService (use cases not yet migrated to MediatR)
// See: src/HexagonalDemo.Application/DependencyInjection.cs
builder.Services.AddApplication();

// ── API / ASP.NET Core infrastructure ────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title   = "HexagonalDemo API",
        Version = "v1",
        Description =
            "A minimal scaffold demonstrating Hexagonal Architecture " +
            "(Ports & Adapters) with Clean Architecture dependency rules."
    });
});

// ============================================================
//  MIDDLEWARE PIPELINE
//  ---------------------
//  The pipeline is the sequence of middleware that every HTTP
//  request passes through before reaching a controller.
//  Order matters: earlier middleware wraps later middleware.
// ============================================================

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Swagger UI: visit https://localhost:{port}/swagger to explore endpoints
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// MapControllers discovers all [ApiController] classes and maps
// their routes. This is where OrdersController gets wired up.
app.MapControllers();

app.Run();
