// ============================================================
//  LAYER: Application
//  FILE:  Orders/Commands/CreateOrderCommand.cs
// ============================================================
//
//  WHAT IS CQRS?
//  ---------------
//  CQRS stands for "Command Query Responsibility Segregation."
//  It's a fancy way of saying: keep your "do something" code
//  completely separate from your "get me some data" code.
//
//    • COMMAND → you want to CHANGE something (create, update, delete)
//    • QUERY   → you want to READ something  (get by id, list all)
//
//  Why bother? Because the code that writes data and the code
//  that reads data often have very different needs.  Separating
//  them makes each side simpler and easier to swap out.
//
//  WHAT IS MEDIATR?
//  ------------------
//  MediatR is a small library that acts as a "post office" inside
//  your app.  Instead of calling services directly, you hand a
//  message (Command or Query) to MediatR and it finds the right
//  "handler" and delivers the message to it.
//
//  Without MediatR:  Controller → calls → OrderService.CreateOrderAsync(...)
//  With    MediatR:  Controller → sends → CreateOrderCommand
//                                             ↓  (MediatR delivers it)
//                                         CreateOrderCommandHandler.Handle(...)
//
//  The big win: the controller never needs to know WHICH class
//  does the work.  MediatR figures that out automatically.
//
//  HOW DOES MEDIATR KNOW WHICH HANDLER TO USE?
//  ---------------------------------------------
//  There is a one-to-one rule: each Command (or Query) has EXACTLY
//  one Handler.  MediatR matches them by type.
//
//    CreateOrderCommand  →  CreateOrderCommandHandler
//    (no configuration needed — the types say it all)
//
//  Matching happens at startup: MediatR scans the assembly and
//  registers all handlers automatically once you call AddMediatR().
// ============================================================

using HexagonalDemo.Application.Orders.Ports;
using HexagonalDemo.Domain.Orders;
using MediatR;

namespace HexagonalDemo.Application.Orders.Commands;

// ============================================================
//  THE COMMAND — "Please create a new order for me"
// ============================================================
//
//  A "record" in C# is a lightweight data container.
//  Think of it as a sticky note with fields on it — once written,
//  you can't erase and change the values (immutable).
//  That's perfect for Commands because the instruction shouldn't
//  change while it's being processed.
//
//  IRequest<Order> is MediatR's interface that says:
//    "I am a message, and whoever handles me must return an Order."
//
/// <summary>
/// The instruction (command) to create a brand-new order.
/// Carries the two pieces of information needed: who ordered and how much.
/// </summary>
public sealed record CreateOrderCommand(
    string  CustomerName,
    decimal TotalAmount) : IRequest<Order>;

// ============================================================
//  THE HANDLER — "Here's how I fulfill that instruction"
// ============================================================
//
//  IRequestHandler<CreateOrderCommand, Order> tells MediatR:
//    "I know how to handle CreateOrderCommand and I'll give back an Order."
//
//  Think of it as signing up to receive a type of letter at
//  the post office.  Once registered, every CreateOrderCommand
//  letter ends up here.
//
/// <summary>
/// Does the actual work of creating and saving the order.
/// MediatR calls Handle() automatically when a CreateOrderCommand is sent.
/// </summary>
public sealed class CreateOrderCommandHandler
    : IRequestHandler<CreateOrderCommand, Order>
{
    // --------------------------------------------------------
    //  DEPENDENCY INJECTION — "Give me the tools I need"
    // --------------------------------------------------------
    //  We ask for IOrderRepository (the driven port / secondary adapter).
    //  The DI container will inject InMemoryOrderRepository at runtime
    //  because that's what's registered.
    //
    //  The handler never says "new InMemoryOrderRepository()".
    //  It just says "I need something that can save orders."
    //  WHAT gets injected is decided elsewhere (in DependencyInjection.cs).
    //
    //  This means you can swap the real database in later by
    //  changing one line in DependencyInjection.cs — the handler
    //  doesn't need to know or care.
    // --------------------------------------------------------
    private readonly IOrderRepository _orderRepository;

    public CreateOrderCommandHandler(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    // --------------------------------------------------------
    //  HANDLE — This is the only method the handler needs
    // --------------------------------------------------------
    //
    //  MediatR calls Handle() and passes:
    //    request           → the CreateOrderCommand sticky note
    //    cancellationToken → a "cancel if the user gave up" signal
    //
    //  The method returns a Task<Order>, meaning it works
    //  asynchronously (it can wait for the database without
    //  freezing the whole server).
    // --------------------------------------------------------
    public async Task<Order> Handle(
        CreateOrderCommand request,
        CancellationToken  cancellationToken)
    {
        // Step 1 — Build the domain object.
        // The Order constructor enforces business rules:
        //   • CustomerName must not be blank
        //   • TotalAmount must be greater than zero
        // If either rule is broken, it throws right here —
        // before anything is saved.  The domain protects itself!
        var order = new Order(request.CustomerName, request.TotalAmount);

        // Step 2 — Save via the repository port.
        // Right now this calls InMemoryOrderRepository.AddAsync()
        // which stores the order in a Dictionary in memory.
        //
        // Later, swapping to a real SQL database only requires
        // changing what's registered in DependencyInjection.cs.
        // Nothing here changes — this is the power of Hexagonal Architecture.
        await _orderRepository.AddAsync(order, cancellationToken);

        // Step 3 — Return the freshly created order.
        // The caller (the controller) gets this back so it can
        // build the HTTP 201 Created response with the new order's ID.
        return order;
    }
}
