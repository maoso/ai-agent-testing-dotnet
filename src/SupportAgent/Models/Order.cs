namespace SupportAgent.Models;

/// <summary>
/// A synthetic customer order used by the sample support agent.
/// </summary>
public sealed record Order
{
    public required string OrderId { get; init; }

    public required string CustomerName { get; init; }

    public required string Item { get; init; }

    public required ProductCategory Category { get; init; }

    public required DateOnly OrderDate { get; init; }

    public required OrderStatus Status { get; init; }

    public required decimal AmountEur { get; init; }
}

/// <summary>
/// Product categories relevant to the returns policy.
/// </summary>
public enum ProductCategory
{
    Electronics,
    Home,
    Digital,
    Apparel
}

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
