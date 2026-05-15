// ============================================================
//  LAYER: Infrastructure
//  FILE:  Orders/Persistence/InMemoryOrderRepository.cs
// ============================================================
//
//  WHAT IS AN ADAPTER?
//  --------------------
//  An ADAPTER is the implementation of a PORT. It lives in the
//  Infrastructure layer and contains all the "dirty details" of
//  talking to external systems (databases, message queues, APIs).
//
//  In Hexagonal Architecture:
//
//    PORT  =  what the application needs (interface, in Application layer)
//    ADAPTER = how it is provided (class, in Infrastructure layer)
//
//  The adapter KNOWS about both worlds:
//    • It IMPLEMENTS the port interface (knows Application layer)
//    • It USES external technology (e.g., knows Entity Framework)
//
//  Crucially, the Application layer knows NOTHING about adapters.
//  The Domain layer knows nothing about adapters or ports.
//
//  DRIVEN ADAPTER (SECONDARY ADAPTER)
//  ------------------------------------
//  This is a SECONDARY (driven) adapter because the application
//  "drives" it — the use cases call out to it to persist data.
//
//  Contrast with a PRIMARY (driver) adapter like OrdersController,
//  which drives the application from the outside.
//
//  ┌──────────────┐    ┌───────────────────────┐   ┌──────────────┐
//  │  HTTP Client │───▶│  OrdersController     │   │  Database    │
//  │  (primary    │    │  (primary/driver       │   │  (secondary  │
//  │   actor)     │    │   adapter, drives app) │   │   actor)     │
//  └──────────────┘    └──────────┬────────────┘   └──────┬───────┘
//                                  │                        │
//                          ┌───────▼────────┐    ┌─────────▼──────┐
//                          │  OrderService  │───▶│ IOrderRepo     │
//                          │  (use case)    │    │ (driven port)  │
//                          └────────────────┘    └─────────▲──────┘
//                                                           │ implements
//                                               ┌───────────┴───────┐
//                                               │ InMemoryOrder     │
//                                               │ Repository        │
//                                               │ (driven/secondary │
//                                               │  adapter) ← HERE  │
//                                               └───────────────────┘
//
//  WHY IN-MEMORY?
//  ---------------
//  The in-memory adapter is a valid production-ready adapter for
//  testing, demos, and simple scenarios. Its primary value here is:
//    • Zero external dependencies (no DB connection needed)
//    • Proves the architecture works before wiring a real database
//    • Can be replaced with EfCoreOrderRepository without touching
//      the Application or Domain layers at all
//
//  DEPENDENCY RULE CHECK
//  ----------------------
//  ✓  Implements IOrderRepository from Application layer — OK
//  ✓  Imports Order from Domain layer — OK (transitively via Application)
//  ✗  Does NOT import any controller or HTTP concern
//  ✗  In a real implementation: imports EF Core, Dapper, etc. — OK
//     because Infrastructure is the outermost layer and is ALLOWED
//     to import external libraries.
// ============================================================

using HexagonalDemo.Application.Orders.Ports;
using HexagonalDemo.Domain.Orders;

namespace HexagonalDemo.Infrastructure.Orders.Persistence;

/// <summary>
/// SECONDARY (DRIVEN) ADAPTER — in-memory implementation of IOrderRepository.
///
/// This class is the only place in the entire codebase that "knows" how
/// orders are actually stored. If we decide to switch to SQL Server tomorrow,
/// we create a new class (EfCoreOrderRepository), register it in DI, and
/// delete this file. The Application and Domain layers need zero changes.
///
/// That replaceability is the primary promise of Hexagonal Architecture.
/// </summary>
public sealed class InMemoryOrderRepository : IOrderRepository
{
    // --------------------------------------------------------
    //  INTERNAL STORE
    //  ---------------
    //  A simple dictionary keyed by Order ID.
    //  Thread-safety is not handled here — this is a placeholder.
    //  A production in-memory adapter would use ConcurrentDictionary
    //  or wrap access with a lock.
    // --------------------------------------------------------

    /// <summary>
    /// The in-memory "database" — a dictionary from Order ID → Order.
    /// Private: nothing outside this class interacts with the store directly.
    /// </summary>
    private readonly Dictionary<Guid, Order> _store = new();

    // --------------------------------------------------------
    //  QUERY METHODS
    //  --------------
    //  "Fake" async: we return Task.FromResult() because real
    //  database calls would be truly async (network I/O).
    //  Using the same Task-based signature keeps the contract
    //  consistent across all adapters.
    // --------------------------------------------------------

    /// <inheritdoc />
    /// <remarks>
    /// In an EF Core adapter, this would be:
    ///   return await _dbContext.Orders.FindAsync(new object[] { id }, cancellationToken);
    /// The calling code in OrderService never changes.
    /// </remarks>
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _store.TryGetValue(id, out var order);

        // Return null if not found — the application service handles
        // the not-found case by throwing a domain-friendly exception.
        return Task.FromResult(order);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Order> result = _store.Values.ToList().AsReadOnly();
        return Task.FromResult(result);
    }

    // --------------------------------------------------------
    //  COMMAND METHODS
    //  ----------------
    // --------------------------------------------------------

    /// <inheritdoc />
    /// <remarks>
    /// In an EF Core adapter, this would be:
    ///   await _dbContext.Orders.AddAsync(order, cancellationToken);
    ///   await _dbContext.SaveChangesAsync(cancellationToken);
    /// </remarks>
    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        // The adapter owns the "how". The application service only said "add this".
        _store[order.Id] = order;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>
    /// In an EF Core adapter with a tracked entity, SaveChangesAsync() alone
    /// would be sufficient. With no tracking (disconnected entities), you
    /// would use _dbContext.Orders.Update(order).
    /// </remarks>
    public Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (!_store.ContainsKey(order.Id))
            throw new InvalidOperationException($"Cannot update Order {order.Id}: not found in store.");

        // Replace the stored reference with the updated aggregate.
        _store[order.Id] = order;
        return Task.CompletedTask;
    }
}
