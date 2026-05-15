// ============================================================
//  LAYER: API (Infrastructure in the broad sense)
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
//        ↓  calls
//    [OrderService]            ← Application layer (use cases)
//        ↓  calls through port
//    [IOrderRepository]        ← Application layer (driven port)
//        ↑  implemented by
//    [InMemoryOrderRepository] ← SECONDARY ADAPTER (Infrastructure)
//
//  THE CONTROLLER'S RESPONSIBILITIES
//  ------------------------------------
//  1. Parse and validate HTTP input (route params, body, query string)
//  2. Call the appropriate use case method on the application service
//  3. Map the result to an HTTP response (200, 201, 404, etc.)
//  4. Handle exceptions and translate them to appropriate HTTP codes
//
//  THE CONTROLLER'S NON-RESPONSIBILITIES
//  ----------------------------------------
//  ✗  Business logic — belongs in Domain entities
//  ✗  Orchestration logic — belongs in Application services
//  ✗  Database calls — belongs in Infrastructure adapters
//
//  WHAT THE CONTROLLER SHOULD KNOW ABOUT
//  ----------------------------------------
//  • HTTP concepts (status codes, headers, routes)
//  • The Application layer's service/port interfaces
//  • DTOs for input/output (not domain entities!)
//
//  NOTE ON RETURNING DOMAIN ENTITIES
//  ------------------------------------
//  In this scaffold, the controller returns Order objects directly
//  for simplicity. In a production application you would map to
//  DTOs or response models to:
//    • Avoid exposing private domain fields/behaviour over HTTP
//    • Allow the HTTP shape to evolve independently of the domain
//    • Prevent accidental serialization of sensitive internals
//
//  DEPENDENCY RULE CHECK
//  ----------------------
//  ✓  Imports OrderService from Application layer
//  ✓  Imports Order from Domain (via Application, or directly — both ok)
//  ✗  Does NOT import InMemoryOrderRepository or any Infrastructure detail
// ============================================================

using HexagonalDemo.Application.Orders.Services;
using HexagonalDemo.Domain.Orders;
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
    //  DEPENDENCY ON THE APPLICATION LAYER
    //  -------------------------------------
    //  The controller depends on OrderService (Application layer),
    //  NOT on IOrderRepository (Infrastructure detail). It never
    //  touches the database through a back-door.
    //
    //  Ideally the controller depends on an IOrderService interface
    //  (driver port) rather than the concrete OrderService class.
    //  A TODO marks where that improvement should go.
    // --------------------------------------------------------

    // TODO: Replace with IOrderService (driver port) once the interface
    // is extracted from OrderService in the Application layer.
    private readonly OrderService _orderService;

    /// <summary>
    /// OrderService is injected by the DI container.
    /// The controller never creates it with "new OrderService(...)".
    /// </summary>
    public OrdersController(OrderService orderService)
    {
        _orderService = orderService;
    }

    // --------------------------------------------------------
    //  ENDPOINTS
    //  ----------
    //  Each endpoint corresponds to exactly one use case.
    //  The mapping HTTP verb → use case is intentional:
    //    POST   = command (create, change state)
    //    GET    = query (read data)
    //    PUT    = command (update full resource)
    //    PATCH  = command (partial update)
    //    DELETE = command (remove resource)
    // --------------------------------------------------------

    /// <summary>
    /// GET /api/orders
    /// Returns all orders.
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
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Order), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetOrderAsync(id, cancellationToken);

        // Null → 404 translation is a controller responsibility.
        // The application service returns null; HTTP semantics live here.
        if (order is null)
            return NotFound();

        return Ok(order);
    }

    /// <summary>
    /// POST /api/orders
    /// Creates a new order. Returns 201 Created with a Location header.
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
        // Domain constructor will throw ArgumentException for bad input.
        // In production, wrap this in a try/catch or use a middleware
        // that translates domain exceptions to ProblemDetails responses.
        var order = await _orderService.CreateOrderAsync(
            request.CustomerName,
            request.TotalAmount,
            cancellationToken);

        // 201 Created with a Location header pointing to the new resource.
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    /// <summary>
    /// POST /api/orders/{id}/confirm
    /// Transitions a Pending order to Confirmed.
    ///
    /// We use a nested resource action instead of PATCH for two reasons:
    ///   1. "Confirm" is a business action, not a data patch
    ///   2. It maps directly to a named use case (ConfirmOrderAsync)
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
//  deliberately separate from Domain entities because:
//
//    • Domain entities carry behaviour — DTOs do not
//    • HTTP shape may need versioning; domain shape should not
//    • You can validate DTOs without involving domain logic
//
//  In a real project these would live in their own files/folders.
//  They are co-located here for simplicity.
// ============================================================

/// <summary>
/// Request body for POST /api/orders.
/// Represents the input data needed to create an order.
/// </summary>
public sealed record CreateOrderRequest(string CustomerName, decimal TotalAmount);
