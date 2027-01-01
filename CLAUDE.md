# warhammer-mod-forge

Makes, checks and publishes Total War: WARHAMMER III mods. The engine (`engine/`, C#) reads the game's own files. No RPFM, no
Assembly Kit, no Python. The user talks Russian: answer in Russian. Everything in the repository is written in English.

## Before any work on a mod

Load the `pipeline` skill. A mod changes only through a run: plan, the user's yes, build, quality gate, play test, release.
A question about the game, a look at a table or a picture of a model needs no run.

## Commands

From Git Bash `./forge <command>`, from PowerShell `.\forge.cmd <command>`; alone it lists them all.

| Need | Command |
|---|---|
| Where is this key used? | `./forge find <key>` |
| Rows of a table, with a mod on top | `./forge rows <slug\|vanilla> <table> <regex> [--cols a,b]` |
| One unit: stats, weapons, abilities, texts | `./forge card <slug\|vanilla> <unit>` |
| Two units over every table | `./forge diff <slug\|vanilla> <unit> <unit>` |
| A script function or event | `./forge api <regex>` |
| The game's own files | `./forge files <regex>`, `cat <file>`, `grep <text> <files regex>` |
| A picture of a model, or of `.png` files laid one over the other | `./forge shot <slug\|vanilla> <unit\|files> <out.png>` |
| Quality in one go | `./forge qc <slug>` (build, check, test, mutate) |
| What is still missing | `./forge gate <slug>` |
| The engine's own tests | `./forge selftest` |

Look it up, never guess: a table column, a key, an API function and its arguments are one command away.

## Where things are

```
engine/      the forge itself; engine/schema/schema.txt holds the table layouts; engine/lua/sim.lua is the simulated campaign
template/    what `forge new` copies
mods/<slug>/ one mod, a git repository of its own, ignored here
knowledge/   facts about the game that cost work to find: read the ones your task touches
docs/adr/    decisions about the forge, with their reasons
CONTEXT.md   the words used here
```

## Rules

- **Clone, never invent.** A new row starts as a copy of a vanilla row that works. Change only the columns you understand.
- **Prefix.** Every new key, file, global and saved value starts with the mod's prefix.
- **A vanilla row, file or text is replaced only when `mod.json` says so**, with the reason.
- **The check is right until proven wrong.** Fix the mod. Where a finding is meant, accept it in `mod.json` with its reason.
  Where the rule itself is wrong, fix the rule in `engine/Checks.cs` and its test in `engine/SelfTest.cs`.
- **An engine change ends with `./forge selftest` green.** A new rule comes with a mod in the self test that breaks it.
- **Other people's mods are read, never copied.** Their packs may be studied and checked. No file, script or picture of theirs
  goes into a mod of the user's without the author's permission.
- **DLC content stays behind its DLC.** A unit or part that belongs to a DLC asks `cm:is_dlc_flag_enabled` or is not offered.
- **Commit, push and publish only on the user's word.** "Деплой" means: commit to master, push, then `forge publish`.
- `.forge/` holds runs, verdicts and hidden scenarios. The hooks refuse every other way to it; never look for a way around.
