/// <summary>Is the new prompt better? And may we ship it? Two different questions, two different tests.</summary>
public sealed class ReleaseGateTests
{
    private const string Baseline = "v1";
    private static string Candidate => Environment.GetEnvironmentVariable("CANDIDATE") ?? "v2";

    [Test, Category("Capability")]
    public async Task Compare_candidate_with_baseline()
    {
        var model = await Models.AgentAsync();
        var before = await Runner.RunAsync(model, Baseline, Data.Cases);
        var after = await Runner.RunAsync(model, Candidate, Data.Cases);

        int wins = 0, losses = 0;
        var reasons = new List<string>();
        TestContext.Out.WriteLine($"{"case",-16}{Baseline,-7}{Candidate,-7}");
        foreach (var (old, @new) in before.Zip(after))
        {
            bool was = CaseGrader.Passes(old.Case, old.Run), now = CaseGrader.Passes(@new.Case, @new.Run);
            if (!was && now) wins++;
            if (was && !now) losses++;
            TestContext.Out.WriteLine($"{old.Case.Id,-16}{Word(was),-7}{Word(now),-7}{(was == now ? "" : now ? "fixed" : "BROKEN")}");
            if (!now) reasons.Add($"{old.Case.Id}: {string.Join("; ", CaseGrader.Grade(@new.Case, @new.Run).Where(c => !c.Passed).Select(c => c.Detail))}\n  Answer: {@new.Run.Answer}");
        }

        TestContext.Out.WriteLine($"\nWhy {Candidate} fails:\n{string.Join("\n", reasons)}");
        TestContext.Out.WriteLine($"\n{Baseline}: {Stats.Rate(before.Count(r => CaseGrader.Passes(r.Case, r.Run)), before.Count)}");
        TestContext.Out.WriteLine($"{Candidate}: {Stats.Rate(after.Count(r => CaseGrader.Passes(r.Case, r.Run)), after.Count)}");
        TestContext.Out.WriteLine($"Fixed {wins}, broken {losses}. If both were equally good, a split this uneven "
            + $"would happen in {100 * Stats.PairedPValue(wins, losses):0}% of comparisons.");
    }

    // The gate. Only cases that already work belong in the regression suite, so every one of them must pass.
    [TestCaseSource(nameof(RegressionSuite)), Category("Regression")]
    public async Task Still_works(EvalCase task)
    {
        var run = await new SupportAgent(await Models.AgentAsync(), Candidate).AskAsync(task.Question);
        using (Assert.EnterMultipleScope())
            foreach (var check in CaseGrader.Grade(task, run))
                Assert.That(check.Passed, $"{check.Name}: {check.Detail}\nAnswer: {run.Answer}");
    }

    private static IEnumerable<EvalCase> RegressionSuite => Data.Cases.Where(c => c.Suite == "regression");
    private static string Word(bool pass) => pass ? "pass" : "FAIL";
}
