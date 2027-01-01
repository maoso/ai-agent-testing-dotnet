namespace SupportAgent.Models;

/// <summary>
/// Lifecycle states for an order.
/// </summary>
public enum OrderStatus
{
    Pending,
    Shipped,
    InTransit,
    Delivered,
    Cancelled
}
