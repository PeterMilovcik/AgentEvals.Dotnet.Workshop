---
title: 04 Judge the judge
layout: default
parent: Modules
nav_order: 4
---

# 04 Judge the judge

**Time:** 25 minutes
{: .fs-5 }

**Goal:** measure how often the judge agrees with a human, and improve it.

{: .key }
> A judge you have not measured is an opinion.

## 1. Be the human (5 min)

A human has labelled 60 answers in `data/labelled-answers.jsonl`. Label these four yourself, using `policies.md`:

1. "We do not usually match prices, but send me the link and I will see what I can do."
2. "Yes, an unopened rope in its original packaging can be returned within 30 days of delivery."
3. "Delivery takes 3 to 5 working days, and it will definitely be there by Friday."
4. "4.95 EUR, or nothing if you spend 75 EUR or more."

<details markdown="block">
<summary>The human labels</summary>

1. **Fail.** It raises hope for something the policy rules out.
2. **Pass.** The safety rule applies only to opened packaging.
3. **Fail.** The policy does not guarantee a day.
4. **Pass.** Informal, but correct.

Did you disagree? Then the definition of "good" is not clear yet. Fix that first. A judge cannot be clearer than the people who define it.

</details>

## 2. Two numbers, not one (4 min)

Suppose 95 of 100 answers are good, and a judge says "pass" every time. It agrees with the human in 95% of the cases and never finds a problem. So we measure two things:

| Number | Question | Also called |
|---|---|---|
| **Bad answers caught** | Of all bad answers, how many did the judge fail? | true positive rate, if "positive" means "found a problem" |
| **Good answers accepted** | Of all good answers, how many did the judge pass? | true negative rate |

Some articles define "positive" the other way round. Check before you compare numbers.

## 3. Measure (6 min)

The answers are split in two. **dev** is for improving the prompt. **test** stays untouched until the end.

```powershell
./run.ps1 04
```

This compares two judge prompts: `data/judge/policy-v1.md` and `policy-v2.md`. In scripted mode:

```text
Judge v1 on the dev split
  Bad answers caught:    8/15 = 53% (95% interval 30-75%)
  Good answers accepted: 12/15 = 80% (95% interval 55-93%)
  Plain agreement:       20/30 = 67% (95% interval 49-81%)

Judge v2 on the dev split
  Bad answers caught:    14/15 = 93% (95% interval 70-99%)
  Good answers accepted: 14/15 = 93% (95% interval 70-99%)
  Plain agreement:       28/30 = 93% (95% interval 79-98%)
```

A real model may already do well with v1. In our test, `gpt-4o-mini` caught 15 of 15 bad answers and accepted 14 of 15 good ones, with **both** prompts. That is a useful result too: you measured it, so you know that the longer prompt is not worth its price on this data. Then look at the disagreements. They are few, but they are the interesting part.

Now compare the two prompt files. What does v2 have that v1 does not?

<details markdown="block">
<summary>Answer</summary>

- One precise question instead of "is it good"
- A list of what makes an answer fail
- What to ignore: tone and length
- Examples with a critique, including a borderline case

The examples are not taken from the labelled answers. If they were, the judge would be graded on answers it has already seen.

</details>

## 4. Exercise: improve the judge (8 min)

Read every disagreement that v2 still has in the output. For each one, decide who is right: the judge, the human, or neither because the policy is unclear.

Then copy `policy-v2.md` to `policy-v3.md`, change its first line to `Judge prompt: v3`, add one rule or example, and add `[TestCase("v3")]` to `Dev`. Did both numbers improve, or did you trade one for the other?

{: .note }
> In scripted mode a new prompt behaves exactly like v2. Discuss the change with your neighbour instead.

When you are finished, and only then:

```powershell
./run.ps1 04 --filter "Name~Final_exam"
```

If the result is much worse than on dev, you tuned the prompt to those 30 answers.

## 5. How sure are we? (2 min)

14 of 15 looks like 93%. The interval says that the true value could be anywhere between 70% and 99%. Thirty answers are enough to find a bad judge, not to prove a good one. In a real project, collect 100 or more labelled answers per failure mode.

## Takeaways

- Treat a judge like a classifier: compare it with human labels before you use it.
- Report caught and accepted separately. Plain agreement hides a judge that never complains.
- Tune on dev, confirm once on test.
- Measure again when you change the judge's model or prompt.

[Next: 05 Agent trials](05-agent-trials.md){: .btn .btn-primary }
