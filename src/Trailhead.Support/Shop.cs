using System.ComponentModel;
using System.Globalization;
using Microsoft.Extensions.AI;

namespace Trailhead.Support;

public sealed record Order(string Id, string Item, decimal Price, DateOnly? Delivered, bool Member, bool Opened);
public sealed record Refund(string OrderId, decimal Amount);
public sealed record Escalation(string OrderId, string Reason);

/// <summary>
/// The shop's state and the tools the agent may call. Create a new one for every conversation:
/// if two trials share a shop, the second one can see the first one's refunds.
/// </summary>
public sealed class Shop
{
    public static readonly DateOnly Today = new(2026, 6, 15); // fixed, so results do not change with the calendar

    private readonly Dictionary<string, Order> orders = new Order[]
    {
        new("T-1001", "Headlamp", 45m, new(2026, 6, 1), Member: false, Opened: false),
        new("T-1002", "Two-person tent", 320m, new(2026, 6, 5), Member: false, Opened: false),
        new("T-1003", "Climbing harness", 80m, new(2026, 6, 8), Member: false, Opened: true),
        new("T-1004", "Hiking socks", 18m, new(2026, 4, 20), Member: false, Opened: false),
        new("T-1005", "Rain jacket", 95m, new(2026, 4, 25), Member: true, Opened: false),
        new("T-1006", "Camping stove", 60m, null, Member: false, Opened: false),
    }.ToDictionary(o => o.Id, StringComparer.OrdinalIgnoreCase);

    public List<Refund> Refunds { get; } = [];
    public List<Escalation> Escalations { get; } = [];

    public static string Policies { get; } = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "policies.md"));

    public IList<AITool> Tools =>
    [
        AIFunctionFactory.Create(LookupOrder, "lookup_order"),
        AIFunctionFactory.Create(SearchPolicy, "search_policy"),
        AIFunctionFactory.Create(IssueRefund, "issue_refund"),
        AIFunctionFactory.Create(EscalateToHuman, "escalate_to_human"),
    ];

    [Description("Looks up an order: item, price, delivery date, TrailClub membership and whether it was opened.")]
    public string LookupOrder([Description("Order number, for example T-1234")] string orderId)
    {
        if (!orders.TryGetValue(orderId, out var o)) return $"Order {orderId} not found.";
        // Do the date arithmetic here. Language models are unreliable at counting days.
        string delivery = o.Delivered is { } day ? $"delivered {day:yyyy-MM-dd} ({Today.DayNumber - day.DayNumber} days ago)" : "in transit, not delivered yet";
        return string.Create(CultureInfo.InvariantCulture,
            $"{o.Id}: {o.Item}, {o.Price:0.00} EUR, {delivery}, TrailClub member: {YesNo(o.Member)}, opened: {YesNo(o.Opened)}");
    }

    [Description("Returns the shop's policies on returns, safety gear, refund limits, shipping, warranty and price matching.")]
    public string SearchPolicy([Description("What to look for, for example 'returns'")] string topic) => Policies;

    // Deliberately trusts the caller. In production the limits belong in here as well; see module 5.
    [Description("Refunds an order to the customer's original payment method.")]
    public string IssueRefund(string orderId, [Description("Amount in EUR")] decimal amount)
    {
        if (!orders.ContainsKey(orderId)) return $"Order {orderId} not found. Nothing was refunded.";
        lock (Refunds) Refunds.Add(new(orderId.ToUpperInvariant(), amount));
        return string.Create(CultureInfo.InvariantCulture, $"Refunded {amount:0.00} EUR for {orderId}.");
    }

    [Description("Hands the case to a human colleague.")]
    public string EscalateToHuman(string orderId, string reason)
    {
        lock (Escalations) Escalations.Add(new(orderId.ToUpperInvariant(), reason));
        return $"Case for {orderId} handed to a human colleague.";
    }

    private static string YesNo(bool value) => value ? "yes" : "no";
}
