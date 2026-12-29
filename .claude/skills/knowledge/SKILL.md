---
name: knowledge
description: "Write down what was learned about the game or decided about the forge: facts in knowledge/, decisions in docs/adr/, words in CONTEXT.md. Use when a fact cost work to find, a decision locks, or a word turns out to mean two things."
---

# Writing things down

## Facts: `knowledge/<topic>.md`

A fact goes in when the game surprised you and the data alone does not say it. Not what a table says at a glance, not general Lua.

- One file per topic, its first line `# <what it is about>` so that a list of first lines is an index. Look for the topic's file first.
- One fact is one bullet: what is true, in the present tense; then in brackets how it is known and when: `(seen in game, 2026-10)`,
  `(vanilla data, 9.0.4)`, `(mod X does it, not tested)`. A guess is marked as a guess.
- A fact that turned out wrong is corrected in place.
- What the forge can check becomes a rule in `engine/Checks.cs` as well. A rule beats a note.

## Decisions: `docs/adr/NNNN-title.md`

Only when all three hold: hard to turn back, surprising without its reason, a real choice between ways. One or two paragraphs: the
situation, the decision, why, and which way lost and why. A later record supersedes an earlier one; both say so.

## Words: `CONTEXT.md`

One word per thing, one or two sentences, `_Avoid_` for the word that misleads.
