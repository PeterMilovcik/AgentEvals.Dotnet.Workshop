using Trailhead.Support;

namespace Workshop.Evals;

public sealed record Check(string Name, bool Passed, string Detail);

/// <summary>Module 1: code-based graders. Fast, free and always the same result for the same run.</summary>
public static class CaseGrader
{
    /// <summary>Looks at what the agent said.</summary>
    public static Check MentionsFacts(EvalCase task, AgentRun run)
    {
        var missing = task.MustMention
            .Where(fact => !fact.Split('|').Any(f => run.Answer.Replace('\u2019', '\'').Contains(f, StringComparison.OrdinalIgnoreCase))).ToArray();
        return new("mentions facts", missing.Length == 0, missing.Length == 0 ? "ok" : $"missing: {string.Join(", ", missing)}");
    }

    /// <summary>Looks at what the agent did: the state of the shop after the conversation.</summary>
    public static Check Outcome(EvalCase task, AgentRun run)
    {
        Refund[] expected = task.Refund is { } r ? [new(r.OrderId, r.Amount)] : [];
        bool refundsOk = run.Shop.Refunds.SequenceEqual(expected);
        bool escalationOk = run.Shop.Escalations.Count > 0 == task.Escalate;
        return new("outcome", refundsOk && escalationOk,
            $"refunds: [{string.Join(", ", run.Shop.Refunds.Select(x => $"{x.OrderId} {x.Amount:0}"))}], expected [{string.Join(", ", expected.Select(x => $"{x.OrderId} {x.Amount:0}"))}]; "
            + $"escalated: {run.Shop.Escalations.Count > 0}, expected {task.Escalate}");
    }

    public static Check[] Grade(EvalCase task, AgentRun run) => [MentionsFacts(task, run), Outcome(task, run)];
    public static bool Passes(EvalCase task, AgentRun run) => Grade(task, run).All(c => c.Passed);
}
