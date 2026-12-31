---
name: wh3-lua
description: "Campaign scripts of a WARHAMMER III mod: Lua 5.1, start and load, saved values, listeners, turns, treasury, pools, DLC checks, screens of one's own with twui layouts, multiplayer safety, speed. Use before writing or changing a script or a UI layout."
---

# Scripts

Files in `files/script/campaign/mod/<slug>.lua` load by themselves in every campaign. The language is Lua 5.1: no `goto`, no `//`, no
`\x41`. In the game `math.huge` is nil and
`string.find` looks for plain text only, with at most three arguments: a fourth can crash the game. Patterns: `string.match`, `string.find_lua`. The API: `./forge api <regex>`. How the game itself does it: `./forge grep <text> ^script`.

## The frame

```lua
local SUBCULTURE = "wh_main_sc_dwf_dwarfs"
local function key(faction, name) return "dwk_" .. faction .. "_" .. name end           -- every faction its own state

local function start()
	core:add_listener("dwk_turn", "FactionTurnStart",
		function(context) return context:faction():is_human() and context:faction():subculture() == SUBCULTURE end,
		function(context) advance(context:faction()) end, true)
end
cm:add_first_tick_callback(start)
```

- The first tick runs **at every load**, not once per campaign. What must happen once asks a saved value first.
- `cm:set_saved_value` keeps numbers, strings, booleans and tables of them. Names carry the prefix and the faction.
- State the game keeps itself (a pool's stock, a bundle) is read from the game, never remembered beside it.
- A listener without `true` at the end fires once. A name used twice makes two listeners: `remove_listener` first when it may run twice.
- Never keep a component or a faction object across callbacks: look it up again. A component used after `Destroy` crashes the game.
- `cm:callback` takes **seconds** of model time, which races through the end turn and stands still when the game does.
  `cm:real_callback` takes **milliseconds** of the clock.
- Wrap a call into the game in `pcall` only where you know what may fail and say what. A silent `pcall` hides the bug report.

## Clicks and multiplayer

A click happens on one machine. The model must change on all of them:

```lua
CampaignUI.TriggerCampaignScriptEvent(faction:command_queue_index(), "dwk:build:" .. code)          -- in the click
core:add_listener("dwk_orders", "UITrigger", function(context) return string.sub(context:trigger(), 1, 4) == "dwk:" end,
	function(context) local faction = cm:model():faction_for_command_queue_index(context:faction_cqi()) ... end, true)
```

The order checks everything again (gold, parts, place): the state may have changed since the click, and a trigger can be sent by anyone.
What belongs to one player's screen stays in a local table and is never saved.

`cm:get_local_faction()` and its siblings answer for **this machine**. In multiplayer the game refuses them with a script error unless
you pass `true`, and `true` is right for the screen only. For the model go through every human faction, the same on each machine:

```lua
for _, name in ipairs(cm:get_human_factions()) do local faction = cm:get_faction(name) ... end
```

`game.on_every_machine({ faction = A, humans = { B } }, function() ... end)` in a test plays both machines and compares them.

## A screen

- Layouts are `files/ui/<prefix>.../*.twui.xml`. Start from a small vanilla one (`./forge files 'ui.templates'`), give every element a
  new GUID, keep the states you use (`active`, `hover`, `down`, `inactive`). Each layout file is one component.
- `core:get_or_create_component(name, path, parent)` makes it or finds it. Then `SetVisible`, `MoveTo`, `SetStateText(text, "")`,
  `SetImagePath`, `SetState`. `Resize` works only after `SetCanResizeWidth(true)` and `SetCanResizeHeight(true)`.
- Clicks come as `ComponentLClickUp`, `context.string` is the component's name: prefix every name.
- A top panel needs `PropagatePriority` and `RegisterTopMost`, or clicks fall through to the map.
- The HUD is rebuilt after battles and on other occasions: a button looks for itself about once a second and comes back.
- Close the panel at `FactionTurnEnd`. Fit 1280x720. Leave a third more room for translations.

## Speed

Per second: next to nothing. Per turn: what one faction needs. Lists of thousands are built by the forge into tables or a data file,
not at runtime. Tooltips of units with long effect lists freeze the screen: keep generated units out of effect tooltips
(`ui_effect_excluded_units_and_sets`).
