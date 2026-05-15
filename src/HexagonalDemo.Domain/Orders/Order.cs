// ============================================================
//  LAYER: Domain
//  FILE:  Orders/Order.cs
// ============================================================
//
//  WHAT IS AN ENTITY?
//  -------------------
//  An Entity is a domain object that has a UNIQUE IDENTITY
//  that persists over time, regardless of how its attributes
//  change. Two Order objects with different IDs are always
//  different orders, even if every other field is identical.
//
//  Compare with a Value Object: two Money(100, "USD") objects
//  ARE equal because money has no identity — only its value
//  matters. Order has identity; Money does not.
//
//  WHAT IS AN AGGREGATE ROOT?
//  ---------------------------
//  An Aggregate is a cluster of related objects treated as a
//  single unit for data changes. The AGGREGATE ROOT is the
//  only member of the aggregate that outside code is allowed
//  to reference or hold a reference to.
//
//  Here, Order is both the Entity AND the Aggregate Root.
//  In a richer model, Order might contain child entities like
//  OrderLine, but only Order would be exposed to the outside.
//
//  AGGREGATE INVARIANTS
//  ---------------------
//  The aggregate root is responsible for maintaining its own
//  invariants (business rules that must always be true):
//    • An order must have at least one item
//    • Total amount must match the sum of its lines
//    • State transitions must follow the allowed workflow
//
//  HEXAGONAL POSITION
//  -------------------
//  This file is in the innermost layer. It has ZERO knowledge
//  of how it is persisted (no [Table], [Column] attributes),
//  how it is transported (no [JsonProperty] attributes), or
//  how it is displayed (no formatting logic). It only knows
//  about itself and other Domain concepts.
//
//  DEPENDENCY RULE CHECK
//  ----------------------
//  ✓  This file imports nothing from Application layer
//  ✓  This file imports nothing from Infrastructure layer
//  ✓  This file imports nothing from API layer
//  ✓  No NuGet packages that are not pure language utilities
// ============================================================

namespace HexagonalDemo.Domain.Orders;

/// <summary>
/// The Order aggregate root.
///
/// An aggregate root is the single entry point for all
/// operations on the Order aggregate. No external code should
/// directly modify the state of an Order; it must go through
/// the public methods defined here.
///
/// "Aggregate root" does NOT mean a god object. It means a
/// consistency boundary: everything inside this boundary must
/// always be valid together.
/// </summary>
public sealed class Order
{
    // --------------------------------------------------------
    //  IDENTITY
    //  --------
    //  The ID is the only thing that makes one Order different
    //  from another, even if all other properties are the same.
    //  We use Guid to guarantee uniqueness without a database.
    // --------------------------------------------------------

    /// <summary>
    /// The unique identifier for this order.
    /// Set once at creation; never changes (immutable identity).
    /// </summary>
    public Guid Id { get; }

    // --------------------------------------------------------
    //  STATE
    //  -----
    //  Private setters enforce the rule that state can only
    //  change through the aggregate's own methods. This is the
    //  core of the "rich domain model" — logic lives here, not
    //  in services or controllers.
    // --------------------------------------------------------

    /// <summary>
    /// The name or identifier of the customer who placed this order.
    ///
    /// In a production system, this would likely be a CustomerId
    /// (a typed Value Object referencing a Customer aggregate),
    /// rather than a raw string.
    /// </summary>
    public string CustomerName { get; private set; }

    /// <summary>
    /// The total monetary value of this order.
    ///
    /// In a production system, this would be a Money Value Object
    /// carrying both the amount and currency code, preventing
    /// accidental mixing of currencies.
    /// </summary>
    public decimal TotalAmount { get; private set; }

    /// <summary>
    /// The current lifecycle state of the order.
    /// Use the state-transition methods (Confirm, Ship, etc.)
    /// to change this — never set it directly.
    /// </summary>
    public OrderStatus Status { get; private set; }

    /// <summary>
    /// When the order was first created.
    /// Recorded in UTC so it is timezone-agnostic.
    /// </summary>
    public DateTime CreatedAtUtc { get; }

    // --------------------------------------------------------
    //  CONSTRUCTOR — CREATION INVARIANT
    //  ----------------------------------
    //  The constructor is where we enforce the rules that must
    //  be true the moment an Order comes into existence.
    //  We do NOT use object initializers or public setters
    //  because that would allow creating an invalid Order
    //  (e.g., empty customer name or negative total).
    // --------------------------------------------------------

