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
