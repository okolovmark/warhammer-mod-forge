# Machines: tanks, copters, barges, wheels

- **Three builds.** A flyer such as the Gyrocopter is a man entity with the machine as its variant and one weapon in `land_units`. The
  Thunderbarge is a mount with 29 riders on attachment points. The Steam Tank is an engine with a hidden mount, an articulated record
  and riders for cannon, turret and commander. (vanilla data, 9.0.4)
- **The Thunderbarge is the most modular thing in the game**: cannons (`ap_cannon_left/right`), four bomb bays, two cupolas, twelve
  crew places and the smokestack are separate `battle_personalities`, each with its own weapon. Swapping one is a table row.
  (vanilla data)
- Attachment points come from the `.anim` in the tech folder: the Steam Tank has `ap_cannonposition_01`, `ap_turretposition_01`,
  `ap_riderposition_01`. (vanilla files)
- The Gyrocopter's variant has slots `base`, `weapon`, `head`, `body`: a new gun is a mesh rigged to `gyrocopter01` in the slot
  `weapon`. Vanilla has two guns and an obsidian skin. (vanilla files)
- The Goblin-Hewer stands on four **wheels**. The `SKL_M_track_..` bones of its skeleton `hewer01` move the drive chains, which never touch
  the ground: it is no example of a tracked machine. It belongs to Thrones of Decay. (vanilla files, seen in `shot`)
- **The Dwarf battering ram is a tank hull in all but name**: closed, armoured, two chimneys, a king's face, a hatch in the roof.
  `rigidmodels\buildings\dwf_batteringram\dwf_batteringram_piece01_destruct01.rigid_model_v2`, textures `warmachines\tex\dwf_siege_*`, no
  DLC. As a siege vehicle it has no engine or gun of its own. (vanilla data, seen in `shot`)
- `art\campaign\ships\...\dwf_monitor_ship_01` and `dwf_dreadnaught_ship_01` are Dwarf ironclads made for the campaign map: coarse, but with
  their own textures (`art\campaign\ships\tex\dwarf_ship_*`), turrets and chimneys. And
  `dwf_thunderbarge_harpoon_01` is a harpoon with a skeleton that no unit uses. (vanilla files, seen in `shot`)
- One unit per combination of parts works: Imperial Tank Workshop ships 18,865 generated units, 890 MB, most of it one merged model per
  hull. Its author keeps them out of effect tooltips, because long lists freeze the screen. (its pack and Workshop page, 2026-12)
- **How the Steam Tank fights in a melee**: its hull plays `wm_steamtank01_attack_02`, a ring of steam (`SPLASH_ATTACK`, 7 m, all round) with the figures of the
  land unit's melee weapon, every `melee_attack_interval`; `collision_attack_max_targets` is what it rams; and riders whose personality has
  `autonomous_rider_can_shoot_in_melee` go on shooting (the turret has it, the cannon in the bow has not). Its guns have a `minimum_range` of 5. Tanks of ours
  with a silent gun in the bow and guns from 0 m did nothing in a melee. (vanilla data; which of the two it was is open, 2026-12-30)
- DLC flags are strings such as `TW_WH3_THRONES_OF_DECAY_DWF` for `cm:is_dlc_flag_enabled`. (vanilla scripts)
- Older models (buildings, siege machines, campaign ships) name a `_diffuse.dds` that the game no longer ships: read `_base_colour.dds` and
  `_material_map.dds` beside it. (vanilla files; seen for `dwf_siege` and
  `dwarf_ship`)
- The Steam Tank's skeleton `steamtank01` has bones for four wheels (`wheel_left_0/1`, `wheel_right_0/1`), pistons, turbine and exhaust. A
  wheel rigged to them turns with the vanilla animations. (vanilla files; seen in game on the Guild Juggernaut, 2026-12-31)
- The Workshop mod Dwarf Steam Tank (2884798300, zerg93) is the vanilla Dwarf ram on the Steam Tank's skeleton: that way works in game. Its
  own wheels stand still, and it has no animation of its own. The author wrote under it on 2022-11-06 that others may "use/alter my custom
  assets"; its banners come from another author's mod. (its Workshop page, 2026-12-30)
