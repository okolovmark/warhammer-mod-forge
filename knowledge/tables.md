# Tables: how the game reads db files

- Every pack may carry `db\<table>_tables\<name>`. The game merges all files of a table. A file named `data__` replaces the vanilla
  one whole: never use that name. (vanilla data and working mods, 9.0.4)
- When two files hold the same key, the file whose name sorts first wins, so replacements go into names that start with `!!`. The forge
  does that for `Replace` rows. (working mods: vc-morghasts uses `!!!`, Imperial Tank Workshop `!`)
- A table has a version. After a patch a changed table gets a new one, and a mod built for the old one breaks: `check` says "made for
  another patch". Get the new `schema_wh3.ron`, run `./forge schema`, rebuild. (two installed mods had old versions on 9.0.4)
- `twad_key_deletes` deletes records of the game or of other mods by table and key. Deleting a row others point to crashes.
  (Creative Assembly, documentation/pack/deleting_dave_records.txt in data.pack)
- The game can check tables itself: `vfs_log_level 1;` in `%APPDATA%\The Creative Assembly\Warhammer3\scripts\preferences.script.txt`,
  output in `logs\db_validation.log.txt`. (documentation/pack/database_validation_log.txt; not tried yet)
- The schema marks key columns, and is not always complete: where vanilla rows repeat a key, the forge does not apply `dup-key`.
- A table read with the wrong column order can still end at the last byte. Trust the schema, not a parse that happened to fit.
  (vc-morghasts: `effect_bonus_value_unit_list_junctions` is bonus, list, effect)
- `technology_ui_groups` with a new box in the tech tree corrupted memory at the start of a campaign. New nodes go without a group.
  (vc-morghasts, seen in game)
