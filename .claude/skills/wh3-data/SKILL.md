---
name: wh3-data
description: "How WARHAMMER III's db tables fit together and how a mod adds to them with the forge: units, weapons, abilities, unit sets, effects, pools, texts; the build code (IModBuild, Clone, CloneLinks, Replace, Text, Id) and tsv files. Use before writing or changing any table row."
---

# Tables

Ask the game first: `./forge find <key>` (which tables use it), `rows vanilla <table> <regex> --cols a,b`, `card vanilla <unit>`.
Then read `knowledge/tables.md` and the file of your topic there.

## Two ways to write rows

**`db/<table>.tsv`** for a few rows. Tab separated, column names first. `@from` copies a vanilla row, `@replace` changes one
(declare it in `mod.json`). Empty cells keep the copied value; `""` means empty.

    @from	key	damage	ap_damage
    wh_dwf_cannon_ball	dwk_long_ball	120	400

**`src/*.cs`** for anything with a rule in it: parts, combinations, prices. One class, run by `./forge build`:

```csharp
public class Parts : IModBuild {
    public void Build(Mod m) {
        var (main, land) = m.CloneUnit("wh_main_dwf_veh_gyrobomber", "dwk_bomber", "Grudge Bomber", "Steady hands and a long memory.",
            main: new object[] { "recruitment_cost", 1400, "multiplayer_cost", 1400, "upkeep_cost", 350 },
            land: new object[] { "morale", 75 });
        var shot = m.Clone("projectiles", "wh_dwf_gyrobomber_clattergun_bullet", "dwk_bomber_bullet", "ap_damage", 20);
        m.Clone("missile_weapons", "wh_main_dwf_clatter_gun", "dwk_bomber_gun", "default_projectile", shot["key"]);
        land["primary_missile_weapon"] = "dwk_bomber_gun";
    }
}
```

`CloneUnit` copies both rows, texts, variant and every table that says what the unit is: military groups, sets, abilities, riders,
attrition (`Mod.UnitLinks`). It leaves out where the unit is met: buildings, garrisons, custom battle, story
armies. Leave a table out with `skip:`. Then `./forge diff <slug> <base> <new>` shows what differs, and nothing else may.

`Clone` copies one row and remembers its base, so the `link` rule can say what a copy misses. `CloneLinks` copies the rows of one
junction table. `m.Id(table, column, salt)` gives a free number for
an id column. `m.Table(t)`, `m.Vanilla(t, key)`, `m.Replace(...)`, `m.File(path, bytes or text)` do what they say. The build must give
the same bytes every time: no clock, no unseeded random. Only the time of the build in the pack's header differs, and the forge writes it.

## The unit, table by table

| Table | Holds |
|---|---|
| `main_units` | what is recruited: cost, upkeep, men, tier, turns, caste, UI group, voice |
| `land_units` | the fight: attack, defence, morale, ammo, weapon, armour, entity, engine or mount, attribute group, AI group |
| `unit_variants` + `variants` | model (`.variantmeshdefinition`) and unit card |
| `units_to_groupings_military_permissions` | which military groups may own it. No row, no owner |
| `unit_set_to_unit_junctions` | the sets that skills, technologies and effects name. Miss one and a lord's red skill passes it by |
| `land_units_to_unit_abilites_junctions` (sic) | its abilities |
| `unit_attributes_to_groups_junctions` | flying, terror, unbreakable, ... through the attribute group |
| `ui_unit_bullet_point_unit_overrides` | the strengths on the card |
| `building_units_allowed` | recruitment from a building |
| `mercenary_unit_groups` + `mercenary_pool_to_groups_junctions` | recruitment from a pool |
| `campaign_map_attrition_unit_immunities` | attrition |
| `main_unit_ownership_content_pack_junctions` | the game or DLC a unit belongs to. **Never in a mod**: the game closes at the start |
| `unit_banner_unit_height_offsets`, `unit_to_unit_list_junctions` | the banner's height; lists that caps and alliances use |
| `units_custom_battle_permissions` | custom battles |

**Weapons**: `missile_weapons` -> `projectiles` -> `projectiles_explosions`, `projectile_displays`, contact and shrapnel. The reload is
`base_reload_time` cut by the unit's `reload` skill; salvo is `projectile_number` x `burst_size` x `shots_per_volley`; ammunition counts
shots, not salvoes, for burst weapons. `card` does the sums.

**Machines**: an engine (`land_units.engine`) or a mount (`land_units.mount`) with riders and guns on attachment points
(`battle_personalities` -> `battle_entity_stats` -> weapon). Speed and size sit in `battle_entities`, so every speed is an entity of
its own. See the `wh3-models` skill.

**Abilities**: `unit_abilities` + `unit_special_abilities` (its `unique_id` must be free) -> phases -> stat effects. Clone the closest
one with its phases.

**Effects**: `effects` + a bonus value junction (what it does to which set) + `effect_bundles_to_effects_junctions` (scope and value).
The scope decides whether it works at all: `knowledge/effects.md`.

**Texts**: `m.Text(row, column, text)` or `loc/en.tsv` (key, tab, text). A mod's `.loc` serves every language of the game.

## Balance

Put the new unit beside the vanilla one of its role: `card` for both. Cost follows power; upkeep is about a quarter of cost for most
units. A stat outside everything vanilla has shows up as a `range` note: read them with `./forge check <slug> --all`.
