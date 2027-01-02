# Scripts and the game's own documentation

- `data.pack` holds the API documentation of Creative Assembly under `documentation\script`: 5,500 signatures and 760 events.
  `./forge api` reads it. The documentation of UI contexts is in `documentation\ui`. (9.0.4)
- `cm:` and `core:` functions are in the documentation with types. Functions of game objects (faction, character) are listed in
  `scripting_doc.html` with return types, some without their parameters.
- The game loads `script\campaign\mod\*.lua` by itself and says so in `lua_mod_log.txt` beside the exe. A script with a syntax error is
  missing there. (seen in the log)
- In multiplayer `cm:get_local_faction()`, `..._name()`, `..._culture()` and `..._subculture()` report a script error and return false
  unless `true` is passed. (`script\_lib\lib_campaign_manager.lua`, 9.0.4)
- A new campaign fires `WorldStartRound` and `FactionTurnStart` with `cm:turn_number() == 1` after the first tick. (the game's own
  scripts wait for them so: `wh3_dlc29_nag_black_pyramid.lua`, `wh3_campaign_ai.lua`)
- `cm:callback` counts model seconds, `cm:real_callback` clock milliseconds. During the end turn model time races, and a library guard
  stretches it to real time in single player only. (documentation of the timer manager)
- Lua of the game is 5.1. The simulator runs MoonSharp, which is closer to 5.2: `setfenv` is not there, and `select("#", ...)` counts an
  empty list as one. (measured)
- Compression in a mod pack: zstd or lz4 are both read. Creative Assembly advises against it for models, sound and video.
  (documentation/pack/compression.txt)
- `RecruitmentItemIssuedByPlayer` and `RecruitmentItemCancelledByPlayer` name the unit as text: `context:main_unit_record()`. `UnitTrained`
  comes when it joins the army. No interface lists what is in the queue. (documentation\script\scripting_doc.html, 9.0.4)
- `cm:faction_add_pooled_resource(faction, resource, factor, n)` takes the key of `pooled_resource_factors` ("technology"), not the id of the
  junction row. A factor has its own bounds: `technology` can only take Oathgold away. (vanilla data and scripts)
- **`cm:remove_real_callback` is broken in the game**: `lib_timer_manager.lua` unregisters the timer and then writes `real_timer[id] = nil` where it means `real_timers[id]`, so the entry stays in
  the list and every later call with the same name meets it again. It throws no error (tried in the game). Do not start and stop a timer by name: let one run for good and ask at its start whether
  there is anything to do. (9.0.4, read in the library)
- **The game's Lua is a 5.1 with changes.** `string.find`, `sub` and `len` are the game's own and know Russian letters. Its `string.find` looks for plain text, never for a pattern, and takes three
  arguments: `string.find(text, "^word")` and `string.find(text, "%d")` answer nil. Lua's own are `string.find_lua`, `sub_lua`, `len_lua`; `match`, `gmatch` and `gsub` know patterns as ever, and
  there are `string.starts_with` and `string.ends_with`. (`lib_lua_extensions.lua`, `./forge api ^string`; nine patterns tried in the game)
- **Never call `string.find` with a fourth argument** (`..., 1, true`). A test script did it in the first tick, inside `pcall`: the start of all later scripts broke off there without a word, and at the
  next click on an army the game crashed in its own `context:character()`. The log ends with the line before that call; that it was this call and not one of the next is a conclusion. The core library keeps the same call commented out, "if we move to a later version of lua". The check blocks it.
- `math.huge` is nil, so `x < math.huge` is an error. (noted by the author of another mod after a live run; it fits what our script did)
- Numbers are single precision, about seven digits, says the library. The simulator counts with doubles.
- **A button of one's own in the menu over a chosen unit** works: `core:get_or_create_component(name, "ui/templates/square_medium_button.twui.xml", menu)` with `menu` = `button_group_unit`. The menu lays
  it out below its own buttons and grows by 55 pixels; a hidden button takes no room. The game keeps it when another unit is chosen and drops it with the panel, so look for it a few times a second.
  Parts of one unit bought and taken back from there show on its card at once. (Dwarf workshop, seen in the game 2026-12-31)
- **Do not try out in the player's game what the documentation answers**: `./forge api` and `lib_lua_extensions.lua` had all of this.
- **An error in a timer or a listener is silent**: the released game calls them unprotected (`event_unprotected_callback`) and writes nothing into `lua_mod_log.txt`; the rest of that function does not
  run, and it fails again at the next tick. A function that seems to do nothing may be failing: wrap it in `xpcall` and write with `ModLog`. (core library, 9.0.4)
