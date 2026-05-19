// ============================================================
//  LAYER: API (entry point)
//  FILE:  Controllers/OrdersController.cs
// ============================================================
//
//  WHERE DOES THE CONTROLLER LIVE IN HEXAGONAL ARCHITECTURE?
//  -----------------------------------------------------------
//  The controller is a PRIMARY (DRIVER) ADAPTER.
//
//  PRIMARY adapters sit on the left side of the hexagon and
//  DRIVE the application. They translate external "signals"
//  (an HTTP request, a CLI argument, a message from a queue)
//  into application use case calls.
//
//  In ASP.NET Core's project structure, controllers often live
//  in the API project. This is fine. What matters is not the
//  project location but the DEPENDENCY DIRECTION:
//
//    HTTP Request
//        ↓
//    [OrdersController]        ← PRIMARY ADAPTER (this file)
//        ↓  sends commands/queries via
//    [ISender / MediatR]       ← the "post office"
//        ↓  delivers to
//    [CreateOrderCommandHandler / GetOrderByIdQueryHandler]
//        ↓  reads/writes through
//    [IOrderRepository]        ← Application layer (driven port)
//        ↑  implemented by
//    [InMemoryOrderRepository] ← SECONDARY ADAPTER (Infrastructure)
//
//  WHAT CHANGED WITH MEDIATR?
//  ----------------------------
//  Before MediatR:  controller → called → OrderService.CreateOrderAsync()
//  After  MediatR:  controller → sends  → CreateOrderCommand
//                                           ↓ MediatR matches it to →
//                                         CreateOrderCommandHandler.Handle()
//
//  The controller no longer needs to know WHICH class does the work.
//  It only knows WHAT to ask for.  Adding a new feature means writing
//  a new Command + Handler — the controller gets a one-liner.
//
//  GRADUAL MIGRATION PATTERN
//  ---------------------------
//  This controller shows a real-world "step by step" migration:
//    • GetById and Create  → already migrated to MediatR (ISender)
//    • GetAll and Confirm  → still use OrderService (not yet migrated)
//
//  Both approaches coexist safely.  In a real project you'd migrate
//  one endpoint at a time and keep the app working throughout.
//
//  THE CONTROLLER'S RESPONSIBILITIES
//  ------------------------------------
//  1. Parse and validate HTTP input (route params, body, query string)
//  2. Send the Command or Query via MediatR (or call the service directly)
//  3. Map the result to an HTTP response (200, 201, 404, etc.)
//
//  THE CONTROLLER'S NON-RESPONSIBILITIES
//  ----------------------------------------
//  ✗  Business logic — belongs in Domain entities
//  ✗  Orchestration logic — belongs in Application services/handlers
//  ✗  Database calls — belongs in Infrastructure adapters
// ============================================================

using HexagonalDemo.Application.Orders.Commands;
using HexagonalDemo.Application.Orders.Queries;
using HexagonalDemo.Application.Orders.Services;
using HexagonalDemo.Domain.Orders;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace HexagonalDemo.API.Controllers;

