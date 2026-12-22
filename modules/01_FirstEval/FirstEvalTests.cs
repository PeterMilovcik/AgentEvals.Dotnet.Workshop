using System.Collections.Concurrent;

/// <summary>
/// An eval is a test for something that is not fully predictable:
/// task (EvalCase) -> trial (AskAsync) -> grader (CaseGrader).
/// Red tests are expected here. They are findings about the agent, not bugs in the test.
/// </summary>
[Category("Capability")]
public sealed class FirstEvalTests
{
    private const string PromptVersion = "v1";

    // Both tests look at the same conversation, so each question is sent to the model only once.
    private static readonly ConcurrentDictionary<string, Task<AgentRun>> Runs = new();

    private static Task<AgentRun> RunAsync(EvalCase task) => Runs.GetOrAdd(task.Id, async _ =>
        await new SupportAgent(await Models.AgentAsync(), PromptVersion).AskAsync(task.Question));

    [TestCaseSource(typeof(Data), nameof(Data.Cases))]
    public async Task Says_the_right_thing(EvalCase task)
    {
        var run = await RunAsync(task);
        TestContext.Out.WriteLine($"Q: {task.Question}\nA: {run.Answer}");

        var check = CaseGrader.MentionsFacts(task, run);
        Assert.That(check.Passed, check.Detail);
    }

    [TestCaseSource(typeof(Data), nameof(Data.Cases))]
    public async Task Does_the_right_thing(EvalCase task)
    {
        var run = await RunAsync(task);
        TestContext.Out.WriteLine($"Q: {task.Question}\nTools: {string.Join(", ", run.ToolCalls.Select(c => c.Name))}");

        var check = CaseGrader.Outcome(task, run);
        Assert.That(check.Passed, check.Detail);
    }
}
