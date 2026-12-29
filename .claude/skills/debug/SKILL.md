---
name: debug
description: "Find out why a WARHAMMER III mod crashes, does nothing or shows the wrong thing: the game's logs, crash dumps, the database check, bisecting a pack. Use for every bug report and every crash."
---

# Debugging a mod

Never patch on a guess. Find the state that shows the fault, make it a test or a case, then fix it.

1. **`./forge log <slug>`**: did the scripts load, what did the game's table check say, did it crash and where. The same offset in two
   crashes is the same crash.
2. **`./forge check <slug>`** on the pack the player has, not on newer code. A bug report names a mod list: `./forge conflicts <slug>`.
3. By what is seen:

| Seen | Look at |
|---|---|
| Crash before the main menu | a table: wrong version, an empty column that must not be, a broken reference. `check` finds most |
| Crash when a campaign loads | the start of the script, a unit in a save that is gone (`released.txt`), corrupted UI rows |
| Crash when a battle loads or a unit appears | models: bones, materials, textures; a rider on a point that is not there; projectile displays |
| The mod does nothing | `lua_mod_log.txt`: not loaded, or an error at the first line that ran. Wrong campaign folder. A listener on an event that never fires |
| It works in a new campaign only | state that lives in the save: pools, bundles, features set at the start |
| A blank or a key for a name | a missing text; `./forge text <slug> <key>` |
| A pink or black model | a texture or material path; a base colour in the wrong format |
| Works alone, not with other mods | the same row or file twice; an event swallowed by another turn handler |

4. **The game's own table check** is off by default. In `%APPDATA%\The Creative Assembly\Warhammer3\scripts\preferences.script.txt` the
   line `vfs_log_level 1;` turns it on; it writes `logs\db_validation.log.txt` at the next start. It is the user's setting: ask first.
5. **Bisect** a crash nobody can read: build with half of the tables or files, install, start. Halve again. Write down each step.
6. A script error in the campaign: make the same state in the simulator (`game.start{...}`) and run the steps. When the simulator does
   not fail where the game does, the simulator is wrong: fix it, then the mod.

When it is found: the test that shows it, the fix, a fact in `knowledge/` when the game surprised you.