/// <summary>
/// PRIMARY (DRIVER) ADAPTER — translates HTTP requests into use case calls.
///
/// [ApiController] enables:
///   • Automatic 400 Bad Request for model validation failures
///   • Automatic binding of [FromBody], [FromRoute], [FromQuery]
///   • ProblemDetails error format
///
/// [Route("api/[controller]")] → resolves to "api/orders"
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class OrdersController : ControllerBase
{
    // --------------------------------------------------------
    //  ISender — MediatR's "send a message" interface
    //  ------------------------------------------------
    //  ISender has one job: take any IRequest<T> message,
    //  find its handler, run it, and return the result.
    //
    //  Think of it as the post office counter:
    //    controller  →  hands letter to ISender
    //    ISender     →  routes it to the right handler
    //    handler     →  does the work and replies
    //
    //  The controller never needs to import or know about the
    //  handler class.  That's the whole point.
    // --------------------------------------------------------
    private readonly ISender _sender;

    // --------------------------------------------------------
    //  OrderService — still used for endpoints not yet migrated
    //  ---------------------------------------------------------
    //  GetAll and Confirm still go through OrderService directly.
    //  This is intentional — it shows how you can migrate
    //  incrementally without breaking anything.
    //
    //  TODO: Replace with IOrderService (driver port) once the
    //  interface is extracted from OrderService in Application layer.
    // --------------------------------------------------------
    private readonly OrderService _orderService;

    /// <summary>
    /// Both ISender and OrderService are injected by the DI container.
    /// The controller never creates them with "new".
    /// </summary>
    public OrdersController(ISender sender, OrderService orderService)
    {
        _sender       = sender;
        _orderService = orderService;
    }

    // --------------------------------------------------------
    //  ENDPOINTS
    //  ----------
    //  Each endpoint corresponds to exactly one use case.
    //    POST   = command (create, change state)
    //    GET    = query (read data)
    // --------------------------------------------------------

    /// <summary>
    /// GET /api/orders
    /// Returns all orders.  (Still uses OrderService — not migrated yet.)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<Order>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetAllOrdersAsync(cancellationToken);
        return Ok(orders);
    }

    /// <summary>
    /// GET /api/orders/{id}
    /// Returns a single order or 404 if not found.
    ///
    /// ★ MIGRATED TO MEDIATR ★
    /// Sends a GetOrderByIdQuery → MediatR routes it to GetOrderByIdQueryHandler.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Order), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        // Build the query (a simple record with the ID we're looking for).
        // Send it to MediatR — it will deliver it to GetOrderByIdQueryHandler.
        var order = await _sender.Send(new GetOrderByIdQuery(id), cancellationToken);

        // Null means "not found" — translate to 404.
        // HTTP semantics live here in the controller, not in the handler.
        if (order is null)
            return NotFound();

        return Ok(order);
    }

    /// <summary>
    /// POST /api/orders
    /// Creates a new order. Returns 201 Created with a Location header.
    ///
    /// ★ MIGRATED TO MEDIATR ★
    /// Sends a CreateOrderCommand → MediatR routes it to CreateOrderCommandHandler.
    ///
    /// Body example:
    ///   { "customerName": "Alice", "totalAmount": 99.99 }
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Order), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        // Build the command from the HTTP request body.
        // The handler's constructor takes CustomerName and TotalAmount —
        // exactly what the HTTP body gave us.
        //
        // Domain constructor will throw ArgumentException for bad input
        // (empty name, zero/negative amount).  In production, wrap this
        // in a middleware that translates domain exceptions to ProblemDetails.
        var order = await _sender.Send(
            new CreateOrderCommand(request.CustomerName, request.TotalAmount),
            cancellationToken);

        // 201 Created with a Location header pointing to GET /api/orders/{id}.
        // The Location header tells the caller exactly where to find the new resource.
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    /// <summary>
    /// POST /api/orders/{id}/confirm
    /// Transitions a Pending order to Confirmed.
    /// (Still uses OrderService — not migrated yet.)
    /// </summary>
    [HttpPost("{id:guid}/confirm")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        await _orderService.ConfirmOrderAsync(id, cancellationToken);
        return NoContent();
    }
}

// ============================================================
//  REQUEST DTOs
//  -------------
//  DTOs (Data Transfer Objects) are plain data containers that
//  represent the shape of the HTTP request/response. They are
//  deliberately separate from Domain entities and from Commands
//  because:
//
//    • Domain entities carry behaviour — DTOs do not
//    • HTTP shape may need versioning; domain shape should not
//    • Commands represent intent; DTOs represent wire format
//
//  The controller maps DTO → Command.  That mapping layer
//  protects each side from changes in the other.
// ============================================================

/// <summary>
/// Request body for POST /api/orders.
/// Represents the input data needed to create an order.
/// </summary>
public sealed record CreateOrderRequest(string CustomerName, decimal TotalAmount);
