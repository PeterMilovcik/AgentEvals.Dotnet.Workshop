---
title: Next steps
layout: default
nav_order: 5
---

# Next steps

## Start on Monday

1. Collect 20 to 50 real conversations of your own agent. Read them and take notes.
2. Pick the most frequent failure. Write one evaluator for it.
3. Put 10 tasks that already work into a regression suite and run it on every pull request.

Do these three before you add any tool or dashboard.

## Ideas to continue with

- **Compare models.** Change `EVALS_MODEL` and run module 06 with the same prompt. Is the cheaper model good enough?
- **Use a cheaper judge.** Set `EVALS_JUDGE_MODEL` and repeat module 04. How much accuracy do you lose?
- **Evaluate Agent Framework agents.** `agent.EvaluateAsync(...)` accepts the same `IEvaluator` classes you wrote here. See the [documentation](https://learn.microsoft.com/agent-framework/agents/evaluation).
- **Watch production.** Run your evaluators on a sample of real conversations, and turn new failures into tasks.
- **Multi-turn conversations.** Everything here is one question and one answer. Real customers ask follow-up questions.

## When files are no longer enough

This workshop keeps results in files, which works well for one person and one repository. A team eventually wants to share traces, review them together and follow results over months. Platforms such as [MLflow](https://mlflow.org/docs/latest/genai/) are made for that. A follow-up workshop on MLflow is planned.
