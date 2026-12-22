using Microsoft.Extensions.AI;
using Trailhead.Support;

namespace Workshop.Evals;

public static class Runner
{
    /// <summary>Runs every case <paramref name="trials"/> times, a few at once. Each trial gets a fresh shop.</summary>
    public static async Task<IReadOnlyList<(EvalCase Case, int Trial, AgentRun Run)>> RunAsync(
        IChatClient model, string promptVersion, IEnumerable<EvalCase> cases, int trials = 1, int parallel = 4)
    {
        var agent = new SupportAgent(model, promptVersion);
        using var slots = new SemaphoreSlim(parallel);
        var work = from c in cases from trial in Enumerable.Range(1, trials) select RunOne(c, trial);
        return await Task.WhenAll(work);

        async Task<(EvalCase, int, AgentRun)> RunOne(EvalCase task, int trial)
        {
            await slots.WaitAsync();
            try { return (task, trial, await agent.AskAsync(task.Question)); }
            finally { slots.Release(); }
        }
    }
}