- **Which unit of an army is chosen** no event tells: `UnitSelectedCampaign` stands in `events.lua`, but the game's program does not know it. The state of its card does: `units_panel >
  main_units_panel > units`, child `LandUnit n` in the state `selected`, or `selected_hover` under the mouse, all others `active`. The menu `button_group_unit` is visible while a unit is chosen and
  stands over its card. (9.0.4, measured with a script that wrote places and states into the log)
- A card of the interface knows what it stands for: `card:GetContextObjectId("CcoCampaignUnit")` is the number (`command_queue_index`) of the unit on a card of the army
  panel, `card:GetContextObject("CcoMainUnitRecord"):Call("Key")` the unit key on a card of a recruitment or hire panel. Which types a component holds stands in its layout
  under `ContextObjectStore`. Never count cards or take their ids apart. (`land_unit_card.twui.xml`, `recruitment_item.twui.xml`, `wh_campaign_scripted_tours.lua`, 9.0.4)
- The slots of a horde have two names: the documentation says `horde_details():slot_list()`, the one vanilla script that asks (`victory_objectives_config_utils.lua`) calls
  `military_force_slot_list()`. Take whichever is there. (9.0.4, not tried in the game)
- Oathgold: the factors `buildings` and `missions` go both ways, `technology`, `smelting` and `forging_items` only take. (`pooled_resource_factor_junctions`, 9.0.4)
- `SetStateText` writes into the present state of a component only. `SetText` writes into all of them, `SetTooltipText` does with `true` as
  its third argument. (documentation\script\campaign\uicomponent.html)
- In a layout the mouse changes a state by number: 0 (left out) it comes, 1 it goes, 2 button down, 3 button up. A text without
  `texthbehaviour` wraps in its box, "Never split" keeps one line. (counted over the vanilla layouts)
- The fonts of the game (`.cuf`) can be read, so a test can measure whether a text fits: `ui.fits(id, 1.33)`. (`engine/GameFont.cs`; 2,184
  of about 2,320 vanilla text boxes match to the pixel)
- A custom effect bundle may start from a row of `effect_bundles` without effects of its own; duration 0 has no end. (vanilla scripts:
  `wh3_main_payload_stolen_loot`; scripting_doc.html)
- **A tiled picture is not stretched to its box, it is laid down again**: a button of 62 pixels with a picture of 34, `tile="true"` and margins left and right only, stood there twice, one under the other. Leave `tile` out and give all four margins
  (order: top, right, bottom, left) where a box is higher than its picture. (seen in game, 2027-01-01; the rule `layout` finds it)
- **The game closes on a chain of buildings without a building set** (`Warhammer3.exe+0x11251BC` or `+0x11251C0`, 9.0.6, when a campaign begins or loads, or a town is chosen). The interface asks each chain that a town can have for its set (`PlayersFactionChainList`,
  `PossibleBuildingSetList`, `BuildingSetContext`), and a chain without one reads memory that nobody filled: nothing when the game runs alone, rubbish with many mods. So it may go well for a whole evening and close at every start the next. The program gives a chain
  its set only by a row of `building_set_to_building_junctions` that names the chain itself (not a level of it), does not exclude it, and whose set has `show_in_ui` (read in the program, +0x7432fc). **A hidden set is none.** Vanilla has such chains: nine of the Dwarfs
  (`wh_main_DWARFS_oaths` and the blocked places of the Underdeeps), and some of Nakai, the Vampire Counts, the Empire and the rogue armies. The rule `building-set` finds those of a mod. (four crash dumps, 2027-01-01; with shown sets a campaign that closed twice at its start began and went on for nine turns, the lists of the capital opened)
- **A chain is taken out of its places by a row**: `building_chain_set_items` with `remove` true. The game does it with chains that a set gets from its parent (`wh3_main_secondary_core_generic_major` takes out what only smaller towns have). A delete of the chain's row in
  `building_chain_availability_sets` with `twad_key_deletes` did not help, whether because the key was in the wrong order or because the list is made from something else is not known. (two crash dumps, 2027-01-01; with the row the Hall of Oaths is offered no more, seen in game)
- **A chain is offered only when one of its levels has `visible_in_ui`**, in the menu of an empty place and in the building browser alike, whatever its set. (read in the program twice, `VisibleInUi` at +0x1faffd0, 9.0.6)
- **The interface has a documentation of its own**: `./forge cat 'documentation\ui\documentation.html'` says what every `Cco...` object offers and returns, `ui\metadata.json` the same for programs. (9.0.6)
- **What a save holds can be read.** A `.save` is an ESF file (magic `CBAB`): records with their length, so what does not matter is skipped. The campaign is the byte array of `COMPRESSED_DATA`; `COMPRESSED_DATA_INFO` has its size and the five
  bytes of LZMA's properties. Those five, the size as eight bytes and the data make an `.lzma` file, and `xz --format=lzma -dc` of Git for Windows unpacks it: another ESF of about 100 MB. Work on a copy, one save at a time. (done 2027-01-01)
- In that other ESF (`CBAB`) the lengths in the text tables are 32 bits, type 0x21 has four bytes, and of the short numbers those of two bytes (0x17, 0x1b) stand with the low byte first, those of three (0x18, 0x1c) with the high one: read the other way round 142 becomes 36,352. The gold of a faction is the first number of `FACTION_ECONOMICS` after its `history`. (done 2027-01-02)
