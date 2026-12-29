# Phase 1: Plan

1. **The mod.** `./forge new <slug> <prefix_> "<title>"`, or clone an existing one into `mods/<slug>`. Then
   `./forge run <slug> start "<the goal in a line>"`.
2. **What is known.** Read the files of `knowledge/` that bear on it (`ls knowledge`, the first line of each says what it is about).
   Look at the closest vanilla thing: `find`, `card`, `rows`, `shot`. When the wish names somebody's mod, study its pack:
   `./forge check <file.pack>`, `rows <file.pack> ...`, `text`. Read its Workshop page for what players ask for.
   Learn how it works; take nothing from it but ideas.
3. **The grill** (the `grill` skill) for anything with a design: a new mod, feature, unit line or screen. One question at a time.
   Small work skips it.
4. **`BRIEF.md`** gets the Alignment Summary in the form the grill skill gives. It is the top of the judge's precedence.
5. **`CASES.md`**: one case for every row of a rule table, every promise of the description and every way it can go wrong that the
   grill found. `kind: pack` wherever the pack, the simulator or a picture can show it. `kind: game` only for what needs eyes in the
   game: movement, effects, sound, how a battle feels. Few and exact: a person has to play each.
6. **The Start question.** Show the summary in the chat, in the user's language. Then AskUserQuestion with the header `Start`, the
   slug in the question, and the answers `Build it (Recommended)`, `Mechanical` (small work) and `Not yet`. Wait.
7. **Hidden scenarios.** After the yes, and before any code, spawn `scenario-writer`: "Write the hidden scenarios of the mod run:
   <slug>". It answers with a number. Small work skips this too.
