using System.ComponentModel;
using System.Globalization;
using SupportAgent.Data;
using SupportAgent.Models;

namespace SupportAgent.Tools;

/// <summary>
/// Deterministic, side-effect-free tools exposed to the support agent.
/// The methods return plain text so they are easy to inspect in tests and in
/// model transcripts.
/// </summary>
public sealed class SupportTools
{
    private const int RefundWindowDays = 30;

    private static readonly IReadOnlyDictionary<string, string[]> PolicyKeywords =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["shipping"] =
            [
                "shipping", "ship", "delivery", "deliver", "express", "standard",
                "courier", "postage", "free shipping"
            ],
            ["returns"] =
            [
                "return", "returns", "refund", "refunds", "money back", "digital",
                "30-day", "window", "non-refundable"
            ],
            ["warranty"] =
            [
                "warranty", "warranties", "guarantee", "repair", "replacement",
                "defect", "defective", "accidental", "hardware"
            ]
        };

    private readonly SupportData _data;
    private readonly TimeProvider _timeProvider;

    public SupportTools(SupportData data, TimeProvider? timeProvider = null)
    {
        _data = data ?? throw new ArgumentNullException(nameof(data));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Returns the status and details of an order.
    /// </summary>
    [Description("Get the status, item, amount, and order date for a Contoso order by order ID.")]
    public string GetOrderStatus(
        [Description("The order ID, for example ORD-1001.")] string orderId)
    {
        var order = _data.FindOrder(orderId);
        if (order is null)
        {
            return UnknownOrder(orderId);
        }

        return $"Order {order.OrderId} for {order.CustomerName}: " +
               $"\"{order.Item}\" ({order.Category}), {FormatEuro(order.AmountEur)}, " +
               $"ordered {order.OrderDate:yyyy-MM-dd}. " +
               $"Current status: {FormatStatus(order.Status)}.";
    }

    /// <summary>
    /// Applies the returns policy to an order and explains the outcome.
    /// </summary>
    [Description("Check whether a Contoso order is eligible for a refund under the 30-day returns policy.")]
    public string CheckRefundEligibility(
        [Description("The order ID, for example ORD-1001.")] string orderId)
    {
        var order = _data.FindOrder(orderId);
        if (order is null)
        {
            return UnknownOrder(orderId);
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            return $"Order {order.OrderId} is not eligible for a refund because the order was cancelled.";
        }

        if (order.Status != OrderStatus.Delivered)
        {
            return $"Order {order.OrderId} is not eligible for a refund yet because its status is " +
                   $"{FormatStatus(order.Status)}. Refunds can be assessed after delivery.";
        }

        if (order.Category == ProductCategory.Digital)
        {
            return $"Order {order.OrderId} is not eligible for a refund. " +
                   $"Digital goods such as \"{order.Item}\" are non-refundable once delivered.";
        }

        // The synthetic dataset has no separate delivery date, so the order date is
        // used as the start of the return window. A production system would use the
        // carrier-confirmed delivery date instead.
        var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
        var daysSinceOrder = today.DayNumber - order.OrderDate.DayNumber;

        if (daysSinceOrder < 0)
        {
            return $"Order {order.OrderId} is not eligible for a refund because the order date is in the future.";
        }

        if (daysSinceOrder > RefundWindowDays)
        {
            return $"Order {order.OrderId} is not eligible for a refund. " +
                   $"The order was placed {daysSinceOrder} days ago, outside the " +
                   $"{RefundWindowDays}-day return window.";
        }

        return $"Order {order.OrderId} is eligible for a refund. " +
               $"The order was placed {daysSinceOrder} days ago, within the " +
               $"{RefundWindowDays}-day return window, and \"{order.Item}\" is a physical item.";
    }

    /// <summary>
    /// Searches the shipping, returns, and warranty policies for a topic.
    /// </summary>
    [Description("Search Contoso shipping, returns, and warranty policies. Use a short topic such as 'shipping', 'refund', or 'warranty'.")]
    public string SearchPolicies(
        [Description("A short policy topic, for example 'shipping', 'refund', or 'warranty'.")] string topic)
    {
        if (string.IsNullOrWhiteSpace(topic))
        {
            return $"Please provide a policy topic. Available topics: {AvailableTopics()}.";
        }

        var normalizedTopic = topic.Trim().ToLowerInvariant();

        var matches = _data.Policies.Values
            .Select(policy => new { Policy = policy, Score = ScorePolicy(policy, normalizedTopic) })
            .Where(match => match.Score > 0)
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.Policy.Key, StringComparer.Ordinal)
            .ToList();

        if (matches.Count == 0)
        {
            return $"No policy found for \"{topic.Trim()}\". Available topics: {AvailableTopics()}.";
        }

        var bestMatch = matches[0].Policy;
        return $"Policy: {bestMatch.Title}\n\n{bestMatch.Content.Trim()}";
    }

    private static int ScorePolicy(PolicyDocument policy, string normalizedTopic)
    {
        if (!PolicyKeywords.TryGetValue(policy.Key, out var keywords))
        {
            return 0;
        }

        var score = 0;

        foreach (var keyword in keywords)
        {
            if (normalizedTopic.Contains(keyword, StringComparison.Ordinal))
            {
                // Longer keywords are stronger signals than short, generic ones.
                score += keyword.Length >= 8 ? 2 : 1;
            }
        }

        // A direct phrase match against the policy body is the strongest signal.
        if (policy.Content.Contains(normalizedTopic, StringComparison.OrdinalIgnoreCase))
        {
            score += 3;
        }

        return score;
    }

    private string AvailableTopics() =>
        string.Join(
            ", ",
            _data.Policies.Keys
                .OrderBy(key => key, StringComparer.Ordinal)
                .Select(DisplayTopic));

    private static string DisplayTopic(string key) =>
        key.Equals("returns", StringComparison.OrdinalIgnoreCase) ? "returns/refunds" : key;

    private static string UnknownOrder(string? orderId)
    {
        var displayId = string.IsNullOrWhiteSpace(orderId) ? "(missing)" : orderId.Trim();
        return $"No order found with ID \"{displayId}\". Please check the order number and try again.";
    }

    private static string FormatEuro(decimal amount) =>
        $"€{amount.ToString("0.00", CultureInfo.InvariantCulture)}";

    private static string FormatStatus(OrderStatus status) =>
        status switch
        {
            OrderStatus.InTransit => "In transit",
            _ => status.ToString()
        };
}
