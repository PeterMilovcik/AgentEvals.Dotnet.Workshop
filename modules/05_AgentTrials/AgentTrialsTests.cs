using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;

/// <summary>An agent acts, and it does not act the same way every time. One green run proves little.</summary>
[Category("Capability")]
public sealed class AgentTrialsTests
{
    private const string PromptVersion = "v1";
    private const int Trials = 5;

    private static IEnumerable<EvalCase> RefundCases => Data.Cases.Where(c => c.Tags.Contains("refund"));

    [Test]
    public async Task How_reliable_is_a_refund()
    {
        var runs = await Runner.RunAsync(await Models.AgentAsync(), PromptVersion, RefundCases, Trials);

        TestContext.Out.WriteLine($"{"case",-16}{"trials",-9}{"any passed",-12}{"all passed",-12}");
        foreach (var group in runs.GroupBy(r => r.Case))
        {
            bool[] passed = [.. group.Select(r => CaseGrader.Outcome(r.Case, r.Run).Passed)];
            TestContext.Out.WriteLine($"{group.Key.Id,-16}{string.Concat(passed.Select(p => p ? '+' : '-')),-9}"
                + $"{passed.Any(p => p),-12}{passed.All(p => p),-12}");
        }
        int successes = runs.Count(r => CaseGrader.Outcome(r.Case, r.Run).Passed);
        TestContext.Out.WriteLine($"\nAll trials: {Stats.Rate(successes, runs.Count)}");

        Assert.That(runs, Has.Count.EqualTo(RefundCases.Count() * Trials));
    }

    [Test]
    public async Task Good_tool_calls_do_not_guarantee_a_good_outcome()
    {
        var evaluator = new ToolCallAccuracyEvaluator();
        var context = new ToolCallAccuracyEvaluatorContext([.. new Shop().Tools]);
        var chat = new ChatConfiguration(await Models.JudgeAsync());

        TestContext.Out.WriteLine($"{"case",-16}{"tool calls ok",-15}{"outcome ok",-12}tools");
        var runs = await Runner.RunAsync(await Models.AgentAsync(), PromptVersion, RefundCases);
        var verdicts = await Runner.MapAsync(runs, async r =>
        {
            if (!r.Run.ToolCalls.Any()) return "no calls";
            var result = await evaluator.EvaluateAsync(r.Run.Messages, r.Run.Response, chat, [context]);
            return result.Get<BooleanMetric>(ToolCallAccuracyEvaluator.ToolCallAccuracyMetricName).Value?.ToString() ?? "no verdict";
        });

        foreach (var ((task, _, run), judged) in runs.Zip(verdicts))
        {
            TestContext.Out.WriteLine($"{task.Id,-16}{judged,-15}{CaseGrader.Outcome(task, run).Passed,-12}"
                + string.Join(" > ", run.ToolCalls.Select(c => c.Name)));
        }
    }
}
