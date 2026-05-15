// ============================================================
//  LAYER: Application
//  FILE:  Orders/Ports/IOrderRepository.cs
// ============================================================
//
//  WHAT IS A PORT?
//  ----------------
//  A PORT is an interface defined by the inner layers (Domain
//  or Application) that describes HOW the application needs
//  to communicate with the outside world — without knowing
//  WHAT is on the other side.
//
//  Think of a port like an electrical socket: it defines a
//  standard shape (interface) that any compatible plug (adapter)
//  can fit into. The socket doesn't know whether the plug
//  connects to a nuclear plant or a solar panel.
//
//  DRIVEN PORT vs DRIVER PORT
//  ---------------------------
//  Hexagonal Architecture distinguishes two types of ports:
//
//  ┌──────────────────────────────────────────────────────────┐
//  │  DRIVER (PRIMARY) PORT                                   │
//  │  "Drives" the application — initiates actions.           │
//  │  Example: IOrderService — what the HTTP controller calls │
//  │  Located in: Application layer                           │
//  └──────────────────────────────────────────────────────────┘
//
//  ┌──────────────────────────────────────────────────────────┐
//  │  DRIVEN (SECONDARY) PORT                                 │
//  │  The application "drives" external systems through it.   │
//  │  Example: IOrderRepository — how we ask for persistence  │
//  │  Located in: Application (or Domain) layer               │
//  └──────────────────────────────────────────────────────────┘
//
//  IOrderRepository is a DRIVEN port. The application layer
//  calls it; the infrastructure layer implements it.
//
//  DEPENDENCY INVERSION PRINCIPLE (DIP) IN ACTION
//  ------------------------------------------------
//  Without ports, the dependency arrow would look like this:
//
//    Application  ──────────────▶  Infrastructure
//    (use cases)        WRONG       (SQL, EF, etc.)
//
//  The Application layer would need to know about Entity
//  Framework, SQL Server, or whatever database we use.
//  That violates the Dependency Rule.
//
//  With a port (interface), we INVERT the dependency:
//
//    Application  ◀──────────────  Infrastructure
//    defines the       implements    (SQL adapter)
//    interface
//
//  The Application layer defines the contract; Infrastructure
//  fulfils it. Application never imports Infrastructure.
//  This is the Dependency Inversion Principle applied to layers.
//
//  REPOSITORY PER AGGREGATE
//  --------------------------
//  The Repository pattern provides a collection-like abstraction
//  for accessing aggregates. The key rule: ONE repository per
//  AGGREGATE, not per table or entity.
//
//  Why? Because the aggregate is the consistency boundary. If
//  you have separate repositories for Order and OrderLine, it
//  becomes too easy to accidentally bypass the aggregate root
//  and directly modify child entities — breaking invariants.
//
//  DEPENDENCY RULE CHECK
//  ----------------------
//  ✓  Imports HexagonalDemo.Domain — allowed (Application → Domain)
//  ✗  Does NOT import Infrastructure
//  ✗  Does NOT import HexagonalDemo.API
// ============================================================

using HexagonalDemo.Domain.Orders;

namespace HexagonalDemo.Application.Orders.Ports;

/// <summary>
/// DRIVEN PORT — the persistence contract for the Order aggregate.
///
/// This interface is defined in the Application layer because
/// it expresses what the application USE CASES need from a
/// persistence mechanism. The infrastructure layer provides the
/// concrete implementation without the application knowing about
/// any specific database technology.
///
/// Naming convention: "I" prefix signals "interface" (C# convention).
/// Some teams prefer "OrderRepository" (no I) to decouple from the
/// fact that it is an interface — both are valid.
/// </summary>
public interface IOrderRepository
{
    // --------------------------------------------------------
    //  QUERY SIDE
    //  ----------
    //  Methods that READ data without modifying state.
    //  In a full CQRS split these would move to a separate
    //  IOrderQueryRepository or be handled by a query service.
    // --------------------------------------------------------

    /// <summary>
    /// Retrieves a single Order by its unique identifier.
    ///
    /// Returns null if no order with the given ID exists.
    /// Application layer callers must handle the null case —
    /// returning a 404 from the controller, for example.
    ///
    /// Task return type: all repository methods are async because
    /// real implementations (EF Core, Dapper) are I/O-bound.
    /// Even an in-memory implementation returns Task to keep the
    /// contract consistent and allow drop-in replacement.
    /// </summary>
    /// <param name="id">The aggregate root identity.</param>
    /// <param name="cancellationToken">Supports cooperative cancellation.</param>
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns all orders in the system.
    ///
    /// In production, this would be paged and filtered.
    /// Returning all rows is fine for a learning scaffold.
    /// </summary>
    Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken cancellationToken = default);

    // --------------------------------------------------------
    //  COMMAND SIDE
    //  -------------
    //  Methods that WRITE data. They do not return domain
    //  objects — callers already have the object in memory.
    // --------------------------------------------------------

    /// <summary>
    /// Persists a new Order to the store.
    ///
    /// The Order is fully constructed by the domain before being
    /// handed to the repository. The repository does NOT create
    /// Orders — that is the domain's responsibility.
    /// </summary>
    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists changes made to an existing Order.
    ///
    /// The caller modifies the aggregate (e.g., calls order.Confirm())
    /// and then hands it back to the repository to save.
    /// </summary>
    Task UpdateAsync(Order order, CancellationToken cancellationToken = default);
}
