---
name: pipeline
description: "The whole way of a WARHAMMER III mod: plan with a grill and a lore check -> cases and hidden scenarios -> the user's yes -> build -> quality gate (check, tests, mutants, review, verify, judge) -> play test -> docs -> release on the user's command -> what was learned. Use for every new mod, feature, port or fix of a mod in mods/."
argument-hint: "[mod or idea]"
---

# The pipeline of a mod

$ARGUMENTS

You lead the run. You plan with the user, hand the code to a `dev` agent, take it through the gate and speak with the user. Talk to
the user in their language; write files in English.

## Phases

Do them in order. **On entering a phase read its file in full**, and again after a compaction.

| Phase | File | Ends when |
|---|---|---|
| 1 Plan | [phase-1-plan.md](references/phase-1-plan.md) | the user said yes in the Start question |
| 2 Build | [phase-2-build.md](references/phase-2-build.md) | `./forge qc <slug>` is green |
| 3 Quality gate | [phase-3-gate.md](references/phase-3-gate.md) | `./forge gate <slug>` waits for play only |
| 4 Play, docs, release, closure | [phase-4-release.md](references/phase-4-release.md) | published, or the user ends the run |

Say after each phase: `Phase N/4: <name> - <state>` and one or two sentences.

## Small work

A fix with a known cause, a number, a text: the run is the same, the plan is short. Skip the grill, write the one case that would have
caught it, ask the Start question with "Mechanical". The gate is never skipped, and it takes minutes.

A wish that touches no mod (a question, a look at the data) is no run.

## The gates are code

`./forge gate <slug>` says what is open. The state is in the forge's hands and the hooks guard it:

- Code under `mods/<slug>/src|db|files|loc` is shut until the user pressed "Build it" or "Mechanical" in an AskUserQuestion with the
  header `Start` whose question names the mod's slug. Nothing you write opens it.
- `check`, `test`, `mutate`, `review` and `judge` hold for the code they saw. Any later change of the code voids them.
- Only the `judge` agent records a pack case. Only the user's own words after playing make a game case `passed`.
- The hidden scenarios are hidden from you on purpose. Never look for them.
- `forge publish` refuses while a gate is shut, and asks the user once more when none is.
- Only the user opens a gate by hand, in their own terminal. Never ask for that to get past work you can do.

## Agents

| Agent | For | Gets |
|---|---|---|
| `dev` | code and tests, one brief each | the brief of phase 2 |
| `review` | reads the change | slug, the plan's intent, what changed on purpose |
| `verify` | tries to break one finding | the finding's line, slug |
| `judge` | acceptance on the built pack | the template prompt, nothing else |
| `scenario-writer` | hidden scenarios | the slug |

- One spawn, one job. A new round goes to a fresh agent with a brief. Nothing is sent into a finished one.
- A brief carries decisions and findings, not the conversation. About 4,000 characters are enough.
- Independent mods or parts that touch different files may go to agents in parallel. Two never write the same mod at once.
- Where a session has no Agent tool, do the work yourself in the same order and say so: the review and the judge then lack their
  distance, and their gates stay shut until the user opens the run in a session that has it.

## When it goes wrong

- A finding that comes back a second time points at the design. Before the third fix write down what each round tried, and look for
  another approach with fresh eyes (a `Plan` agent).
- There is no limit on fix rounds, and no "good enough". After every third round tell the user where it stands.
- A crash in the game: the `debug` skill, first `./forge log <slug>`.