- **An effect can swap the gun of one rider** while the campaign runs: `unit_missile_weapon_junctions` (unit, weapon,
  `battle_entity_stats_override` = the rider's stats) and `effect_bonus_value_missile_weapon_junctions` (`enable`). Vanilla does it for the
  Steam Tank's cannon and the Thunderbarge's cannons and bombs. The model does not change. (vanilla data, 9.0.4, not tried in a mod yet)
- **The Thunderbarge has no bomb ability.** Four riders at `ap_bomb_bay_...` throw `wh3_dlc25_dwf_thunderbarge_bomb`, all with the `battle_entity_stats` of one row (`wh3_dlc25_dwf_veh_thunderbarge_bomb`). An effect gives them another
  weapon through `effect_bonus_value_missile_weapon_junctions` and a row of `unit_missile_weapon_junctions` with that `battle_entity_stats_override`; a copy of the unit needs its own rows of both, or the game's own effects
  (`..._flaming_cannon_shots_thunderbarge`, `..._spirit_of_grungni_flaming_bombs`) pass it by. (vanilla data; our bombs not seen in the game yet)
- **Several guns on one flyer: a mount with riders.** Vanilla's own proof for a squad is the Skycutter of the High Elves (`wh3_dlc27_hef_veh_skycutter_bows`, `..._bolt_thrower`): `num_mounts` 4, `category` war_beast, two or three
  `autonomous_rider` rows to a machine, `num_men` = `max_men_per_ship` = all riders of all machines. The land unit needs no `primary_missile_weapon` of its own (the Rotting Prometheans' gunnery mob has none either). A Gyrocopter or a Gyrobomber
  is a "man" with a skeleton in vanilla and has no points: it wants a row in `mounts` with its entity and movements, and a tech file with the points. (vanilla data, 9.0.4; ours fly and shoot in the game, 2027-01-01)
- **The same personality may ride a unit only once**: the key of `land_units_to_battle_personalities_junctions` is personality and land unit. Two guns alike on one machine want a personality each; so one per gun and point.
- **Ammunition belongs to the unit, not to the gun**: `primary_ammo` and `secondary_ammo` of the land unit, counted in shots; `use_secondary_ammo_pool` of the missile weapon says from which. Riders with a slow and a fast gun on one machine: give
  each kind its store, or the fast one empties the slow one's. (vanilla data)
- The bombs of a Gyrobomber are an ability that starts from the machines (`activaters_entities`): riders that take the place of the gun leave it as it is. (vanilla data; not seen in the game yet)
- Room on the Thunderbarge, in metres of the mesh (x to its right, y up, z ahead): four of the crew at each side at x 1.7, y 1.91, z 2.9 / 1.5 / -0.1 / -1.5, a cannon at x 1.54, y 1.2, z 5.75; four men on the forecastle at y 3.59; captain, stoker and lookout at z -3.8 to -5.3.
- **Every rider brings a full load.** In battle a unit starts with `primary_ammo` times its men (`unit:starting_ammo()`): 285 times 12 for four Gyrobombers with three guns each, 240 times 29 for a Thunderbarge with her crew, 480 times 24 for a company in steam suits. (seen in game, 2027-01-01)
- **Vanilla's own character on a tank** is the Empire's Master Engineer, `wh3_dlc25_emp_cha_master_engineer_steam_tank`: the Steam Tank with `caste` lord, class `com`, his abilities, and a rider at `ap_riderposition_01` with `autonomous_rider_hero`. No other rider of a character has that mark. His movements are a full set from foot and the slots 1570, 2057 to 2062, 2104 to 2112 and 2114. (vanilla data and .bin files; ours not seen in the game yet)
- **`num_men` counts every rider of an engine, armed or not**: 182 of 182 vanilla units with one engine, the chimney of the Iron Daemon (`wh3_dlc23_chd_veh_locomotive_smokestack`) too. A thing may ride without `battle_entity_stats`. The set `wm_steam_tank_cannon01` has `DISABLE_MODEL` in the slots for being thrown off, which is probably how a rider goes with a destroyed tank. (vanilla data)
