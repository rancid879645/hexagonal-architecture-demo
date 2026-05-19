// ============================================================
//  LAYER: Application
//  FILE:  Orders/Queries/GetOrderByIdQuery.cs
// ============================================================
//
//  QUERIES vs. COMMANDS — a quick reminder
//  -----------------------------------------
//  Remember CQRS?
//    • COMMAND → changes data      (this file's sibling: CreateOrderCommand)
//    • QUERY   → only READS data   (this is what you're looking at now)
//
//  A Query is a question you ask your system.
//  The golden rule: a Query must NEVER change anything.
//  It just looks, finds, and returns.  No side effects.
//
//  WHY IS THIS IMPORTANT?
//  -----------------------
//  When you keep reads separate from writes:
//    • Reads can be cached, replicated, or scaled independently
//    • You can look at a query and be 100% sure it's safe to call
//      multiple times without any unintended consequences
//    • Your read-side and write-side can even use different storage
//      in advanced systems (e.g., a fast read-replica for queries,
//      the primary DB for commands)
//
//  For this demo everything still goes through InMemoryOrderRepository,
//  but the SEPARATION is already in place — future you will thank present you.
// ============================================================

using HexagonalDemo.Application.Orders.Ports;
using HexagonalDemo.Domain.Orders;
using MediatR;

namespace HexagonalDemo.Application.Orders.Queries;

// ============================================================
//  THE QUERY — "Please give me the order with this ID"
// ============================================================
//
//  IRequest<Order?> tells MediatR:
//    "Handle me and return an Order — OR null if nothing is found."
//
//  The ? after Order is C#'s way of saying "this might be null."
//  It's honest: an order with that ID might not exist!
//
/// <summary>
/// A read-only question: "What is the order with this ID?"
/// Never changes data — only fetches and returns.
/// </summary>
public sealed record GetOrderByIdQuery(Guid Id) : IRequest<Order?>;

// ============================================================
//  THE HANDLER — "Here's how I answer that question"
// ============================================================
//
//  Same structure as the Command handler, but notice:
//    • No AddAsync / UpdateAsync calls
//    • Only a single repository read
//    • Returns the result directly — no side effects at all
//
/// <summary>
/// Fetches a single order from the repository.
/// MediatR delivers a GetOrderByIdQuery here automatically.
/// </summary>
public sealed class GetOrderByIdQueryHandler
    : IRequestHandler<GetOrderByIdQuery, Order?>
{
    // --------------------------------------------------------
    //  We still depend on IOrderRepository, but we only call
    //  the read-only GetByIdAsync method.  The handler doesn't
    //  even know that AddAsync or UpdateAsync exist — it just
    //  needs to read.
    //
    //  In advanced CQRS systems, you might have a separate
    //  "read model" interface (e.g., IOrderReadModel) that only
    //  exposes query methods, making the read/write split even cleaner.
    // --------------------------------------------------------
    private readonly IOrderRepository _orderRepository;

    public GetOrderByIdQueryHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    // --------------------------------------------------------
    //  HANDLE — answer the question
    // --------------------------------------------------------
    //
    //  All this handler does is ask the repository:
    //    "Do you have an order with this ID?"
    //
    //  If yes  → repository returns the Order, we return it too.
    //  If no   → repository returns null, we return null.
    //
    //  The controller (outside the hexagon) decides what to do
    //  with null — typically a 404 Not Found HTTP response.
    //  That HTTP decision lives in the controller, not here.
    // --------------------------------------------------------
    public async Task<Order?> Handle(
        GetOrderByIdQuery request,
        CancellationToken cancellationToken)
    {
        // One line — just ask the repository and pass the answer back.
        // Simple, focused, single responsibility.  ✓
        return await _orderRepository.GetByIdAsync(request.Id, cancellationToken);
    }
}
