# Effects: scopes, caps, recruitment time

- **The scope decides whether an effect works.** Recruitment time: province scope (`faction_to_province_own_unseen`) for local
  recruitment, faction scope (`faction_to_faction_own_unseen`) for the global pool only, force scope (`faction_to_force_own_unseen`)
  for armies that recruit themselves (hordes, Vampire Coast ships). The global pool's base time is twice the unit's `create_time`.
  (vc-morghasts, seen in game)
- `effect_bundles_to_effects_junctions` is keyed by bundle and effect: the same effect twice in a bundle with two scopes voids the table.
  Make one effect per scope. (vc-morghasts)
- **Accuracy reaches one unit through an ability alone.** No effect on a unit set moves it, only one for a whole force (`unit_stat_bonus_accuracy_mod`); a passive whose phase has `stat_accuracy` does. Every land unit has an accuracy of 10, and vanilla's passives add 15 (the Prospector's Spyglass) to 40. `wh3_dlc26_unit_passive_shoot_da_runts` is for itself alone and always on, but a copy
  needs `intensity_based_activation` false and not its row of `unit_abilities_to_additional_ui_effects_juncs`, or it waits for a hundred kills. (vanilla data, 2027-01-01)
- **No flyer of vanilla has `stalk` from the start, but effects give it to some**: the flying monsters of the Chaos Dwarfs (`wh3_dlc23_chd_category_flying_beasts`), the Harpies of Khazrak, Fell Bats and Carrion (`nag_fell_bats_carrion`). Many have `guerrilla_deploy`. The game does hide a unit that flies: Gyrocopters with `stalk` from an effect wear the sign of a hidden unit, and with `guerrilla_deploy` they are placed far ahead. (vanilla data; seen in game, 2027-01-02)
- Unit caps over all armies are allowances: `unit_lists`, `unit_to_unit_list_junctions`, `unit_allowances` (with a faction set, so nobody
  else is touched) and `effect_bonus_value_unit_list_junctions` with `unit_allowance_point_cap_mod`. (vc-morghasts)
- A script puts a permanent bundle on a faction with `cm:apply_effect_bundle(key, faction, 0)`. (vc-morghasts, seen in game)
- `faction_military_group` is not the culture: factions of one race can have a group of their own (Neferata, Sartosa, Arkhan, Elspeth,
  Reikland). A permission row for the main group leaves them out. (vc-morghasts bug report, 2026-12)
- **An upgrade can belong to one hired unit**: `unit_purchasable_effects` (an effect bundle with a cost) and `unit_purchasable_effect_sets` (which units may have it). A script gives it with
  `cm:faction_purchase_unit_effect(faction, unit, effect)`, the effect taken from `unit:get_unit_purchasable_effects()`. Greenskin scrap and Throt's Flesh Lab work so, with the scope
  `character_to_character_own`; Throt lowers even the upkeep of one unit (`wh2_dlc16_unit_upkeep`, `upkeep_mod` on `all_units`). **It works for Dwarfs too**: armour, spell
  resistance, upkeep, an attribute and an ability, each on one of three equal units, through effects on a unit set of our own; the turn and a load keep them, and the unit's card shows a
  badge with the list. A unit that could still buy something wears a blinking arrow; nothing in the Dwarfs' interface lets the player buy (the panel for it is made for Greenskins and Wood
  Elves). `cm:faction_set_unit_purchasable_effect_lock_state` locks an upgrade for a faction; `unit_purchasable_effect_lock_reasons` holds the text of the lock.
  (yard probe, seen in game, 2026-12-31; a swapped weapon was not looked at)
- The shares of upkeep of several upgrades add up with each other, but multiply with a higher `upkeep_cost` in the unit's own row. (arithmetic of the tables)
- **What a blow or a shot leaves on whom it hits** is `melee_weapons.contact_phase` and `projectiles.contact_stat_effect`: a row of `special_ability_phases` with its `duration`, and beside it `special_ability_phase_stat_effects` and
  `special_ability_phase_attribute_effects`. The column takes a group of `special_ability_contact_phase_groups` as well: then a weapon leaves several (vanilla's Handmaidens). Three of them: `wh2_dlc11_unit_contact_disrupted` (ten seconds: no spells,
  no abilities, physical resistance -10), `wh2_dlc17_unit_contact_dazed` (ten: speed -25 %, melee defence -10), `wh2_dlc16_unit_contact_weakened` (thirty: damage -25 %). (vanilla data)
- **Charge defence asks for bracing.** `charge_defense` is "When bracing, this unit negates the charge bonus of any attacker"; of 199 vanilla units with it 198 have `land_units.can_brace`. Vanilla's "Dig In!" gives it to organ guns and flame cannons too, which cannot brace: whether it does
  anything there nobody has seen. Engines that can brace are the Goblin-Hewer and eight chariots with a character on them. (vanilla data)
- **What makes recruitment cheaper is mostly local.** `cost_mod` on a unit set comes from salt mines, the Powder Mixer, an edict and the Underdeeps for one province, or from a lord for one army (but for Grombindal's Eager Kin, 5 to 15 % for all armies); a script cannot ask for it (`bonus_values()` has no unit sets). A price that a script takes knows nothing
  of it. (vanilla data and documentation)
- **Runes and upgrades that change a gun's shells** are rows of `unit_missile_weapon_junctions` (unit, missile weapon) that an effect turns on through `effect_bonus_value_missile_weapon_junctions`. Where the gun is a rider, as on the Steam Tank and the Thunderbarge, `battle_entity_stats_override` names the
  rider's stats. Who may carry a rune is `banners_permitted_unit_sets`. A battery has the same rows a second time without an effect: nothing turns those on. (vanilla data)
