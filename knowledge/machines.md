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
- The Goblin-Hewer runs on **tracks** in the game: its skeleton `hewer01` has 22 and more `SKL_M_track_..` bones. So tracked Dwarf
  machines exist in vanilla. It belongs to Thrones of Decay. (vanilla files)
- `art\campaign\ships\...\dwf_monitor_ship_01` and `dwf_dreadnaught_ship_01` are Dwarf ironclads made for the campaign map, and
  `dwf_thunderbarge_harpoon_01` is a harpoon with a skeleton that no unit uses. (vanilla files, seen in `shot`)
- One unit per combination of parts works: Imperial Tank Workshop ships 18,865 generated units, 890 MB, most of it one merged model per
  hull. Its author keeps them out of effect tooltips, because long lists freeze the screen. (its pack and Workshop page, 2026-12)
- DLC flags are strings such as `TW_WH3_THRONES_OF_DECAY_DWF` for `cm:is_dlc_flag_enabled`. (vanilla scripts)
