---
title: 06 The release gate
layout: default
parent: Modules
nav_order: 6
---

# 06 The release gate

**Time:** 25 minutes
{: .fs-5 }

**Goal:** decide whether a new version is better, and make sure that a worse one cannot be released.

{: .key }
> "Is it better on average?" and "Did we break something?" are two questions. Ask both.

A colleague rewrote the prompt to stop the wrong refunds. It is in `prompts/v2.md`. Can we ship it?

## 1. Predict (3 min)

Read `prompts/v2.md` in `src/Trailhead.Support`. Which tasks will it fix? Which could it break? Write down your guess.

## 2. Compare (7 min)

```powershell
./run.ps1 06
```

`Compare_candidate_with_baseline` runs both versions on the same tasks and shows what changed. In scripted mode:

```text
case            v1     v2
refund-simple   pass   FAIL   BROKEN
refund-late     FAIL   pass   fixed
refund-member   pass   FAIL   BROKEN
...
v1: 6/12 = 50% (95% interval 25-75%)
v2: 10/12 = 83% (95% interval 55-95%)
Fixed 6, broken 2. If both were equally good, a split this uneven would happen in 29% of comparisons.
```

Above the totals, the output also lists why each remaining task fails, with the agent's answer. Read those before you trust the numbers.

From 50% to 83%, that looks like a clear win. Two details say otherwise:

- **It broke two things that worked.** The average hides that.
- **It could still be luck.** 29% is far too high to rule out chance. With 12 tasks you can only prove big differences.

{: .note }
> With `gpt-4o-mini`, v1 and v2 both passed about two thirds of 60 trials. The average did not move, although v2 fixed the large refund and broke the simple one.

Comparing task by task is stronger than comparing two averages, because both versions face the same difficulty.

## 3. The gate (5 min)

`Still_works` runs only tasks with `"suite": "regression"`. These already worked, so all of them must pass:

```text
Failed Still_works(refund-simple)
   outcome: refunds: [], expected [T-1001 45]; escalated: True, expected False
```

The gate is red, so v2 is not released. To run only the gate:

```powershell
./run.ps1 06 --filter "Category=Regression"
```

Now open `.github/workflows/evals.yml`. It runs this same command for every pull request. If it fails, the pull request is marked red.

{: .note }
> The workflow uses the scripted model by default, so it needs no key. That proves the pipeline works, not that the agent is good. The manual run with `live` enabled uses a real model and needs repository secrets.

## 4. Exercise: ship it (8 min)

**A. Fix the prompt.** Write a better version as `prompts/v4.md`, starting with the line `Prompt version: v4`. Keep the fixes from v2 without the two regressions. Then test it:

```powershell
$env:CANDIDATE = "v4"
./run.ps1 06
```

In scripted mode, use the prepared solution instead: `$env:CANDIDATE = "v3"`. On Linux or macOS: `CANDIDATE=v3 ./run.sh 06`.

<details markdown="block">
<summary>Solution</summary>

See `prompts/v3.md`. v2 told the agent to escalate when in doubt, and it was always in doubt. v3 replaces that with three clear cases: refund, escalate or decline.

```text
v3: 12/12 = 100% (95% interval 76-100%)
Fixed 6, broken 0. If both were equally good, a split this uneven would happen in 3% of comparisons.
```

</details>

**B. Promote a task.** `refund-late` works now. Change its `suite` to `regression` in `data/cases.jsonl`. From now on nobody can break it unnoticed.

**C. Discuss.** The regression suite passes in 4 of 5 runs without any change. What do you do?

<details markdown="block">
<summary>Ideas</summary>

- Read the failed run first. Is the agent wrong, or is the grader too strict?
- If the task is not reliable yet, it belongs in the capability suite.
- Run it several times and require, for example, 9 of 10. Decide that before you see the result.
- Do not simply repeat it until it is green. That turns "all" into "any".

</details>

## 5. Look back (2 min)

You now have the whole loop:

1. **Read** conversations and find failure modes (02)
2. **Build** a grader for each: code first, then a judge (01, 03)
3. **Check** the judge against human labels (04)
4. **Repeat** trials to see how reliable the agent is (05)
5. **Compare and gate** every change (06)
6. Collect new failures from real use, and start again at 1

## Takeaways

- Compare versions on the same tasks, and look at what broke.
- Capability suites measure progress. Regression suites block releases.
- Say how certain a result is, especially with few tasks.
- A suite at 100% no longer shows you improvements. Add harder tasks.

[What comes next](../next-steps.md){: .btn .btn-primary }
