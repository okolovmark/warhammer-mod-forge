# Recruitment: opening and locking units from a script

- `cm:add_event_restricted_unit_record_for_faction(unit, faction, [text key])` and its `remove_...` twin open and lock a unit of normal
  recruitment while the campaign runs, in the local and in the global pool. (recruit-probe, seen in game, 9.0.4)
- **A locked unit is not hidden.** It stands grey and in chains, behind all open cards, with or without a reason. The reason is a
  `campaign_localised_strings_string_<key>` text. (seen in game)
- **The tooltip of a building lists every unit it allows, locked or not**: 300 units ran off the screen. So a building carries few
  generated units; what differs in numbers only goes into effects. 300 cards did not slow the panel down. (seen in game)
- The cards are children of `main_units_panel > recruitment_options > recruitment_listbox > local1 (global, global_min) > listview >
  list_clip > list_box`. (`script\_lib\lib_campaign_ui.lua`)
- Effects on a unit set can change, among others, cost, upkeep, armour, speed, ammunition, range, reload, missile damage and
  resistances (`effect_bonus_value_ids_unit_sets`); a script can build a bundle of them with values of its own
  (`cm:create_new_custom_effect_bundle`, `cm:apply_custom_effect_bundle_to_faction`). (vanilla data and documentation, not tried yet)
- `unit_is_not_artillery_or_war_machine` may or may not count copters: caste `warmachine` in `main_units`, category `inf_ranged` in
  `land_units`. A Master Engineer beside Gyrocopters shows it: does Artillery Master light up on them? (open, 2026-12-30)
- **To turn a hired unit into another one, take it out and grant the new one**: `cm:remove_unit_from_character(lookup, key)` removes the first unit of that key,
  `cm:grant_unit_to_character(lookup, key, true, 1)` adds the new one at the end and answers a list with it. Experience and health start fresh: read
  `experience_level()` and `percentage_proportion_of_full_strength()` before, then `cm:add_experience_to_unit` and `cm:set_unit_hp_to_unary_of_maximum`. The game does
  so in `wh3_dlc29_glottkin_marks_of_nurgle.lua` and `wh3_campaign_caravans_core.lua`. `cm:upgrade_unit` is documented and used by no vanilla script. (vanilla scripts)
- The strengths on a unit card are rows of `ui_unit_bullet_point_unit_overrides`; 2,713 vanilla units show one to four, 29 show five, none more. (vanilla data)
- **Missions count units in two ways** (`cdir_events_mission_option_junctions`): `VAR_OBJECTIVE_UNIT_SET` ("kill 1,000 with Gyrocopters") takes every unit of the set, so
  a new unit in it counts; `VAR_OBJECTIVE_UNIT` ("have 3 of them") is a list of unit keys parted by `;`, and a new unit counts only when its key is added. For the flying machines of the
  Dwarfs three missions have such a list, all of Malakai's adventures: `..._dreadquake_destruction_6`, `..._undead_empowered_6`, `..._warpstone_bomb_5`. (vanilla data)
- Locking a unit for a player's faction leaves it in garrisons, starting armies, quest battles, payloads and with the computer: those do not recruit it. A condition
  `CND_CAN_RECRUIT_UNIT` may fail then (`wh_main_incident_dwf_sky_saboteur` for the Gyrocopter). (vanilla data, not seen in game)
- Vanilla asks for the units it grants with `cm:grant_unit_to_character(lookup, key, true, 1)` and walks the list it answers with (`wh3_campaign_caravans_core.lua`). Whether `UnitTrained` comes for such a unit nobody has seen:
  a listener that hands something to newly hired units has to tell them apart. (vanilla scripts)
- The scripts of a campaign start anew after every battle, before its armies are sorted out: ask `cm:model():pending_battle():is_active()` before a unit is taken or given in the first tick. (documentation; how the game takes it
  otherwise was not tried) **A game saved on the screen before a battle is loaded with that battle pending too**: what the first tick left out for it has to be done once it is over, or it waits for the next turn. Ask again with
  `cm:callback` every second. (a player's save, read 2027-01-01: `PENDING_BATTLE` stands there with an entry in `READY_FOR_ORDERS`, which a save between battles has not)
- **An army that an ally has lent stands among the player's forces**, and goes home one day: `general_character():is_loaned()` tells. Whoever changes units in the player's armies leaves it out. (documentation; that it is in `military_force_list` was not tried)
- **The Gyrocopters of the Grudge Settlers** are `wh_main_dwf_veh_gyrocopter_1_grudge_reward`, hired from the pool of the Book of Grudges, which scripts, rituals, victory conditions and other mods fill by that key. To change them
  keep the key: rows that name it in `unit_purchasable_effect_sets` and in unit sets give it upgrades, a text of its `land_units` row another name. (vanilla data)
- **A copied unit is copied into rogue armies too**: `units_to_groupings_military_permissions` has the peoples of a unit and the rogue armies that may field it (`wh2_main_rogue_doomseekers`, `wh2_dlc11_cst_rogue_bleak_coast_buccaneers`, ...). All Dwarf factions have `wh_main_group_dwarfs`: a unit for them
  alone keeps that row and no other. (vanilla data)
- **And into armies out of nowhere**: `unit_to_unit_list_junctions` holds the caps of a unit, but also what some armies are made of that the game puts on the map by itself: `spawnable_forces.permitted_units` and `spawnable_force_unit_list_junctions` name such lists, as `wh3_dlc29_alliance_order_dwf` for 37 Dwarf units. `CloneUnit` leaves those out and copies the caps (`Mod.Inherited`).
- **A lord or hero rides by a chain of rows**: skill (`character_skills`, rank in `character_skill_level_details.unlocked_at_rank`) -> `character_skill_level_to_ancillaries_junctions` -> an ancillary of the category `mount` with `provided_bodyguard_unit`, which is a whole unit of its own with his abilities. `ancillaries_included_agent_subtypes` says who may carry it. Nearly every
  mount comes by itself at its rank, without a point: a row of `character_skills_to_level_reached_criterias`. Who is past that rank already never reaches it: vanilla asks `has_skill` and `character_details():is_skill_awaiting_commit(skill)` and calls `cm:add_skill(character, skill, true, true)`, with the character, not his lookup string. (`wh3_dlc29_vampire_lairs.lua`; vanilla data)
- **A save names a character's tree and the skills he has learned, not the nodes of the tree**: so a new node should reach those of a running campaign. (read in a save, 2027-01-02; not seen in the game yet)
- Room in an army is `force:recruitment_item_count() + force:unit_list():num_items() < 20`. (`wh3_dlc27_nor_kinfolk.lua`)
- **The Dwarfs of the computer do have Oathgold, but little**: the larger ones 8 to 229 on turns 77 and 112, the small ones mostly none. Gold mines and trade depots give it to anyone, the grudges' missions to players alone, and twenty technologies cost 250 to 1,000. (three saves of a player, 2027-01-02)
- **Gold of the Dwarfs of the computer**: 1,000 to 5,000 on turn 10; the larger ones 2,000 to 91,000 on turn 77 and 2,000 to 25,000 on turn 112, the small holds mostly 2,000 to 5,000 all the time. (the same three saves)
- `cm:is_dlc_flag_enabled(flag, faction)` is for factions of players. For the computer ask `cm:is_dlc_flag_enabled_by_anyone(flag)`. Factions made for an invasion are neither rebels nor quest factions: only `_invasion` at the end of their key tells. (library and tables)
