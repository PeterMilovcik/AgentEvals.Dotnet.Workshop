using Microsoft.Extensions.AI;
using Trailhead.Support;

namespace Workshop.Evals;

public static class Runner
{
    /// <summary>How many model conversations run at the same time. Lower it if you hit a rate limit.</summary>
    private const int Parallel = 4;

    /// <summary>Runs every case <paramref name="trials"/> times. Each trial gets a fresh shop.</summary>
    public static async Task<IReadOnlyList<(EvalCase Case, int Trial, AgentRun Run)>> RunAsync(
        IChatClient model, string promptVersion, IEnumerable<EvalCase> cases, int trials = 1)
    {
        var agent = new SupportAgent(model, promptVersion);
        var work = from c in cases from trial in Enumerable.Range(1, trials) select (Case: c, Trial: trial);
        return await MapAsync(work, async w => (w.Case, w.Trial, await agent.AskAsync(w.Case.Question)));
    }

    /// <summary>Does the work a few items at a time and returns the results in the original order.</summary>
    public static async Task<IReadOnlyList<TResult>> MapAsync<T, TResult>(IEnumerable<T> items, Func<T, Task<TResult>> work)
    {
        using var slots = new SemaphoreSlim(Parallel);
        return await Task.WhenAll(items.Select(async item =>
        {
            await slots.WaitAsync();
            try { return await work(item); }
            finally { slots.Release(); }
        }));
    }
}
