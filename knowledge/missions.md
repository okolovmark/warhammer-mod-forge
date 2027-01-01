# Missions from scripts, and the Legendary Grudges of the Dwarfs

- A mission whose conditions nobody met is settled with `cm:set_active_mission_status_for_faction(faction, key, "SUCCEEDED")`. The game's scripts do it (Bhashiva, Nagash, Dechala), two seconds after the
  mission was issued. (vanilla scripts, 9.0.6)
- What a mission pays stands in the save from the moment it is issued: a changed table or script reaches new missions only. To change what a running one pays, call it off and issue it anew. (reading of the
  scripts, not tried in the game)
- **A mission with a scripted objective is registered with the campaign manager when `mission_manager:trigger()` issues it, and again at every load.** A second manager of the same faction and key is a
  script error. Who issues such a mission anew writes the string himself and gives it to `cm:trigger_custom_mission_from_string`. (`lib_campaign_mission_manager.lua`, `lib_campaign_manager.lua`, 9.0.6)
- A mission that pays nothing is not taken: the library refuses to build its string. (same)
- The windows of missions (issued, aborted, success) share the subcategory `wh_event_subcategory_faction_missions_objectives`. `cm:disable_event_feed_events(true, "", <it>, "")` loses them for good, it does
  not hold them back. A comment in `lib_campaign_manager.lua` tells of a save in which events were never switched on again: lift it at every load. (vanilla data and scripts)
- **The ten Legendary Grudges** (`wh3_campaign_grudges_legendary.lua`, five in Realms of Chaos) are missions that every human Dwarf gets in the first tick. The computer gets none. An effect bundle and 2500
  settled grudges come from the mission itself, the rest from a listener on `MissionSucceeded`: places of the Underway Network (rituals), a relic or an item, the lord Mikael Leadstrong, three landmarks that
  were locked. Karak Zorn's pays 2500 Oathgold and has no bundle. (vanilla scripts)
- With two human Dwarfs that listener gives the lord and the items to both at each player's success, so each gets them twice. (reading of the script)
- **Vanilla forgets the gifts of the Hall of Dragons** when the game is loaded between the settling of the High Elf grudge and the building: `initialise()` asks the saved value
  `completed_high_elf_grudge_data`, which only the building writes. (reading of the script, 9.0.6)
- Confederating a Legendary Lord asks for 7500 settled grudges (`wh3_dlc25_dwf_grudge_points`) more than his faction has, and does not spend them. A script that takes some away is counted as spending
  (`BoG_ritual_spent_PooledResourceChanged`), and with 1000 in the pool every change may bring a dilemma: never give them only to take them back. (vanilla scripts and data)
- In Immortal Empires each settled Legendary Grudge counts for the short victory (one) and the long one (three). (`victory_objectives_config.lua`)
- `cm:get_campaign_name()` is `main_warhammer` in Immortal Empires and `wh3_main_chaos` in Realms of Chaos. (vanilla scripts)
- **The Underway Network needs no grudge and no effect bundle**: its interface asks only whether the rituals `wh3_dlc25_underway_teleport_*` are unlocked (`cm:unlock_ritual`). An army has to stand in the region of
  one of the places; the goal's owner is not asked. One cooldown of 10 turns for all places; the bundle of the Norse Dwarfs takes 3 off, a technology 2. The places show when the camera is all the way out.
  (`dlc25_underway_teleport.twui.xml`, `hud_campaign.twui.xml`; a running campaign with all places unlocked by script: the army travelled at once, then 7 turns, seen in game 2027-01-01)
- `cm:is_new_game()` is true only until the first save of a new campaign, not for its whole first session. Ask it in the first tick and remember the answer. (`lib_campaign_manager.lua`)
