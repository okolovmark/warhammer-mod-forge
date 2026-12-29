# Phase 2: Build

A bug starts with a run that shows it: a test in the simulator, a row, a picture. What you cannot show, you do not know yet.

Spawn `dev` with this brief:

> Mod: `<slug>` in `mods/<slug>/`. Read its BRIEF.md and CASES.md.
> Task: <what to build now, in a few sentences>.
> Start from: <the vanilla rows, scripts and models you found in phase 1>.
> Facts that bear on it: <knowledge/ files by name, and what they mean here>.
> Not: <what the plan rules out>.
> Done when: `./forge qc <slug>` is green, every pack case has a test that names it, and every surviving mutant is answered.

A big mod is built in slices, each a spawn of its own and each green: data first, then the script, then the screen, then pictures.

Then look yourself: `./forge qc <slug>`, one card of each new kind of unit, one picture. Write what the closing block says under
LEARNED into `knowledge/` (the `knowledge` skill).
