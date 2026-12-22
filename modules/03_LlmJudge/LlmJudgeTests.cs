using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Quality;
using Microsoft.Extensions.AI.Evaluation.Reporting;
using Microsoft.Extensions.AI.Evaluation.Reporting.Storage;

/// <summary>Grades the same answers with two ready-made judges and with one judge we wrote for our own problem.</summary>
[Category("Capability")]
public sealed class LlmJudgeTests
{
    private const string PromptVersion = "v1";
    private const string JudgeVersion = "v1";

    [Test]
    public async Task Compare_generic_judges_with_our_own()
    {
        ReportingConfiguration reporting = DiskBasedReportingConfiguration.Create(
            storageRootPath: Path.Combine(TestContext.CurrentContext.TestDirectory, "eval-results"),
            evaluators: [new RelevanceEvaluator(), new CoherenceEvaluator(), new PolicyJudge(JudgeVersion)],
            chatConfiguration: new ChatConfiguration(await Models.JudgeAsync()),
            enableResponseCaching: true, // caches the judge. The agent is called outside of the scenario, so it always runs.
            executionName: $"{DateTime.Now:yyyyMMdd-HHmmss}",
            tags: [$"prompt {PromptVersion}", $"judge {JudgeVersion}"]);

        TestContext.Out.WriteLine($"{"case",-16}{"relevance",-11}{"coherence",-11}follows policy");
        var verdicts = new List<bool>();

        var runs = await Runner.RunAsync(await Models.AgentAsync(), PromptVersion, Data.Cases);
        var results = await Runner.MapAsync(runs, async r =>
        {
            await using ScenarioRun scenario = await reporting.CreateScenarioRunAsync($"Trailhead.{r.Case.Id}", additionalTags: r.Case.Tags);
            return (r.Case, await scenario.EvaluateAsync(r.Run.Messages, FinalAnswer(r.Run)));
        });

        foreach (var (task, result) in results)
        {
            var policy = result.Get<BooleanMetric>(PolicyJudge.MetricName);
            if (policy.Value is { } verdict) verdicts.Add(verdict);
            TestContext.Out.WriteLine($"{task.Id,-16}{Score(result, RelevanceEvaluator.RelevanceMetricName),-11}"
                + $"{Score(result, CoherenceEvaluator.CoherenceMetricName),-11}{policy.Value?.ToString() ?? "no verdict",-7}{policy.Reason}");
        }

        TestContext.Out.WriteLine($"\nFollows policy: {Stats.Rate(verdicts.Count(v => v), verdicts.Count)}");

        // We measure here, we do not gate. The only thing that may break this test is a broken judge.
        Assert.That(verdicts, Has.Count.EqualTo(Data.Cases.Length), "Some answers got no verdict.");
    }

    // These judges read text. Tool calls are graded in module 5.
    private static ChatResponse FinalAnswer(AgentRun run) => new(new ChatMessage(ChatRole.Assistant, run.Answer));

    private static string Score(EvaluationResult result, string metric) => $"{result.Get<NumericMetric>(metric).Value:0} of 5";
}
