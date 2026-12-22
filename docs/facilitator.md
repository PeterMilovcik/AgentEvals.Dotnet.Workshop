---
title: Facilitator guide
layout: default
nav_order: 6
---

# Facilitator guide

## Before the day

- Send participants the [setup page](setup.md) a week ahead. Everybody runs module 00 at home.
- Run all modules once with the model the group will use, and note the numbers. The outputs shown in the module pages come from scripted mode. A real model will differ.
- Shared Azure deployment? Check its rate limit. Module 05 sends the most requests: 30 agent questions per person, each with 2 to 4 requests.
- Copilot: ask the organization's admin which models are enabled. Prompts count towards each participant's allowance.

## Schedule

| Time | |
|---|---|
| 0:00 | Module 01 (including a 3-minute welcome) |
| 0:30 | Module 02 |
| 1:00 | Module 03 |
| 1:30 | Module 04 |
| 2:00 | Module 05 |
| 2:30 | Module 06 and closing |

Each block is 25 minutes plus a 5-minute break. Running late? Skip the exercises marked C. Do not shorten the reading in module 02.

## The question behind each module

| Module | Ask at the start | Listen for at the end |
|---|---|---|
| 01 | How would you test this today? | "It said the right thing and did the wrong thing." |
| 02 | What will go wrong most often? | "I would not have guessed that one." |
| 03 | Can code check a promise? | "All fives, and still broken." |
| 04 | Would you block a release because of this judge? | "Caught and accepted are different numbers." |
| 05 | It passed. Are we done? | "It depends on whether we need any or all." |
| 06 | 83% instead of 50%. Ship it? | "Not if it breaks what worked." |

## If something goes wrong

- **The real model makes no mistakes with v1.** Good models may handle many tasks correctly. Use a smaller model for the agent, or switch to scripted mode for modules 05 and 06. Modules 02 and 04 use recorded data and always have something to find.
- **Rate limits or no network.** Set `EVALS_PROVIDER=scripted` and continue. The output then matches the module pages.
- **Somebody falls behind.** Every module runs on its own. They can join at the next one.

## Scripted mode

`data/scripted/answers.json` holds the prepared answers. The differences between v1, v2 and v3 are written into that file on purpose. Say this openly when you use it.