    /// <summary>
    /// Creates a new Order in the <see cref="OrderStatus.Pending"/> state.
    ///
    /// This is the ONLY way to construct a valid Order object.
    /// All creation rules are enforced here.
    /// </summary>
    /// <param name="customerName">Must be non-empty.</param>
    /// <param name="totalAmount">Must be greater than zero.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when business rules for creation are violated.
    /// Domain layers throw domain-level exceptions, not
    /// infrastructure or HTTP status codes.
    /// </exception>
    public Order(string customerName, decimal totalAmount)
    {
        // Guard clauses enforce invariants at the boundary of
        // object creation. An invalid Order cannot be constructed.
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("Customer name is required.", nameof(customerName));

        if (totalAmount <= 0)
            throw new ArgumentException("Total amount must be positive.", nameof(totalAmount));

        // Assign identity — generated here so the domain controls
        // how IDs are created, not the database layer.
        Id = Guid.NewGuid();

        CustomerName = customerName;
        TotalAmount  = totalAmount;
        CreatedAtUtc = DateTime.UtcNow;

        // Every new order starts as Pending. This is a business rule,
        // not a technical default. The order must be confirmed before
        // it moves to any other state.
        Status = OrderStatus.Pending;
    }

    // --------------------------------------------------------
    //  BEHAVIOUR — STATE TRANSITION METHODS
    //  --------------------------------------
    //  Business behaviour lives here, not in application services
    //  or controllers. This is the "rich domain model" pattern.
    //
    //  Each method:
    //    1. Validates the precondition (is this transition legal?)
    //    2. Applies the state change
    //    3. (In a full implementation) raises a domain event
    //
    //  In the current placeholder there is no logic yet.
    //  The structure is here to show WHERE the logic belongs.
    // --------------------------------------------------------

    /// <summary>
    /// Confirms the order, moving it from Pending → Confirmed.
    ///
    /// Business rule: only a Pending order can be confirmed.
    /// Placeholder: guard clause will be added in the next step.
    /// </summary>
    public void Confirm()
    {
        // TODO: Guard — Status must be Pending
        // TODO: Raise OrderConfirmed domain event
        Status = OrderStatus.Confirmed;
    }

    /// <summary>
    /// Marks the order as shipped, moving it from Confirmed → Shipped.
    ///
    /// Business rule: only a Confirmed order can be shipped.
    /// Placeholder: guard clause will be added in the next step.
    /// </summary>
    public void Ship()
    {
        // TODO: Guard — Status must be Confirmed
        // TODO: Raise OrderShipped domain event
        Status = OrderStatus.Shipped;
    }

    /// <summary>
    /// Marks the order as delivered, moving it from Shipped → Delivered.
    ///
    /// Business rule: only a Shipped order can be delivered.
    /// Placeholder: guard clause will be added in the next step.
    /// </summary>
    public void Deliver()
    {
        // TODO: Guard — Status must be Shipped
        // TODO: Raise OrderDelivered domain event
        Status = OrderStatus.Delivered;
    }

    /// <summary>
    /// Cancels the order.
    ///
    /// Business rule: only Pending or Confirmed orders can be cancelled.
    /// A Shipped or Delivered order cannot be cancelled — that requires
    /// a Return process instead.
    /// Placeholder: guard clause will be added in the next step.
    /// </summary>
    public void Cancel()
    {
        // TODO: Guard — Status must be Pending or Confirmed
        // TODO: Raise OrderCancelled domain event
        Status = OrderStatus.Cancelled;
    }

    // --------------------------------------------------------
    //  EQUALITY
    //  ---------
    //  Entities are equal when their IDs are equal, regardless
    //  of the values of their other properties. This differs
    //  from Value Objects, which compare ALL properties.
    // --------------------------------------------------------

    /// <summary>
    /// Two Orders are the same if and only if their IDs match.
    /// </summary>
    public override bool Equals(object? obj)
        => obj is Order other && Id == other.Id;

    /// <summary>
    /// Hash code is derived solely from the identity, consistent
    /// with the Equals override above.
    /// </summary>
    public override int GetHashCode() => Id.GetHashCode();

    public override string ToString()
        => $"Order({Id}, Customer={CustomerName}, Status={Status}, Total={TotalAmount:C})";
}
