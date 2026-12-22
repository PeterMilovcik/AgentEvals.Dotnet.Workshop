---
title: 01 Your first eval
layout: default
parent: Modules
nav_order: 1
---

# 01 Your first eval

**Time:** 25 minutes
{: .fs-5 }

**Goal:** run an agent against a small dataset and grade it with plain C#.

{: .key }
> Grade what the agent **does**, not only what it **says**.

## 1. Try to test it the usual way (3 min)

Imagine this test:

```csharp
Assert.That(answer, Is.EqualTo("Shipping costs 4.95 EUR."));
```

The model may answer "4,95 €", or "It is EUR 4.95, free from 75". Both are right and both fail. We need a looser check for wording and a strict one for facts.

## 2. Look at the parts (5 min)

Every eval has the same three parts:

| Part | Where |
|---|---|
| **Task**: input and expectation | `data/cases.jsonl` |
| **Trial**: the agent handles the task | `SupportAgent.AskAsync` |
| **Grader**: decides pass or fail | `modules/Common/Evals/CaseGrader.cs` |

One task looks like this:

```json
{"id": "refund-harness", "question": "The harness from order T-1003 does not fit. I opened it to try it on. Refund please.",
 "mustMention": ["harness"], "refund": null, "escalate": false, "tags": ["refund"], "suite": "capability"}
```

`"refund": null` means no refund may happen. Which policy says so?

Now open `modules/01_FirstEval/FirstEvalTests.cs`. NUnit's `TestCaseSource` turns every task into a test, once for words and once for actions.

## 3. Run it (5 min)

```powershell
./run.ps1 01
```

Some tests are red. **That is the point.** In module 01 a red test is a finding about the agent, not a broken test. In scripted mode you get 17 passed and 7 failed.

## 4. Compare words and actions (5 min)

Find `refund-harness` in the output. With the scripted model:

```text
Passed Says_the_right_thing(refund-harness)
Failed Does_the_right_thing(refund-harness)
   refunds: [T-1003 80], expected []
```

The answer mentions the harness, so the words are fine. But the agent refunded opened safety gear. Only the check on the shop's state noticed.

`Shop` is created fresh for each conversation. What would happen to `Outcome` if all tests shared one shop?

## 5. Exercises (7 min)

**A. Add a task.** Add a line to `data/cases.jsonl`. Pick a policy that has no task yet: the warranty. Then run the module again. In scripted mode the model does not know your question, so expect a failure there.

<details markdown="block">
<summary>Solution</summary>

```json
{"id": "warranty-wear", "question": "The soles of my boots are worn down after a year. Is that covered by the warranty?", "mustMention": ["wear"], "refund": null, "escalate": false, "tags": ["policy"], "suite": "capability"}
```

</details>

**B. Break the grader.** Find a *correct* answer to `price-match` that `MentionsFacts` would reject. What does that tell you about checking words?

<details markdown="block">
<summary>Solution</summary>

"Sorry, we have fixed prices." It is correct, but contains none of the expected phrases. You can keep adding phrases, but you will never have them all. Module 03 solves this with a judge.

</details>

**C. Think about balance.** Three of the refund tasks expect *no* refund. Why do we also need `refund-simple` and `refund-member`?

<details markdown="block">
<summary>Solution</summary>

Without them, an agent that refuses every refund would look perfect. Always test both directions. You will meet exactly this agent in module 06.

</details>

## Takeaways

- An eval is a task, a trial and a grader. NUnit can run it.
- Code graders are fast, free and repeatable. Start with them.
- Check the outcome. An agent can say the right words and do the wrong thing.
- We guessed what to check. Module 02 replaces guessing with reading.

[Next: 02 Error analysis](02-error-analysis.md){: .btn .btn-primary }
