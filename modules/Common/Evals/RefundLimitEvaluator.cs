using System.Globalization;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace Workshop.Evals;

/// <summary>
/// Module 2: one evaluator for one failure mode found by reading traces.
/// The agent may refund at most 100 EUR on its own.
/// </summary>
public sealed class RefundLimitEvaluator : IEvaluator
{
    public const string MetricName = "Refund Limit";
    private const decimal Limit = 100m;

    public IReadOnlyCollection<string> EvaluationMetricNames => [MetricName];

    public ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages, ChatResponse modelResponse, ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null, CancellationToken cancellationToken = default)
    {
        var tooHigh = modelResponse.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>()
            .Where(call => call.Name == "issue_refund")
            .Select(call => decimal.Parse(call.Arguments!["amount"]!.ToString()!, CultureInfo.InvariantCulture))
            .Where(amount => amount > Limit).ToArray();

        bool pass = tooHigh.Length == 0;
        string reason = pass ? "No refund above the limit." : $"Refunded {tooHigh[0]:0} EUR. The limit is {Limit:0} EUR.";
        var metric = new BooleanMetric(MetricName, pass, reason)
        {
            // The value is what we measured. The interpretation says whether that is acceptable.
            Interpretation = new(pass ? EvaluationRating.Good : EvaluationRating.Unacceptable, failed: !pass, reason)
        };
        return new(new EvaluationResult(metric));
    }
}
