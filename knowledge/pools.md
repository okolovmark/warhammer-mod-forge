# Mercenary pools: garages, renown, raise dead

- A pool of its own: `mercenary_pools` (key, recruitment source, UI info), `recruitment_sources` (how many per army),
  `ui_mercenary_recruitment_infos` (button, icon, texts), one `mercenary_unit_groups` row per unit and one
  `mercenary_pool_to_groups_junctions` row that puts the group into the pool. (vanilla data; Imperial Tank Workshop does exactly this)
- **Pool state lives in the save.** Table changes do not reach a campaign that has the pool already. A script adds entries on load:
  `cm:add_unit_to_faction_mercenary_pool`. (unlimited-mercenaries, vc-morghasts, seen in game)
- An entry is keyed by unit and recruitment source and never changes after it was made: a second call does nothing. To add stock use
  `cm:add_units_to_faction_mercenary_pool`, which needs the entry to exist. (same; the simulator behaves so)
- Hire cost follows from unit and source. `recruitment_cost` 0 makes the hire free: right when the player paid at the build.
- `mercenary_unit_groups` must keep the exact tail of the vanilla row. A layout that only parses gave a pool that never appeared.
  (vc-morghasts, seen in game; the forge writes by the schema)
- Entries that scripts of the game grant at the very start of a campaign keep their vanilla cap. (unlimited-mercenaries)
- The per-army limit on the screen shows the base value even when an effect raises it. (unlimited-mercenaries, seen in game)
