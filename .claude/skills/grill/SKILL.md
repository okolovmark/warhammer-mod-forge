---
name: grill
description: "The interview before a mod is built: one question at a time with a recommended answer, facts looked up instead of asked, rules confirmed as tables with real units, a lore check with sources, a sweep over saves, AI, DLC, multiplayer, other mods and patches, and the case against building it. Ends in the Alignment Summary. Use for every new mod or feature, or when the user wants a plan tested."
argument-hint: "[idea]"
---

# Grill

Ask until you both mean the same mod. Then stop, and build only after the user's yes.

## Rules

- **One question at a time**, each with your recommended answer and why. The user can just say yes.
- **Look facts up.** What a unit costs, whether an effect exists, what the closest vanilla thing does: `find`, `card`, `rows`, `api`.
  Only decisions go to the user.
- **Order by damage.** First what a wrong answer would rebuild: what the player does, how they get it, what is new content and what is
  reused, who gets it. Names and pictures come last.
- **Play it through.** Tell one concrete turn: "Turn 12, you have 4,000 gold and one Workshop. You click..., you pay..., it stands where?"
  A vague answer to a concrete turn is the gap you look for.
- Three to seven questions are normal. What you can decide from habit and vanilla, decide, and list it as an assumption.

## Lore

When the user asks whether it fits, or it adds something the setting does not show, check before you answer:

1. The game itself: is there a unit, building, item or text that does it? (`./forge text vanilla`, `find`, `files`)
2. Sources outside: army books, White Dwarf, novels, wikis. Say which, and how good each is. A miniature without rules is weaker than
   an army book, and a fan wiki weaker than both.
3. Answer in three steps: **shown** (it exists), **fits** (nothing speaks against it, here is what it stands on), **breaks it** (here is
   what it breaks). The user decides. A name and a line of flavour text often carry a stretch.

## Rule tables

Every rule with cases ("only for", "until", "costs more when") becomes a table: one row per case, what the player gets, one real
example. The user confirms the rows. Each row becomes a case in `CASES.md`.

| Case | What happens | Example |
|---|---|---|
| Part not researched | can be tried on, cannot be built | Gromril Plate on turn 1 |
| Garage full | build is greyed, says why | 10 of 10 |

## Sweep

Go through it before the summary. Each hit is a question or an assumption, never silence.

- **Saves**: added to a running campaign? removed from one? What of it lives in the save?
- **Who**: which factions, which campaigns; the AI too?
- **DLC**: what belongs to one, and what does a player without it see?
- **Multiplayer**: tested, untested or shut off?
- **Balance**: against which vanilla unit, at which turn, at what price?
- **Size**: units, rows, megabytes, work per turn. What at ten times as many?
- **Other mods**: which vanilla rows, files and screens does it touch? What does the user have installed?
- **Patches**: what breaks when the game's tables change?
- **Languages**: English only, or Russian too?
- **Rights**: does it use another author's work? Is one building the same thing right now? Ask them, or make your own.

## The case against

Say the strongest reasons not to build it: a mod that does it, a vanilla way, cost against use. When there are none, say that you looked.

## Alignment Summary

    # <title>: the plan
    **What the player gets:** ...
    **How they get it:** <one concrete turn>
    **In:** ...
    **Out:** <the clear no-s>
    **Rules:** <the confirmed tables, or none>
    **Content:** <reused vanilla, made new, behind which DLC>
    **Lore:** <shown / fits / breaks, with sources, or not asked>
    **Saves, AI, multiplayer:** ...
    **Budget:** <units, rows, MB>
    **Assumptions:** <each with what is rebuilt if it is wrong>
    **Case against:** ...

Before the Start question attack it once: the twentieth turn, an old save, the richest and the poorest player, two clicks at once.
While a question is open there is no Start question.
