// ============================================================
//  LAYER: Application
//  FILE:  Orders/Services/OrderService.cs
// ============================================================
//
//  WHAT IS AN APPLICATION SERVICE?
//  ---------------------------------
//  An Application Service (also called a Use Case handler or
//  Interactor in Clean Architecture) lives in the Application
//  layer and is responsible for ORCHESTRATION:
//
//    1. Load an aggregate from the repository (through a port)
//    2. Invoke behaviour on the aggregate (domain logic)
//    3. Persist the result back through the repository port
//    4. Return a result to the caller
//
//  Application services do NOT contain business logic.
//  Business logic belongs in the Domain entities.
//  The application service is the "conductor" — it knows
//  WHEN and in WHAT ORDER to call things; the domain knows HOW.
//
//  DRIVER PORT PATTERN
//  --------------------
//  In Hexagonal Architecture, the HTTP controller should NOT
//  call IOrderRepository directly. It should call a DRIVER PORT
//  (e.g., IOrderService), which the Application Service implements.
//
//  This means the flow is:
//
//    HTTP Request
//       ↓
//    OrdersController  (Infrastructure / API adapter)
//       ↓  calls driver port
//    IOrderService  (Application layer interface)
//       ↓  implemented by
//    OrderService  (Application layer)
//       ↓  calls driven port
//    IOrderRepository  (Application layer interface)
//       ↓  implemented by
//    InMemoryOrderRepository  (Infrastructure adapter)
//
//  In this placeholder we skip the IOrderService driver port for
//  simplicity — the controller will call OrderService directly.
//  A TODO marks where it should be added.
//
//  DEPENDENCY RULE CHECK
//  ----------------------
//  ✓  Imports HexagonalDemo.Domain — allowed (Application → Domain)
//  ✓  Imports IOrderRepository from the same Application layer
//  ✗  Does NOT import HexagonalDemo.Infrastructure
//  ✗  Does NOT import HexagonalDemo.API
// ============================================================

using HexagonalDemo.Application.Orders.Ports;
using HexagonalDemo.Domain.Orders;

namespace HexagonalDemo.Application.Orders.Services;

// TODO: Extract an IOrderService interface (driver port) here so the
// controller depends on the interface, not the concrete class. Example:
//
//   public interface IOrderService
//   {
//       Task<Order> CreateOrderAsync(string customerName, decimal totalAmount, ...);
//       Task<Order?> GetOrderAsync(Guid id, ...);
//       Task ConfirmOrderAsync(Guid id, ...);
//   }

/// <summary>
/// Application service (use case orchestrator) for Order operations.
///
/// Responsibilities:
///   • Coordinate between the HTTP/API world and the Domain
///   • Delegate business decisions to the Order aggregate
///   • Delegate persistence to IOrderRepository (driven port)
///
/// NOT responsible for:
///   • Business rules (those live in Order entity)
///   • Database queries/commands (those live in Infrastructure)
///   • HTTP response formatting (that lives in the controller)
/// </summary>
public sealed class OrderService
{
    // --------------------------------------------------------
    //  DEPENDENCY INJECTION
    //  ---------------------
    //  OrderService depends on the IOrderRepository PORT, not
    //  on any concrete implementation. This means we can swap
    //  InMemoryOrderRepository for a SQL implementation without
    //  touching this class. The concrete class is injected at
    //  startup (the "composition root" — see Program.cs in API).
    //
    //  This is Constructor Injection — the preferred approach
    //  because dependencies are explicit and the class cannot
    //  be constructed without them.
    // --------------------------------------------------------
    private readonly IOrderRepository _orderRepository;

    /// <summary>
    /// The repository is provided by the DI container at runtime.
    /// OrderService never instantiates it with "new".
    /// </summary>
    public OrderService(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    // --------------------------------------------------------
    //  USE CASES
    //  ----------
    //  Each method below represents ONE use case. Use cases are
    //  the actions the system can perform from the outside world.
    //  They are the "what the system does" list, not the "how
    //  it stores data" list.
    // --------------------------------------------------------

    /// <summary>
    /// USE CASE: Place a new order.
    ///
    /// Orchestration steps:
    ///   1. Create the Order aggregate (domain constructor validates)
    ///   2. Persist via the repository port
    ///   3. Return the saved aggregate to the caller
    /// </summary>
    public async Task<Order> CreateOrderAsync(
        string customerName,
        decimal totalAmount,
        CancellationToken cancellationToken = default)
    {
        // Step 1: Create — domain constructor enforces all creation
        // invariants (non-empty name, positive amount, etc.)
        var order = new Order(customerName, totalAmount);

        // Step 2: Persist — the application service DOES NOT know
        // whether this goes to an in-memory list, a SQL table, or
        // a document store. It only knows about the port contract.
        await _orderRepository.AddAsync(order, cancellationToken);

        // Step 3: Return — the controller will decide how to present it
        return order;
    }

    /// <summary>
    /// USE CASE: Retrieve an order by ID.
    ///
    /// Returns null if the order does not exist; the controller
    /// layer translates null → 404 Not Found.
    /// </summary>
    public Task<Order?> GetOrderAsync(Guid id, CancellationToken cancellationToken = default)
        => _orderRepository.GetByIdAsync(id, cancellationToken);

    /// <summary>
    /// USE CASE: List all orders.
    ///
    /// Placeholder — in production this would accept filter/page params.
    /// </summary>
    public Task<IReadOnlyList<Order>> GetAllOrdersAsync(CancellationToken cancellationToken = default)
        => _orderRepository.GetAllAsync(cancellationToken);

    /// <summary>
    /// USE CASE: Confirm a pending order.
    ///
    /// Orchestration steps:
    ///   1. Load the aggregate
    ///   2. Call domain behaviour (aggregate enforces the rule)
    ///   3. Persist the updated aggregate
    /// </summary>
    public async Task ConfirmOrderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Load — always work with the full aggregate, never partial data
        var order = await _orderRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException($"Order {id} not found.");

        // Domain behaviour — Order.Confirm() will enforce "must be Pending"
        // when guard clauses are added. The service does NOT check the status.
        order.Confirm();

        // Persist — save the changed state back through the port
        await _orderRepository.UpdateAsync(order, cancellationToken);
    }
}
