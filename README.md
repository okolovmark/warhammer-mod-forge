# warhammer-mod-forge

A workshop for Total War: WARHAMMER III mods, made to be driven by Claude Code: it builds a mod from rows, C# and Lua, checks the built
pack against the game's own data, plays its scripts in a simulated campaign, and lets nothing reach the Steam Workshop that has not been
through the gate.

No RPFM, no Assembly Kit, no Python. The game must be installed; everything about it is read from its own files.

## Start

Needs Windows, the .NET 10 SDK, Git for Windows (its `libzstd.dll` unpacks the game's files) and the game.

```powershell
.\forge.cmd selftest                                   # builds the engine on first use and runs its own tests
.\forge.cmd new my-mod mymo_ "My Mod"                  # a new mod in mods\my-mod, green from the start
.\forge.cmd qc my-mod                                  # build, check, test, mutate
```

With Claude Code: open a session **in this folder** and say what you want. The `pipeline` skill leads from the idea to the release.

## The way of a mod

1. **Plan.** An interview, one question at a time, with a lore check, rule tables and the case against. It ends in `BRIEF.md` and
   `CASES.md`. Code is shut until you say yes.
2. **Build.** A `dev` agent works from a brief. `forge qc` is its measure.
3. **Quality gate.** Check, tests, mutants, a review whose findings are verified one by one, and last a judge that never saw the code and
   runs every case, some of them hidden from the developer.
4. **Play and release.** You play what only eyes can judge. Then, on your word, commit, push, Workshop.

`forge gate <mod>` says at any time what is still shut and why.

## What the check knows

`pack` `overwrite` `dup-key` `prefix` `ref` `file-ref` `empty` `value` `range` `id` `text` `unit` `link` `model` `image` `layout` `lua`
`saves` `budget`. It works on any pack: `forge check some-mod.pack`.

Table layouts come from [RPFM's schema](https://github.com/Frodo45127/rpfm-schemas), 2,300 of them with their references. The function
signatures come from the documentation in the game's own `data.pack`.

After a patch: `forge selftest` says which tables changed. Fetch the new `schema_wh3.ron`, `forge schema <file>`, build again.

## Folders

| | |
|---|---|
| `engine/` | the program: packs, tables, models, checks, simulator, gate, hooks, Steam |
| `template/` | what a new mod starts from |
| `mods/` | your mods, each a git repository of its own |
| `knowledge/` | facts about the game that cost work to find |
| `docs/adr/` | why the forge is the way it is |
| `.claude/` | skills, agents and the hooks that keep the gates |

## Thanks

[RPFM](https://github.com/Frodo45127/rpfm) and its schema by Ismael Gutiérrez González (MIT).
[MoonSharp](https://www.moonsharp.org/) by Marco Mastropaolo.

## License

MIT, see [LICENSE](LICENSE). The table layouts in `engine/schema/schema.txt` come from RPFM's schema under its own MIT notice, which
lies beside them. The game's files are not part of this repository.

Not affiliated with Creative Assembly or Games Workshop.
