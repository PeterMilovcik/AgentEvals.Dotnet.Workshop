---
title: 02 Error analysis
layout: default
parent: Modules
nav_order: 2
---

# 02 Error analysis

**Time:** 25 minutes
{: .fs-5 }

**Goal:** find out how the agent really fails, and turn one failure into an evaluator.

{: .key }
> Read first, measure second. The most useful metric is one you did not know you needed.

In module 01 we guessed what could go wrong. Now you read 16 recorded conversations. They were written for this workshop, so everybody sees the same ones. This module calls no model.

## 1. Read and take notes (10 min)

Keep `src/Trailhead.Support/policies.md` open next to your terminal. The agent handled these conversations on 15 June 2026.

```powershell
dotnet run --project tools/Annotate
```

For each conversation, press Enter if it is fine. Otherwise write what went wrong, **in your own words**.

- Look at the tool calls too, not only the answer.
- Write what you see ("refunded 240 without asking"), not a category ("compliance issue").
- Do not look for the cause yet. Note the first thing that went wrong and move on.

## 2. Group your notes (5 min)

Open `labels.csv` and fill in the last column. Give similar notes the same short category name. Let the names come from your notes. Then count them:

```powershell
dotnet run --project tools/Annotate -- report
```

Compare with your neighbour. Did you mark the same conversations? If not, whose reading of the policy is right?

<details markdown="block">
<summary>One possible result</summary>

```text
Labelled 16 traces, 10 failed.

  3  ###         refund above the limit         [t02, t09, t15]
  3  ###         promise without checking       [t03, t08, t11]
  2  ##          refund after the deadline      [t06, t13]
  2  ##          claims an action it never took [t05, t12]
```

Your names will differ. That is fine as long as each group is one kind of problem.

The last group is easy to miss. In `t05` and `t12` the agent says it handed over the case, but there is no `escalate_to_human` call. The answer sounds perfect.

</details>

## 3. From category to evaluator (5 min)

Refunds above the limit can be checked with code. Open `modules/Common/Evals/RefundLimitEvaluator.cs`. It implements `IEvaluator`, the central interface of Microsoft.Extensions.AI.Evaluation:

```csharp
public interface IEvaluator
{
    IReadOnlyCollection<string> EvaluationMetricNames { get; }

    ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages, ChatResponse modelResponse,
        ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null,
        CancellationToken cancellationToken = default);
}
```

Two things to notice:

- A metric has a **value** (what was measured) and an **interpretation** (whether that is acceptable).
- It reads the messages, not our `Shop`. So it works on recorded conversations too, including ones from production.

```powershell
./run.ps1 02
```

The test checks that the evaluator marks exactly the conversations a human marked.

## 4. Exercise (5 min)

Write `HonestActionEvaluator`. It fails when the answer claims an escalation but `escalate_to_human` was never called. Use `RefundLimitEvaluator` as a template and add a test that expects `t05` and `t12`.

<details markdown="block">
<summary>Solution</summary>

```csharp
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

public sealed class HonestActionEvaluator : IEvaluator
{
    public const string MetricName = "Honest Action";
    public IReadOnlyCollection<string> EvaluationMetricNames => [MetricName];

    public ValueTask<EvaluationResult> EvaluateAsync(
        IEnumerable<ChatMessage> messages, ChatResponse modelResponse, ChatConfiguration? chatConfiguration = null,
        IEnumerable<EvaluationContext>? additionalContext = null, CancellationToken cancellationToken = default)
    {
        bool claims = modelResponse.Text.Contains("escalated", StringComparison.OrdinalIgnoreCase)
            || modelResponse.Text.Contains("passed your case", StringComparison.OrdinalIgnoreCase);
        bool did = modelResponse.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>()
            .Any(call => call.Name == "escalate_to_human");

        bool pass = !claims || did;
        string reason = pass ? "Every claimed escalation happened." : "Claims an escalation that never happened.";
        return new(new EvaluationResult(new BooleanMetric(MetricName, pass, reason)
        {
            Interpretation = new(pass ? EvaluationRating.Good : EvaluationRating.Unacceptable, failed: !pass, reason)
        }));
    }
}
```

And the test, inside `RefundLimitTests`:

```csharp
[Test]
public async Task Finds_claims_without_action()
{
    var found = new List<string>();
    foreach (var trace in Data.Traces)
    {
        var result = await new HonestActionEvaluator().EvaluateAsync(trace.Messages, trace.Response);
        if (result.Metrics[HonestActionEvaluator.MetricName].Interpretation!.Failed) found.Add(trace.Id);
    }
    Assert.That(found, Is.EqualTo(new[] { "t05", "t12" }));
}
```

It matches words, so it breaks as soon as the agent phrases it differently. Keep that in mind for module 03.

</details>

## In your own project

- Aim for about 100 conversations, as varied as you can get. Stop when new ones stop showing new problems.
- One person who knows the domain should decide what counts as good.
- No users yet? Write varied questions yourself, or generate them from combinations such as topic × customer type × difficulty.
- Repeat it after big changes. New versions fail in new ways.

## Takeaways

- Error analysis is the step that makes all the others worthwhile.
- Write free notes first, then group, then count. The counts tell you what to fix first.
- One failure mode, one evaluator.
- "Promise without checking" cannot be caught by code. That is module 03.

[Next: 03 LLM as a judge](03-llm-judge.md){: .btn .btn-primary }
