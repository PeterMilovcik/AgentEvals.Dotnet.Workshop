---
title: 05 Agent trials
layout: default
parent: Modules
nav_order: 5
---

# 05 Agent trials

**Time:** 25 minutes
{: .fs-5 }

**Goal:** measure an agent that acts, and that does not act the same way every time.

{: .key }
> One green run shows that it **can** work. Several show how often it **does**.

So far each question ran once. If you ran module 01 twice with a real model, you may have seen different results.

## 1. Repeat it (6 min)

Open `modules/05_AgentTrials/AgentTrialsTests.cs`. The first test runs each refund task five times and grades the outcome with the code grader from module 01.

```powershell
./run.ps1 05
```

In scripted mode:

```text
case            trials   any passed  all passed
refund-simple   +++++    True        True
refund-late     -----    False       False
refund-member   -++-+    True        False
refund-large    -----    False       False
refund-harness  -----    False       False
```

`refund-member` is the interesting one. Run it once, and you may conclude either that it works or that it is broken. Both conclusions would be wrong. The order of `+` and `-` can change between runs.

With a real model the pattern is similar, but other tasks may be unstable. `gpt-4o-mini` refunded the 320 EUR tent in every trial, and handled the opened harness correctly almost every time.

## 2. any or all? (5 min)

- **any passed** (pass@k): at least one of the trials worked.
- **all passed** (pass^k): every trial worked.

Which one fits each product?

1. A tool that suggests five code fixes, and a developer picks one
2. Our refund agent
3. An agent that writes three draft emails for review

<details markdown="block">
<summary>Answer</summary>

1 and 3: any. A person chooses, so one good result is enough. 2: all. Every customer gets exactly one attempt.

If a single trial works 75% of the time, five in a row work only 24% of the time (0.75⁵).

</details>

## 3. Path or outcome? (6 min)

The second test uses `ToolCallAccuracyEvaluator`. It is a built-in judge that asks whether each tool call was relevant and had sensible parameters. In scripted mode:

```text
case            tool calls ok  outcome ok  tools
refund-late     True           False       lookup_order > issue_refund
refund-large    True           False       lookup_order > issue_refund
```

The customer asked for a refund, and the agent called `issue_refund` with the right order and amount. As a tool call that looks fine. As a decision it is wrong. The scripted score is fixed, so check what a real judge says.

Should we therefore test the exact order of the calls, for example "lookup, then policy, then refund"? Usually not. An agent that checks the policy first is just as good. Grade the outcome, and use tool call checks to understand **why** something failed.

## 4. Exercises (8 min)

**A. Measure the new prompt.** Set `PromptVersion` to `"v2"` and run again. What happened to the tasks that worked before?

<details markdown="block">
<summary>Solution</summary>

With the scripted model, all wrong refunds are gone. But `refund-simple` and `refund-member` now fail in every trial: the agent escalates them. The new prompt made it too careful. Real models may react less strongly. Module 06 deals with this.

</details>

**B. Move the rule into the tool.** An eval tells you that the limit gets broken. It does not prevent it. Change `IssueRefund` in `Shop.cs` so that it refuses amounts above 100 EUR.

<details markdown="block">
<summary>Solution</summary>

```csharp
if (amount > 100m) return "Refused: refunds above 100 EUR need a human colleague. Use escalate_to_human.";
```

With a real model, `refund-large` may now recover: the agent reads the refusal and escalates. In scripted mode the task still fails, because the script does not read tool results.

Keep `RefundLimitEvaluator`. It still shows how often the agent *tries*. Undo your change before module 06, so that you compare prompts and not tools.

</details>

**C. Share the shop.** What would go wrong if all trials used the same `Shop`?

<details markdown="block">
<summary>Solution</summary>

The second trial would find the refund from the first one, and `Outcome` would report two refunds. The result would depend on the order of the trials. An agent could even pass because an earlier trial did the work.

</details>

## Takeaways

- Repeat trials. Decide whether you need "any" or "all".
- Start every trial from a clean state.
- Grade the outcome. Use the path to explain failures.
- Rules that must never be broken belong in the tool as well.

[Next: 06 The release gate](06-release-gate.md){: .btn .btn-primary }
