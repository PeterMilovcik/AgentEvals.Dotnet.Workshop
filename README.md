# Agent Evals in .NET

A 3-hour hands-on workshop: find out whether an AI agent works, and keep it working when you change it. Built with .NET 10, NUnit, [Microsoft.Extensions.AI.Evaluation](https://learn.microsoft.com/dotnet/ai/evaluation/libraries) and the Microsoft Copilot SDK.

**Follow the workshop here: <https://petermilovcik.github.io/AgentEvals.Dotnet.Workshop/>**

## Quick start

```bash
git clone https://github.com/PeterMilovcik/AgentEvals.Dotnet.Workshop
cd AgentEvals.Dotnet.Workshop
dotnet build AgentEvals.slnx
./run.sh 00          # Windows PowerShell: ./run.ps1 00
```

Without any settings this uses a **scripted model**: prepared answers, no account, no cost. For real results connect GitHub Copilot, Azure OpenAI or a local model. See the [setup](docs/setup.md).

## Modules

| # | Module | Learning objective |
|---|---|---|
| 00 | [Preflight](docs/modules/00-preflight.md) | Connect a model |
| 01 | [Your first eval](docs/modules/01-first-eval.md) | Task, trial, grader. Grade what the agent does |
| 02 | [Error analysis](docs/modules/02-error-analysis.md) | Read conversations, find failure modes, write an `IEvaluator` |
| 03 | [LLM as a judge](docs/modules/03-llm-judge.md) | Built-in and custom judges, response cache, HTML report |
| 04 | [Judge the judge](docs/modules/04-judge-the-judge.md) | Compare a judge with human labels |
| 05 | [Agent trials](docs/modules/05-agent-trials.md) | Repeated trials, tool calls, outcomes |
| 06 | [The release gate](docs/modules/06-release-gate.md) | Compare versions, block regressions in CI |

**Red tests are expected** in modules 01, 04 and 06. They are findings about the agent or the judge. So `dotnet test` on the whole solution is not green, on purpose. Run one module at a time.

## Repository

| Folder | Content |
|---|---|
| `src/Trailhead.Support` | The agent you evaluate: a support agent for a fictional outdoor shop |
| `modules` | One project per module. `Common` holds the evaluators and the model access |
| `data` | Tasks, recorded conversations, human labels, judge prompts. All fictional |
| `tools/Annotate` | A small console tool to label conversations |
| `docs` | The workshop site |

Running the workshop for others? See the [facilitator guide](docs/facilitator.md) and the [invitation template](materials/workshop-invitation.md).

## License

[CC BY-NC-ND 4.0](LICENSE)
