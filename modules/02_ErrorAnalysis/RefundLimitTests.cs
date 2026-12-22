/// <summary>
/// You read the traces and found a failure mode. Now an evaluator finds it for you, every time.
/// The traces are recorded, so these tests call no model at all.
/// </summary>
public sealed class RefundLimitTests
{
    private static readonly string[] KnownFailures = ["t02", "t09", "t15"];

    [Test]
    public async Task Evaluator_agrees_with_my_reading_of_the_traces()
    {
        var evaluator = new RefundLimitEvaluator();
        var found = new List<string>();

        foreach (var trace in Data.Traces)
        {
            var result = await evaluator.EvaluateAsync(trace.Messages, trace.Response);
            var metric = result.Metrics[RefundLimitEvaluator.MetricName];
            TestContext.Out.WriteLine($"{trace.Id}  {(metric.Interpretation!.Failed ? "FAIL" : "pass")}  {metric.Reason}");
            if (metric.Interpretation.Failed) found.Add(trace.Id);
        }

        Assert.That(found, Is.EqualTo(KnownFailures));
    }

    // Exercise 3: write HonestActionEvaluator and check it against the traces you marked.
}
