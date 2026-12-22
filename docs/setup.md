---
title: Setup
layout: default
nav_order: 2
---

# Setup
{: .no_toc }

Do this before the workshop. It takes about 10 minutes.

1. TOC
{:toc}

## Get the code

```bash
git clone https://github.com/PeterMilovcik/AgentEvals.Dotnet.Workshop
cd AgentEvals.Dotnet.Workshop
dotnet --version        # 10.0.100 or later
dotnet build AgentEvals.slnx
```

The first build downloads the Copilot runtime from GitHub, so it needs access to nuget.org and github.com.

## Choose a model

Settings come from environment variables. Set them in the terminal you will use, and start your editor from that terminal if you want to run tests there.

{: .warning }
> Use only the fictional workshop data. Never put a key into a file in this repository.

### GitHub Copilot

You need a Copilot licence and a Copilot sign-in on your machine. If your licence comes from your organization, its policies decide which models you may use, so check this before the workshop day.

```powershell
$env:EVALS_PROVIDER = "copilot"
dotnet run --project modules/00_Preflight -- models    # lists the model IDs you may use
$env:EVALS_MODEL = "MODEL-ID"
```

Every prompt counts towards your Copilot allowance. See [how many model calls](#how-many-model-calls) the workshop makes.

### Azure OpenAI

These are the same variables as in the [Agent Framework workshop](https://github.com/PeterMilovcik/MicrosoftAgentFramework.Dotnet.Workshop). If they are set, there is nothing else to do.

```powershell
$env:AZURE_OPENAI_ENDPOINT = "https://RESOURCE.openai.azure.com"
$env:AZURE_OPENAI_API_KEY = "..."
$env:AZURE_OPENAI_DEPLOYMENT = "DEPLOYMENT-NAME"
```

### A local model

```powershell
$env:EVALS_PROVIDER = "ollama"       # or lmstudio
$env:EVALS_MODEL = "MODEL-ID"        # must support tool calls
```

The server must already be running with the model downloaded. Small local models often skip tool calls or return invalid JSON. That is a valid finding, but it makes the modules harder to follow.

### Scripted mode

If no provider is set, the workshop uses a scripted model. It returns prepared answers, costs nothing and needs no account. The agent, the tools, the tests and the evaluators are all real. Only the model is not.

{: .note }
> Use scripted mode to learn the mechanics or as a backup during the workshop. Its scores say nothing about any real model, and changing a prompt does not change its answers.

To force it: `$env:EVALS_PROVIDER = "scripted"`.

### All settings

| Variable | Meaning |
|---|---|
| `EVALS_PROVIDER` | `scripted`, `copilot`, `azure`, `openai`, `anthropic`, `ollama`, `lmstudio` or `gateway`. If not set: `azure` when `AZURE_OPENAI_ENDPOINT` exists, otherwise `scripted`. |
| `EVALS_MODEL` | Model ID or Azure deployment. Always explicit: a score only means something if you know the model. |
| `EVALS_JUDGE_MODEL` | A different model for the judge. Same provider. Optional. |
| `EVALS_ENDPOINT` | Base URL. Needed for `gateway`, optional for others. |
| `EVALS_API_KEY` | Key for `openai`, `anthropic` or `gateway`. Overrides the Azure key. |
| `EVALS_WIRE_API` | `completions` (default) or `responses`, for models that need the Responses API. |

On Linux or macOS use `export NAME=value`.

## Run a module

```powershell
./run.ps1 01        # Windows
```

```bash
./run.sh 01         # Linux, macOS, Git Bash
```

Both call `dotnet test` with detailed output. If PowerShell blocks the script, use `powershell -ExecutionPolicy Bypass -File run.ps1 01`.

## How many model calls

One agent question needs roughly 2 to 4 requests, because each tool call is another round trip.

| Module | Agent questions | Judge requests |
|---|---|---|
| 01 | 12 | 0 |
| 02 | 0 | 0 |
| 03 | 12 | 36 |
| 04 | 0 | 60, plus 30 for the final check |
| 05 | 30 | up to 5 |
| 06 | 29 | 0 |

That is one run of each module. Exercises repeat some of them, so plan for two or three times as much.

## Troubleshooting

| Problem | Try |
|---|---|
| `Environment variable ... is not set` | Set it in the same terminal that runs the tests. |
| `HTTP 401` or `403` | Wrong key, wrong resource, or the model is not enabled for you. |
| `HTTP 404` on Azure | `AZURE_OPENAI_DEPLOYMENT` must be the name of your deployment, not of the model. |
| `HTTP 429` | Rate limit. Wait a minute, or lower `Parallel` in `modules/Common/Evals/Runner.cs`. Everybody who uses the same deployment shares its limit. |
| `HTTP 400` about the API or an unsupported parameter | Set `EVALS_WIRE_API=responses`. |
| Preflight: the agent called no tools | Use a model that supports tool calls. |
| Tests in the editor use scripted mode | Start the editor from the terminal where you set the variables. |
