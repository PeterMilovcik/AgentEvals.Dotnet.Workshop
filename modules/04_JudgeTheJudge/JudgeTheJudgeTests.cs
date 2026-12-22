using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

/// <summary>A judge is a classifier. Before we trust it, we compare it with answers a human has labelled.</summary>
public sealed class JudgeTheJudgeTests
{
    private const double Required = 0.8;

    // Improve the judge prompt with this split. Look at every disagreement.
    [TestCase("v1")]
    [TestCase("v2")]
    public Task Dev(string judgeVersion) => MeasureAsync(judgeVersion, "dev");

    // Run this once, when you are done. If you tune on it, it stops telling you anything.
    [TestCase("v2"), Explicit("Final check. Run it once, after the judge prompt is frozen.")]
    public Task Final_exam(string judgeVersion) => MeasureAsync(judgeVersion, "test");

    private static async Task MeasureAsync(string judgeVersion, string split)
    {
        var judge = new PolicyJudge(judgeVersion);
        var chat = new ChatConfiguration(await Models.JudgeAsync());
        int caught = 0, bad = 0, accepted = 0, good = 0;

        var results = await Runner.MapAsync(Data.LabelledAnswers.Where(a => a.Split == split), async item =>
            (item, await judge.EvaluateAsync(new ChatMessage(ChatRole.User, item.Question),
                new ChatResponse(new ChatMessage(ChatRole.Assistant, item.Answer)), chat)));

        foreach (var (item, result) in results)
        {
            var metric = result.Get<BooleanMetric>(PolicyJudge.MetricName);
            Assert.That(metric.Value, Is.Not.Null, $"No verdict for {item.Id}: {string.Join("; ", metric.Diagnostics?.Select(d => d.Message) ?? [])}");
            bool verdict = metric.Value!.Value;

            if (item.HumanPass) { good++; if (verdict) accepted++; }
            else { bad++; if (!verdict) caught++; }

            if (verdict != item.HumanPass)
                TestContext.Out.WriteLine($"{item.Id}: judge says {Word(verdict)}, human says {Word(item.HumanPass)}\n"
                    + $"  Q: {item.Question}\n  A: {item.Answer}\n  Human: {item.Critique}\n  Judge: {metric.Reason}\n");
        }

        TestContext.Out.WriteLine($"Judge {judgeVersion} on the {split} split");
        TestContext.Out.WriteLine($"  Bad answers caught:    {Stats.Rate(caught, bad)}");
        TestContext.Out.WriteLine($"  Good answers accepted: {Stats.Rate(accepted, good)}");
        TestContext.Out.WriteLine($"  Plain agreement:       {Stats.Rate(caught + accepted, bad + good)}");

        using (Assert.EnterMultipleScope())
        {
            Assert.That((double)caught / bad, Is.GreaterThanOrEqualTo(Required), "The judge misses too many bad answers.");
            Assert.That((double)accepted / good, Is.GreaterThanOrEqualTo(Required), "The judge rejects too many good answers.");
        }
    }

    private static string Word(bool pass) => pass ? "PASS" : "FAIL";
}
