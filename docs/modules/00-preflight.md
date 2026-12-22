---
title: 00 Preflight
layout: default
parent: Modules
nav_order: 0
---

# 00 Preflight

**Time:** 10 minutes, before the workshop
{: .fs-5 }

**Goal:** your model answers, and it can call tools.

## Run it

Finish the [setup](../setup.md) first, then:

```powershell
./run.ps1 00
```

You should see something like this:

```text
Agent model: azure/my-deployment
Judge model: azure/my-deployment

[ok] The judge model answers: pong
[ok] The agent called: lookup_order
[ok] The agent answers: Your camping stove (order T-1006) is in transit ...

You are ready for module 01.
```

Check the first line. If it says `scripted` and you wanted a real model, your variables are not set in this terminal.

## Meet the agent

Open `src/Trailhead.Support`. This is the product you will evaluate:

| File | What it is |
|---|---|
| `policies.md` | The shop's rules. The source of truth for every eval |
| `Shop.cs` | Orders, and the four tools: look up an order, search the policies, refund, escalate |
| `SupportAgent.cs` | The agent: a prompt, a model and the tools |
| `prompts/v1.md` | The prompt that is live today |

Read `policies.md` now. It is short, and you will need it in every module.

## Something fails?

See [troubleshooting](../setup.md#troubleshooting). If it cannot be solved in time, use [scripted mode](../setup.md#scripted-mode). You can still follow every module.

[Next: 01 Your first eval](01-first-eval.md){: .btn .btn-primary }
