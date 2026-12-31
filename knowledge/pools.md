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
- **`faction_to_mercenary_set_junctions` says whose a pool is**, one row for each faction. The `subculture_requirement` of a group only narrows that: Malakai's pool asks for Dwarfs and still
  belongs to `wh3_dlc25_dwf_malakai` alone. For all Dwarfs clone the rows of `wh3_dlc25_dwf_book_of_grudges_mercenary_pool` (18 factions). (vanilla data; the simulator gives pools so)
- **A pool of one's own gives a button of its own beside the army's others**, with one's own picture (`ui_mercenary_recruitment_infos.hud_icon_path`) and place (`button_order_index`). The hire is at once,
  costs `recruitment_cost` (0 is free; the panel shows the upkeep under each card), and fires `UnitTrained` with the unit in hand. (yard probe, seen in game, 2026-12-31)
- An entry with nothing in it stays in the panel, grey, "0/20". (yard probe, seen in game)
- The panel is `main_units_panel > recruitment_docker > recruitment_options > mercenary_display`; the menu over a chosen unit (rename, merge, disband) is `button_group_unit`, a list that takes one
  more child. `LandUnit <n>` is the card of the n-th unit of the chosen army. (`ui/campaign ui/units_panel.twui.xml`)
