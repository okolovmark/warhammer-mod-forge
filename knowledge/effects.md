# Effects: scopes, caps, recruitment time

- **The scope decides whether an effect works.** Recruitment time: province scope (`faction_to_province_own_unseen`) for local
  recruitment, faction scope (`faction_to_faction_own_unseen`) for the global pool only, force scope (`faction_to_force_own_unseen`)
  for armies that recruit themselves (hordes, Vampire Coast ships). The global pool's base time is twice the unit's `create_time`.
  (vc-morghasts, seen in game)
- `effect_bundles_to_effects_junctions` is keyed by bundle and effect: the same effect twice in a bundle with two scopes voids the table.
  Make one effect per scope. (vc-morghasts)
- Unit caps over all armies are allowances: `unit_lists`, `unit_to_unit_list_junctions`, `unit_allowances` (with a faction set, so nobody
  else is touched) and `effect_bonus_value_unit_list_junctions` with `unit_allowance_point_cap_mod`. (vc-morghasts)
- A script puts a permanent bundle on a faction with `cm:apply_effect_bundle(key, faction, 0)`. (vc-morghasts, seen in game)
- `faction_military_group` is not the culture: factions of one race can have a group of their own (Neferata, Sartosa, Arkhan, Elspeth,
  Reikland). A permission row for the main group leaves them out. (vc-morghasts bug report, 2026-12)
