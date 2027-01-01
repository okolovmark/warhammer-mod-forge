# Tables: how the game reads db files

- Every pack may carry `db\<table>_tables\<name>`. The game merges all files of a table. A file named `data__` replaces the vanilla
  one whole: never use that name. (vanilla data and working mods, 9.0.4)
- When two files hold the same key, the file whose name sorts first wins, so replacements go into names that start with `!!`. The forge
  does that for `Replace` rows. (working mods: vc-morghasts uses `!!!`, Imperial Tank Workshop `!`)
- A table has a version. After a patch a changed table gets a new one, and a mod built for the old one breaks: `check` says "made for
  another patch". Get the new `schema_wh3.ron`, run `./forge schema`, rebuild. (two installed mods had old versions on 9.0.4)
- `twad_key_deletes` deletes records of the game or of other mods by table and key. Deleting a row others point to crashes. The key is the values of the key columns, one behind the other, in the order of the
  columns (`wh_main_DWARFS_oathswh_main_bas_dwf`), but the order is the game's own and not always that of the file: a mod that works writes skill, level, effect for `character_skill_level_to_effects_junctions`. See in the game that the row is gone. In build code `m.Delete(table, "a|b")`, declared in mod.json as an override.
  (Creative Assembly, documentation/pack/deleting_dave_records.txt in data.pack)
- The game can check tables itself: `vfs_log_level 1;` in `%APPDATA%\The Creative Assembly\Warhammer3\scripts\preferences.script.txt`,
  output in `logs\db_validation.log.txt`. It names every table as it is loaded: when the game dies at the start, the last line is the
  table to look at. (documentation/pack/database_validation_log.txt; done on 2026-12-30)
- **No mod may carry an `..._ownership_content_pack_junctions` table.** One new row in it, and the game closes about nine seconds after the
  start: exit code 0, no message, no crash report. Tried with the ones of units, agent subtypes, technologies and building levels. A copy of
  a DLC unit therefore belongs to nobody, and only the script can keep it behind its DLC. (seen in game, 9.0.4)
- The game starts without its launcher: `Warhammer3.exe <file>;` in the game's folder, with Steam running. The file lists the mods:
  `add_working_directory "C:/folder";` and `mod "x.pack";`, and may stand anywhere, so a pack can be tried without installing it. A
  pack of the same name in `data` wins over the folder: try it under another name. (seen in game, 9.0.4)
- The schema marks key columns, and is not always complete: where vanilla rows repeat a key, the forge does not apply `dup-key`.
- A table read with the wrong column order can still end at the last byte. Trust the schema, not a parse that happened to fit.
  (vc-morghasts: `effect_bonus_value_unit_list_junctions` is bonus, list, effect)
- `technology_ui_groups` with a new box in the tech tree corrupted memory at the start of a campaign. New nodes go without a group.
  (vc-morghasts, seen in game)
- **A unit is in a unit set by its name or by its kind**: a row of `unit_set_to_unit_junctions` may hold a caste, category or class instead of a unit. The general
  artillery effects (range, reload, damage, upkeep, experience; traits, followers, technologies) hang on `all_land_artillery` and `artillery_units`, which hold the
  classes `art_fix`, `art_fld`, `art_siege`; `missile_units` holds the caste `warmachine`. A war machine of class `chariot` misses all of them until it is added
  by name, as vanilla does for the Thunderbarge. `war_machines` and `chariots` carry the same two effects: one of them is enough. (vanilla data)
- **A man fires one weapon.** Everybody in vanilla who fires two at once is a mount or a machine with riders: the Rotting Prometheans (`..._gunnery_mob_0`) are 12 crabs with two gunners each, who go on in a melee
  (`autonomous_rider_can_shoot_in_melee`), and count as 24 men; the Necrofex Colossus fires its cannon with the first ammunition and its crew with the second. Such a unit is `war_beast` with `mount` and `num_mounts`. A weapon can also have a second kind of shot: a row of `missile_weapons_to_projectiles` beside its `default_projectile`, and the
  battle shows a button to choose (name and picture from `projectile_shot_type_displays`). The two need different `shot_type`s, and not one with `requires_effect_enabling` (`artillery_flammable`), which waits for a technology.
  Vanilla has it on Bolt Throwers, the Sisters of Twilight, the Skycutter and a Master Engineer on foot. Both take from the same ammunition, and `audio_type` is the weapon's: one sound for both. (vanilla data, not tried)
- **Ammunition counts shots, not pellets**: Grudge-Rakers with 2 shots of 3 pellets carry 44 for the 22 volleys of the Thunderers. A burst counts each of its parts. (vanilla data)
- **Fire on the ground** is `projectiles.spawned_vortex`, a row of `battle_vortexs`; that of the Gyrobomber's Fire Bombs burns 6 seconds. Exalted Flamers leave nine a man and volley, so many small ones are no trouble to vanilla. (vanilla data)
- **A mod speaks one language in the texts of the tables.** The name of a unit is shown as it stands: `{{CcoStaticObject:GetIfElse(LocLanguage == "RU", ...)}}` in it appears on the card letter by letter (seen in game, 2027-01-01). Vanilla has such expressions only in texts of events and of the interface. A script does learn the language,
  `common.get_context_value("LocLanguage")` gives `RU`, `EN`, ..., so a screen of one's own could speak them all; names and effects need a pack for each language.
- **Speed can only be raised in percent** (`mod_land_movement_battle`); vanilla goes up to 60. (vanilla data)

A value of `cdir_events_mission_option_junctions` is one line for all units a mission counts: the longest of vanilla has 349 letters. Hundreds of units of ours cannot all stand there. (vanilla data, 9.0.4)
