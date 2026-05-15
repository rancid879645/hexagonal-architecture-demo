// ============================================================
//  LAYER: Domain
//  FILE:  Orders/OrderStatus.cs
// ============================================================
//
//  WHY THIS FILE EXISTS IN THE DOMAIN LAYER
//  -----------------------------------------
//  Domain is the innermost layer of the hexagon. It contains
//  ONLY pure business concepts — no HTTP, no databases, no
//  framework dependencies. Every other layer depends on this
//  one; this layer depends on nothing.
//
//  An ORDER STATUS is a core business concept. The business
//  owns the definition of what states an order can be in and
//  what transitions are allowed. It does NOT belong in the
//  database schema, in a controller, or in a DTO.
//
//  HEXAGONAL ARCHITECTURE PLACEMENT
//  ----------------------------------
//                   ┌─────────────────────────────────┐
//                   │            DOMAIN                │  ← we are here
//                   │   (entities, value objects,      │
//                   │    domain events, interfaces)    │
//                   └─────────────────────────────────┘
//                              ↑  ↑
//          Application layer depends on Domain (inward arrow)
//          Infrastructure layer depends on Application → Domain
//          API layer depends on Application → Domain
//
//  ENUM vs VALUE OBJECT
//  ---------------------
//  A simple, closed set of states is fine as an enum.
//  If the states gained their own behaviour (e.g., "a
//  Shipped order must have a tracking number") you would
//  promote this to a Value Object or even a State pattern.
// ============================================================

namespace HexagonalDemo.Domain.Orders;

/// <summary>
/// Represents the lifecycle states an Order can pass through.
///
/// Business rules encoded here (by convention, not enforced yet):
///   Pending  → Confirmed  → Shipped  → Delivered
///                        ↘ Cancelled
///
/// Only the Order entity (aggregate root) is responsible for
/// deciding when a transition is valid. Status is never set
/// directly from outside the aggregate.
/// </summary>
public enum OrderStatus
{
    /// <summary>
    /// The order has been created but not yet reviewed or confirmed.
    /// This is the initial state of every new Order.
    /// </summary>
    Pending,

    /// <summary>
    /// The order has been reviewed and accepted by the system.
    /// Inventory has been reserved at this point.
    /// </summary>
    Confirmed,

    /// <summary>
    /// The order has left the warehouse and is in transit.
    /// </summary>
    Shipped,

    /// <summary>
    /// The order has been received by the customer.
    /// This is a terminal state — no further transitions allowed.
    /// </summary>
    Delivered,

    /// <summary>
    /// The order was cancelled before shipping.
    /// This is a terminal state — cannot be reactivated.
    /// </summary>
    Cancelled
}
