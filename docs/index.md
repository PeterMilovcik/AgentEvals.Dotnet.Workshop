---
title: Overview
layout: home
nav_order: 1
---

# Agent Evals in .NET

A 3-hour hands-on workshop for .NET developers. You will learn how to find out whether an AI agent works, and how to keep it working when you change it.

You know how to test code: same input, same output, `Assert`. An AI agent breaks that. It words every answer differently, it sometimes takes a different path, and "correct" is often a matter of judgment. **Evals** are tests for that kind of software.

## What you will do

You get a support agent for *Trailhead*, a fictional outdoor shop. It answers questions, looks up orders and issues refunds. It is friendly, and it is not always right. How often depends on the model you connect. Over six modules you find out where it fails, build graders that catch those failures, check that the graders can be trusted, and stop a bad release.

| Time | Module | You learn to |
|---|---|---|
| before | [00 Preflight](modules/00-preflight.md) | connect a model |
| 0:00 | [01 Your first eval](modules/01-first-eval.md) | turn questions into NUnit tests, and grade what the agent *does* |
| 0:30 | [02 Error analysis](modules/02-error-analysis.md) | read conversations and find out what to measure |
| 1:00 | [03 LLM as a judge](modules/03-llm-judge.md) | grade what code cannot check |
| 1:30 | [04 Judge the judge](modules/04-judge-the-judge.md) | measure whether a judge deserves your trust |
| 2:00 | [05 Agent trials](modules/05-agent-trials.md) | deal with an agent that behaves differently each time |
| 2:30 | [06 The release gate](modules/06-release-gate.md) | compare two versions and block regressions in CI |

Each module takes about 25 minutes, followed by a 5-minute break. Each one builds on what the previous one found.

## What you need

- .NET 10 SDK, an editor and Git
- Basic C# and some NUnit. No AI background needed.
- Access to a model: GitHub Copilot, Azure OpenAI, or a local model. Without any, the workshop runs in [scripted mode](setup.md#scripted-mode).

Start with the [setup](setup.md), then run [module 00](modules/00-preflight.md) **before** the workshop day.

## What it is built with

| Part | Used for |
|---|---|
| NUnit | running evals like any other test |
| Microsoft.Extensions.AI.Evaluation | evaluators, response cache, HTML report |
| Microsoft Copilot SDK | access to cloud and local models |
