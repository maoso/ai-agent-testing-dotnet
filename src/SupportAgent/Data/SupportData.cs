using System.Text.Json;
using System.Text.Json.Serialization;
using SupportAgent.Models;

namespace SupportAgent.Data;

/// <summary>
/// Loads the synthetic orders and policy documents that back the support tools.
/// </summary>
public sealed class SupportData
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private SupportData(
        IReadOnlyList<Order> orders,
        IReadOnlyDictionary<string, PolicyDocument> policies)
    {
        Orders = orders;
        Policies = policies;
    }

    /// <summary>
    /// All known orders, loaded from <c>data/orders.json</c>.
    /// </summary>
    public IReadOnlyList<Order> Orders { get; }

    /// <summary>
    /// Policies keyed by file name without extension (for example, <c>shipping</c>).
    /// </summary>
    public IReadOnlyDictionary<string, PolicyDocument> Policies { get; }

    /// <summary>
    /// Loads support data from a directory. When <paramref name="dataDirectory"/> is
    /// omitted, the <c>data</c> folder next to the executing assembly is used.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">The data directory does not exist.</exception>
    /// <exception cref="FileNotFoundException">The orders file does not exist.</exception>
    /// <exception cref="InvalidDataException">The data files are empty or malformed.</exception>
    public static SupportData Load(string? dataDirectory = null)
    {
        var directory = dataDirectory ?? Path.Combine(AppContext.BaseDirectory, "data");
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException(
                $"Support data directory '{directory}' was not found. " +
                "Make sure the data folder is copied to the output directory.");
        }

        var orders = LoadOrders(Path.Combine(directory, "orders.json"));
        var policies = LoadPolicies(Path.Combine(directory, "policies"));

        return new SupportData(orders, policies);
    }

    /// <summary>
    /// Finds an order by ID using a case-insensitive comparison.
    /// </summary>
    public Order? FindOrder(string? orderId)
    {
        if (string.IsNullOrWhiteSpace(orderId))
        {
            return null;
        }

        var trimmed = orderId.Trim();
        return Orders.FirstOrDefault(
            order => string.Equals(order.OrderId, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<Order> LoadOrders(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Orders file '{path}' was not found.", path);
        }

        var json = File.ReadAllText(path);
        var orders = JsonSerializer.Deserialize<List<Order>>(json, SerializerOptions);

        if (orders is null || orders.Count == 0)
        {
            throw new InvalidDataException($"Orders file '{path}' did not contain any orders.");
        }

        return orders;
    }

    private static IReadOnlyDictionary<string, PolicyDocument> LoadPolicies(string directory)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Policies directory '{directory}' was not found.");
        }

        var policies = new Dictionary<string, PolicyDocument>(StringComparer.OrdinalIgnoreCase);

        foreach (var path in Directory.EnumerateFiles(directory, "*.md").OrderBy(
                     path => path,
                     StringComparer.Ordinal))
        {
            var key = Path.GetFileNameWithoutExtension(path);
            var content = File.ReadAllText(path);
            policies[key] = new PolicyDocument(key, ExtractTitle(content, key), content);
        }

        if (policies.Count == 0)
        {
            throw new InvalidDataException($"No Markdown policy files were found in '{directory}'.");
        }

        return policies;
    }

    private static string ExtractTitle(string content, string fallback)
    {
        foreach (var line in content.Split('\n'))
        {
            if (line.StartsWith("# ", StringComparison.Ordinal))
            {
                return line[2..].Trim();
            }
        }

        return fallback;
    }
}
