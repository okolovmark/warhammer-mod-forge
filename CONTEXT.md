# The words used here

**Pack**: the `.pack` archive the game loads. A mod is one pack.

**Vanilla**: the game as Creative Assembly ships it, read from the packs its `manifest.txt` lists.

**Table**: a db table of the game. `land_units` here, `db\land_units_tables\...` in a pack.
_Avoid_: `land_units_tables` in prose

**Unit**: a row of `main_units`, what a player recruits. It points to a **land unit** (`land_units`), which holds the battle stats.
_Avoid_: "unit" for a single soldier; that is an **entity**

**Entity**: one body on the battlefield (`battle_entities`): speed, mass, size, hit points.

**Engine**: a machine in `battlefield_engines`: a cannon, a tank hull. NOT the forge's own `engine/` folder; that one is "the forge's engine".

**Mount**: what a land unit rides (`mounts`). The Thunderbarge is a mount, not an engine.

**Rider**: a figure or gun on an attachment point of a mount or engine: `battle_personalities` through
`land_units_to_battle_personalities_junctions`.

**Attachment point**: an `ap_...` bone in the `.anim` of a model's tech folder.

**Variant**: `variants`, which names a `.variantmeshdefinition` file: the slots and models of a body.

**Pool**: a mercenary pool, a stock of units a faction hires at once. The Raise Dead, Waaagh and workshop garage screens are pools.

**Run**: one piece of work on one mod, from the plan to the release. **Gate**: what must hold before the next step.

**Case**: an acceptance case of `CASES.md`. Kind `pack` is judged on the built pack, kind `game` by a person who plays.

**Holdout scenario**: a hidden case the session that develops never sees.

**Mutant**: one small break of the mod, to see whether a test notices.
