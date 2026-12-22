---
title: Concepts
layout: default
nav_order: 3
---

# Concepts on one page
{: .no_toc }

A reference for during and after the workshop. You do not have to read it first.

1. TOC
{:toc}

## Words

| Word | Meaning | In this workshop |
|---|---|---|
| **Task** | One input plus what success looks like | `EvalCase`, a line in `data/cases.jsonl` |
| **Trial** | One attempt at a task. Repeat it, because results vary | `agent.AskAsync(...)` |
| **Trace** | Everything that happened in a trial: messages, tool calls, results | `AgentRun.Response` |
| **Outcome** | The state of the world afterwards | `AgentRun.Shop` |
| **Grader** | Logic that scores one aspect of a trial | `CaseGrader`, any `IEvaluator` |
| **Suite** | Tasks that belong together | the `suite` field: capability or regression |

## Three kinds of graders

| Grader | Strong at | Weak at |
|---|---|---|
| **Code** | Facts, numbers, tool calls, state. Fast, free, repeatable | Rejects correct answers that are worded unexpectedly |
| **LLM judge** | Meaning, tone, agreement with a document | Costs money, varies, has to be validated |
| **Human** | Defining what "good" is | Slow and expensive |

Use code where you can, a judge where you must, and humans to check the judge.

## Principles

1. **Read the outputs first.** Error analysis tells you what to measure. Metrics chosen in advance usually measure the wrong thing.
2. **Start small.** 20 to 50 tasks taken from real failures are a good start.
3. **One grader per failure mode.** "Quality: 3.7" gives you nothing to fix. "Refunds above the limit: 3 of 16" does.
4. **Pass or fail, not 1 to 5.** Two people rarely agree on what separates a 3 from a 4. Add a written critique for the nuance.
5. **Grade the outcome, not the path.** Agents find valid routes you did not think of. Check exact steps only when the step itself matters.
6. **Test both directions.** If you only test that the agent refuses bad refunds, an agent that refuses everything gets full marks.
7. **Isolate trials.** Shared state lets one trial influence the next.
8. **A missing verdict is not a failure.** Timeouts and invalid judge output are infrastructure problems. Count them separately.
9. **Report uncertainty.** 10 of 12 can be luck. Say how sure you are.
10. **100% means the suite is too easy,** or that it has become a regression suite.

## Capability and regression

| | Capability suite | Regression suite |
|---|---|---|
| Question | What can it do? | Does it still do what it did? |
| Expected pass rate | Low at first | Close to 100% |
| A red test means | Room to improve | Do not ship |
| Runs | While you develop | On every change |

A capability task that passes reliably moves to the regression suite.

## When the agent is not consistent

- **pass@k**: at least one of *k* trials succeeds. Useful if a person picks the best result.
- **pass^k**: all *k* trials succeed. Useful if every customer counts.

If one trial succeeds 75% of the time, three in a row succeed only 0.75³ ≈ 42% of the time.

## Evals and guardrails

An eval **measures** behaviour, usually offline, and can be slow. A guardrail **prevents** something while a request is running, so it has to be fast and predictable. If a rule must never be broken, such as a refund limit, enforce it in the tool as well. Then use evals to see how often the agent tries.

## Microsoft.Extensions.AI.Evaluation

| Package | Contains |
|---|---|
| `...Evaluation` | `IEvaluator`, `BooleanMetric`, `NumericMetric`, `EvaluationResult` |
| `...Evaluation.Quality` | LLM judges: relevance, coherence, groundedness, completeness, tool call accuracy and more |
| `...Evaluation.NLP` | Text similarity without a model: BLEU, GLEU, F1 |
| `...Evaluation.Safety` | Harmful content, protected material and more. Needs Microsoft Foundry |
| `...Evaluation.Reporting` | `ScenarioRun`, stored results, response cache |
| `...Evaluation.Console` | The `dotnet aieval` report tool |

The agent-focused evaluators, for example `ToolCallAccuracyEvaluator`, are marked experimental (`AIEVAL001`).

## Sources

- Anthropic: [Demystifying evals for AI agents](https://www.anthropic.com/engineering/demystifying-evals-for-ai-agents)
- Hamel Husain and Shreya Shankar: [AI Evals: Everything You Need to Know](https://hamel.dev/blog/posts/evals-faq/)
- Hamel Husain: [Using LLM-as-a-Judge for evaluation](https://hamel.dev/blog/posts/llm-judge/)
- Anthropic: [A statistical approach to model evaluations](https://www.anthropic.com/research/statistical-approach-to-model-evals)
- Microsoft: [The Microsoft.Extensions.AI.Evaluation libraries](https://learn.microsoft.com/dotnet/ai/evaluation/libraries)
- Microsoft: [Evaluation in Agent Framework](https://learn.microsoft.com/agent-framework/agents/evaluation)
