-- The campaign a mod's scripts run in during `forge test`: factions, treasury, mercenary pools, saved values, events, timers and the
-- screen, as far as mods here need them. The rules:
--   * what is simulated behaves like the game, its mistakes included (a component used after Destroy is an error, as it crashes there);
--   * every call is held against the game's own API documentation: count and types of the arguments;
--   * a documented call that is not simulated is recorded in game.calls and answers nil; an unknown one is an error.
-- Host functions, from LuaSim.cs: __method __find __all __mine __text __has_file __layout __load __card
local S                                       -- the state of the running game
local unpack = unpack or table.unpack

local function kind(v) local t = type(v); if t == "table" and rawget(v, "__is") then return rawget(v, "__is") end return t end
local function show(v) if type(v) == "string" then return '"' .. v .. '"' end if type(v) == "table" and rawget(v, "__is") then return rawget(v, "__is") .. " " .. tostring(rawget(v, "__name")) end return tostring(v) end

-- ---------------------------------------------------------------- objects
-- an object of the game: its methods first, then what the documentation knows, else an error
local function object(is, name, doc, methods)
	local o = { __is = is, __name = name }
	return setmetatable(o, { __index = function(_, k)
		local m = __method(o, doc, k, methods[k])
		if m then return m end
		error(is .. " '" .. tostring(name) .. "' has no method " .. tostring(k) .. "(): it is not in the game's API documentation", 2)
	end, __newindex = methods.__open and rawset or function(_, k) error("a script may not write " .. is .. "." .. tostring(k), 2) end })
end
function __record(on, name, ...) S.calls[#S.calls + 1] = { on = on, name = name, ... } return nil end
local function list(name, items) return object("list", name, "FACTION_LIST_SCRIPT_INTERFACE", { num_items = function() return #items end, is_empty = function() return #items == 0 end, item_at = function(i) if type(i) ~= "number" or i < 0 or i >= #items then error("item_at(" .. tostring(i) .. ") of a list of " .. #items .. ": it counts from 0", 3) end return items[i + 1] end }) end
local NULL = object("null", "null interface", "NULL_SCRIPT_INTERFACE", { is_null_interface = function() return true end })

-- ---------------------------------------------------------------- the model
-- a change of the model from a click runs on one player's machine only: multiplayer games go out of step
-- the same goes for a change made after asking who plays at this machine
local function model_change(what) if S.in_ui then S.desync[#S.desync + 1] = what .. " inside " .. S.in_ui elseif S.asked_local then S.desync[#S.desync + 1] = what .. " after " .. S.asked_local .. ": each machine has another local faction" end end
-- the game's own rule: in multiplayer these answer only when they are forced, else they report a script error and return false
local function local_faction(call, force) if #S.humans > 1 and not force then error(call .. "() in a multiplayer game: the game reports a script error and returns false. Use cm:get_human_factions() for the model, or pass true for the screen only", 3) end S.asked_local = "cm:" .. call .. "()" return S.factions[S.player] end

local function pool_unit(f, key) return object("mercenary_pool_unit", key, "MERCENARY_POOL_UNIT_SCRIPT_INTERFACE", {
	unit_count = function() return f.pool[key] and f.pool[key].count or 0 end, base_max_units = function() return f.pool[key].max end, current_max_units = function() return f.pool[key].max end,
	unit_record = function() return object("unit_record", key, "MAIN_UNITS_RECORD_SCRIPT_INTERFACE", { key = function() return key end, is_null_interface = function() return false end }) end, is_null_interface = function() return false end }) end
local function new_faction(o)
	local rec = __find("factions", o.name); if not rec then error("game.start: no faction '" .. tostring(o.name) .. "' in the factions table", 4) end
	local f = { name = o.name, subculture = rec.subculture, culture = (__find("cultures_subcultures", rec.subculture) or {}).culture, human = o.human or false, treasury = o.treasury or 10000, pool = {}, order = {}, bundles = {}, dlc = {}, cqi = o.cqi, dead = o.dead or false }
	for _, d in ipairs(o.dlc or {}) do f.dlc[d] = true end
	f.face = object("faction", o.name, "FACTION_SCRIPT_INTERFACE", {
		name = function() return f.name end, subculture = function() return f.subculture end, culture = function() return f.culture end, is_human = function() return f.human end, is_dead = function() return f.dead end, is_null_interface = function() return false end,
		treasury = function() return f.treasury end, command_queue_index = function() return f.cqi end, is_factions_turn = function() return S.whose == f.name end, has_effect_bundle = function(k) return f.bundles[k] ~= nil end, model = function() return S.model end,
		is_quest_battle_faction = function() return false end, is_rebel = function() return false end,
		mercenary_pool = function() return object("mercenary_pool", f.name, "MERCENARY_POOL_SCRIPT_INTERFACE", { mercenary_pool_units = function() local u = {} for _, k in ipairs(f.order) do u[#u + 1] = pool_unit(f, k) end return list("mercenary_pool_units", u) end, is_null_interface = function() return false end }) end })
	return f
end
local function need(key, what) local f = S.factions[key]; if not f then error(what .. ": no faction '" .. tostring(key) .. "' in this game", 4) end return f end
local function by_cqi(cqi, what) for _, f in pairs(S.factions) do if f.cqi == cqi then return f end end error(what .. ": no faction with the command queue index " .. tostring(cqi), 4) end

local function savable(v, path, seen)
	local t = type(v); if t == "number" or t == "string" or t == "boolean" then return v end
	if t ~= "table" or rawget(v, "__is") then error("saved value " .. path .. " is " .. show(v) .. ": a save keeps only numbers, strings, booleans and tables of them", 4) end
	seen = seen or {}; if seen[v] then error("saved value " .. path .. " holds itself", 4) end seen[v] = true; local c = {}
	for k, x in pairs(v) do if type(k) ~= "string" and type(k) ~= "number" then error("saved value " .. path .. " has a key that is " .. show(k), 4) end c[k] = savable(x, path .. "." .. tostring(k), seen) end seen[v] = nil; return c
end
local function timer(set, fn, delay, name, again) if type(fn) ~= "function" then error("a callback must be a function, got " .. show(fn), 4) end set[#set + 1] = { fn = fn, at = S.time + delay, every = again and delay or nil, name = name } end
local function drop(set, name) for i = #set, 1, -1 do if set[i].name == name then table.remove(set, i) end end end

local function make_cm()
	return object("cm", "cm", "cm", { __open = true,
		get_saved_value = function(k) return S.saved[k] end, set_saved_value = function(k, v) model_change("set_saved_value(" .. k .. ")") if v == nil then S.saved[k] = nil else S.saved[k] = savable(v, k) end end,
		get_faction = function(k) local f = S.factions[k]; return f and f.face or false end, get_human_factions = function() local h = {} for _, k in ipairs(S.turn_order) do if S.factions[k].human then h[#h + 1] = k end end return h end,
		get_local_faction_name = function(force) return local_faction("get_local_faction_name", force).name end, get_local_faction = function(force) return local_faction("get_local_faction", force).face end, get_local_faction_culture = function(force) return local_faction("get_local_faction_culture", force).culture end, get_local_faction_subculture = function(force) return local_faction("get_local_faction_subculture", force).subculture end, is_multiplayer = function() return #S.humans > 1 end,
		model = function() return S.model end, turn_number = function() return S.turn end, whose_turn_is_it = function() return S.whose end, is_new_game = function() return S.new_game end, get_campaign_name = function() return S.campaign end, is_dlc_flag_enabled = function(d, k) if k == nil then return need(S.player, "is_dlc_flag_enabled").dlc[d] or false end return need(k, "is_dlc_flag_enabled").dlc[d] or false end,
		treasury_mod = function(k, n) model_change("treasury_mod") local f = need(k, "treasury_mod") f.treasury = f.treasury + n end,
		apply_effect_bundle = function(b, k, t) model_change("apply_effect_bundle") if not __find("effect_bundles", b) then error("apply_effect_bundle: no effect bundle '" .. b .. "'", 4) end need(k, "apply_effect_bundle").bundles[b] = t end, remove_effect_bundle = function(b, k) model_change("remove_effect_bundle") need(k, "remove_effect_bundle").bundles[b] = nil end,
		add_unit_to_faction_mercenary_pool = function(face, unit, source, count, chance, max, per_turn, _, _, _, _, group) model_change("add_unit_to_faction_mercenary_pool") local f = need(rawget(face, "__name"), "add_unit_to_faction_mercenary_pool")
			if not __find("main_units", unit) then error("add_unit_to_faction_mercenary_pool: no unit '" .. unit .. "' in main_units", 4) end if not __find("recruitment_sources", source) then error("add_unit_to_faction_mercenary_pool: no recruitment source '" .. source .. "'", 4) end if not __find("mercenary_unit_groups", group) then error("add_unit_to_faction_mercenary_pool: no mercenary unit group '" .. group .. "'", 4) end
			if f.pool[unit] then return end f.pool[unit] = { count = math.min(count, max), max = max, source = source, chance = chance, per_turn = per_turn } f.order[#f.order + 1] = unit end,   -- an entry once made never changes: a second call does nothing
		add_units_to_faction_mercenary_pool = function(cqi, unit, n) model_change("add_units_to_faction_mercenary_pool") local f = by_cqi(cqi, "add_units_to_faction_mercenary_pool") local p = f.pool[unit] if not p then error("add_units_to_faction_mercenary_pool: '" .. unit .. "' is not in the pool of " .. f.name .. " yet", 4) end p.count = math.min(p.count + n, p.max) end,
		add_first_tick_callback = function(fn) S.first_tick[#S.first_tick + 1] = fn end, add_first_tick_callback_new = function(fn) if S.new_game then S.first_tick[#S.first_tick + 1] = fn end end, add_pre_first_tick_callback = function(fn) table.insert(S.first_tick, 1, fn) end, add_post_first_tick_callback = function(fn) S.first_tick[#S.first_tick + 1] = fn end,
		callback = function(fn, t, name) timer(S.timers, fn, t, name) end, repeat_callback = function(fn, t, name) timer(S.timers, fn, t, name, true) end, remove_callback = function(name) drop(S.timers, name) end,
		real_callback = function(fn, ms, name) timer(S.timers, fn, ms / 1000, name) end, repeat_real_callback = function(fn, ms, name) timer(S.timers, fn, ms / 1000, name, true) end, remove_real_callback = function(name) drop(S.timers, name) end,
		random_number = function(max, min) max, min = max or 100, min or 1; S.seed = (S.seed * 16807) % 2147483647 return min + S.seed % (max - min + 1) end,
		get_campaign_ui_manager = function() return object("campaign_ui_manager", "cuim", "cuim", {}) end })
end

-- ---------------------------------------------------------------- events
local function safely(what, fn, ...) S.asked_local = nil; local ok, e = pcall(fn, ...) if not ok then S.errors[#S.errors + 1] = what .. ": " .. tostring(e) error(what .. ": " .. tostring(e), 0) end return e end
local function fire(event, context)
	local snapshot = {} for i, l in ipairs(S.listeners) do snapshot[i] = l end
	for _, l in ipairs(snapshot) do if l.event == event and not l.gone then
		local hit = l.test == true or safely("listener '" .. l.name .. "' (" .. event .. "), its condition", l.test, context)
		if hit then if not l.keep then l.gone = true for i, x in ipairs(S.listeners) do if x == l then table.remove(S.listeners, i) break end end end safely("listener '" .. l.name .. "' (" .. event .. ")", l.fn, context) end
	end end
end
-- a context: its fields are methods, as in the game; .string is the plain field UI events carry
local function context(fields) return setmetatable({}, { __index = function(_, k) if k == "string" then return fields.string end local v = fields[k] if v == nil then error("this event's context has no " .. tostring(k) .. "()", 2) end return function() return v end end }) end

-- ---------------------------------------------------------------- the screen
local function component(id, layout, parent)
	local info = layout and __layout(layout); if layout and not info then error("no layout file " .. layout, 4) end
	local c = { id = id, kids = {}, x = 0, y = 0, w = info and info.w or 100, h = info and info.h or 100, visible = true, state = info and info.default or "active", states = info and info.states, text = "", tip = "", images = {}, parent = parent, props = {}, layout = layout, resize_w = false, resize_h = false }
	S.next_address = S.next_address + 1; c.address = S.next_address
	local M = {
		Id = function() return c.id end, Address = function() return c.address end, Visible = function(all) if all then local p = c while p do if not p.visible then return false end p = p.parent end end return c.visible end, SetVisible = function(v) c.visible = v end,
		Parent = function() return c.parent and c.parent.address end, ChildCount = function() return #c.kids end, Find = function(k) if type(k) == "number" then return c.kids[k + 1] and c.kids[k + 1].address end for _, x in ipairs(c.kids) do if x.id == k then return x.address end end return nil end,
		MoveTo = function(x, y) c.x, c.y = x, y end, Position = function() return c.x, c.y end, Dimensions = function() return c.w, c.h end, Width = function() return c.w end, Height = function() return c.h end, Bounds = function() return c.w, c.h end, SetCanResizeWidth = function(v) c.resize_w = v end, SetCanResizeHeight = function(v) c.resize_h = v end,
		Resize = function(w, h) if not c.root and (w ~= c.w and not c.resize_w or h ~= c.h and not c.resize_h) then S.warnings[#S.warnings + 1] = "Resize of '" .. c.id .. "' does nothing: call SetCanResizeWidth and SetCanResizeHeight first" return end c.w, c.h = w, h end,
		SetState = function(s) if c.states and not c.states[s] then local n = {} for k in pairs(c.states) do n[#n + 1] = k end table.sort(n) error("component '" .. c.id .. "' has no state '" .. s .. "'. It has: " .. table.concat(n, " "), 4) end c.state = s end, CurrentState = function() return c.state end,
		SetStateText = function(t) c.text = t end, GetStateText = function() return c.text, "" end, SetTooltipText = function(t) c.tip = t end, GetTooltipText = function() return c.tip, "" end, SetImagePath = function(p, i) if not __has_file(p) then error("SetImagePath: no picture " .. p, 4) end c.images[(i or 0) + 1] = p end, GetImagePath = function(i) return c.images[(i or 0) + 1] end,
		SetProperty = function(k, v) c.props[k] = v end, GetProperty = function(k) return c.props[k] or "" end, SetInteractive = function(v) c.interactive = v end, IsInteractive = function() return c.interactive ~= false end, SetDisabled = function(v) c.disabled = v end,
		Adopt = function(a) local k = S.by_address[a] if not k then error("Adopt: no component with that address", 4) end if k.parent then for i, x in ipairs(k.parent.kids) do if x == k then table.remove(k.parent.kids, i) break end end end k.parent = c c.kids[#c.kids + 1] = k end,
		Divorce = function(a) for i, x in ipairs(c.kids) do if x.address == a then table.remove(c.kids, i) S.root.kids[#S.root.kids + 1] = x x.parent = S.root return end end end, DestroyChildren = function() while #c.kids > 0 do c.kids[#c.kids].kill() end end, Destroy = function() c.kill() end,
		SimulateLClick = function() S.click(c) end }
	function c.kill() while #c.kids > 0 do c.kids[#c.kids].kill() end c.dead = true S.by_address[c.address] = nil if c.parent then for i, x in ipairs(c.parent.kids) do if x == c then table.remove(c.parent.kids, i) break end end end end
	local face = object("uicomponent", id, "uicomponent", M); local mt = getmetatable(face); local index = mt.__index
	mt.__index = function(t, k) if c.dead and k ~= "__is" then error("component '" .. c.id .. "' is used after Destroy: the game crashes here", 2) end return index(t, k) end
	c.face = face; S.by_address[c.address] = c; if parent then parent.kids[#parent.kids + 1] = c end return c
end
local function comp(face, what) if type(face) ~= "table" or rawget(face, "__is") ~= "uicomponent" then error(what .. ": a uicomponent is needed, got " .. show(face), 3) end for _, c in pairs(S.by_address) do if c.face == face then return c end end error(what .. ": this component is destroyed", 3) end
local function find_in(c, id) for _, k in ipairs(c.kids) do if k.id == id then return k end local r = find_in(k, id) if r then return r end end end
local function find_component(parent, ...)
	local names = { ... } local c if type(parent) == "string" then table.insert(names, 1, parent) c = S.root else c = comp(parent, "find_uicomponent") end
	for _, n in ipairs(names) do c = find_in(c, n) if not c then return false end end return c.face
end
local function make_core()
	return object("core", "core", "core", { __open = true,
		add_listener = function(name, event, test, fn, keep) if type(test) ~= "function" and test ~= true then error("add_listener '" .. tostring(name) .. "': the condition is a function or true, got " .. show(test), 4) end if type(fn) ~= "function" then error("add_listener '" .. tostring(name) .. "': no callback function", 4) end S.listeners[#S.listeners + 1] = { name = name, event = event, test = test, fn = fn, keep = keep } end,
		remove_listener = function(name) for i = #S.listeners, 1, -1 do if S.listeners[i].name == name then S.listeners[i].gone = true table.remove(S.listeners, i) end end end,
		trigger_event = function(event, ...) fire(event, ...) end, trigger_custom_event = function(event, fields) fire(event, context(fields)) end,
		get_ui_root = function() return S.root.face end, is_ui_created = function() return true end, get_screen_resolution = function() return S.root.w, S.root.h end, is_campaign = function() return true end, is_battle = function() return false end, is_mod_loaded = function() return false end,
		get_or_create_component = function(name, path, parent) local p = parent and comp(parent, "get_or_create_component") or S.root for _, k in ipairs(p.kids) do if k.id == name then return k.face end end return component(name, path, p).face end })
end

-- ---------------------------------------------------------------- what a script finds in the global table
local function globals()
	local g = {}
	for _, k in ipairs({ "assert", "error", "ipairs", "next", "pairs", "pcall", "print", "rawequal", "rawget", "rawset", "select", "setmetatable", "getmetatable", "tonumber", "tostring", "type", "xpcall", "coroutine", "math", "string", "table", "os" }) do g[k] = _G[k] end
	g.unpack = unpack; g._G = g; g.loadstring = function(s) return __load("loadstring", s, g) end
	g.cm = make_cm(); g.core = make_core(); g.out = setmetatable({}, { __call = function(_, t) S.log[#S.log + 1] = tostring(t) end, __index = function() return function(t) S.log[#S.log + 1] = tostring(t) end end }); g.ModLog = g.out
	g.script_error = function(t) error("script_error: " .. tostring(t), 2) end
	g.find_uicomponent = find_component; g.UIComponent = function(a) local c = S.by_address[a] if not c then error("UIComponent: no component at this address", 2) end return c.face end; g.is_uicomponent = function(v) return kind(v) == "uicomponent" end
	for _, t in ipairs({ "string", "number", "boolean", "function", "table", "nil" }) do g["is_" .. t] = function(v) return type(v) == t end end
	g.common = { get_localised_string = function(k) return __text(k) or "" end, get_context_value = function() return nil end, call_context_command = function() end }; g.effect = g.common
	g.CampaignUI = { TriggerCampaignScriptEvent = function(cqi, text) if type(cqi) ~= "number" or type(text) ~= "string" then error("TriggerCampaignScriptEvent(number faction cqi, string event), got " .. show(cqi) .. ", " .. show(text), 2) end S.queue[#S.queue + 1] = { cqi = cqi, text = text } end }
	return g
end

-- ---------------------------------------------------------------- running the game
local function boot()
	S.listeners, S.timers, S.first_tick, S.by_address, S.next_address, S.queue, S.in_ui = {}, {}, {}, {}, 1000, {}, nil
	S.root = component("root", nil, nil); S.root.root = true; S.root.w, S.root.h = S.screen[1], S.screen[2]
	for _, path in ipairs(S.ui) do local c = S.root for part in string.gmatch(path, "[^/]+") do local k for _, x in ipairs(c.kids) do if x.id == part then k = x end end c = k or component(part, nil, c) end end
	S.globals = globals()
	for _, f in ipairs(__scripts()) do safely(f.name, __load(f.name, f.code, S.globals)) end
	local t = S.first_tick; S.first_tick = {}; for _, fn in ipairs(t) do safely("first tick", fn) end game.settle()
	-- a new campaign opens with a round and a turn of its own: the game's scripts wait for both with turn_number() == 1. A loaded one goes on in the middle of a turn
	if S.new_game then fire("WorldStartRound", context({ world = S.model:world() })) fire("FactionTurnStart", context({ faction = S.factions[S.player].face })) game.settle() end
end
S = nil; game = { calls = {} }; local click
--- game.start{ faction = "wh_main_dwf_dwarfs", treasury = 50000, turn = 1, dlc = {"..."}, others = {"..."}, humans = {"..."}, new_game = true }
function game.start(o)
	o = o or {}; S = { calls = {}, desync = {}, warnings = {}, errors = {}, log = {}, saved = {}, factions = {}, turn_order = {}, turn = o.turn or 1, time = 0, seed = o.seed or 42, player = o.faction or "wh_main_dwf_dwarfs", new_game = o.new_game ~= false, campaign = o.campaign or "wh3_main_combi", screen = o.screen or { 1920, 1080 }, ui = o.ui or { "hud_campaign/faction_buttons_docker/button_group_management", "hud_campaign/resources_bar_holder/resources_bar" } }
	local function add(name, human) if S.factions[name] then return end S.factions[name] = new_faction({ name = name, human = human, treasury = human and o.treasury, dlc = human and o.dlc, cqi = 10 + #S.turn_order }); S.turn_order[#S.turn_order + 1] = name end
	S.humans = {}; local seats = o.order or { S.player, unpack(o.humans or {}) }   -- every machine numbers the factions in the same order
	for _, k in ipairs(seats) do if not S.factions[k] then S.humans[#S.humans + 1] = k add(k, true) end end; for _, k in ipairs(o.others or { "wh_main_emp_empire", "wh2_main_skv_clan_skryre" }) do add(k, false) end
	S.whose = S.player; S.model = object("model", "model", "MODEL_SCRIPT_INTERFACE", { turn_number = function() return S.turn end, is_multiplayer = function() return S.globals.cm:is_multiplayer() end, faction_for_command_queue_index = function(cqi) return by_cqi(cqi, "faction_for_command_queue_index").face end, is_player_turn = function() return S.factions[S.whose].human end,
		world = function() return object("world", "world", "WORLD_SCRIPT_INTERFACE", { faction_list = function() local l = {} for _, k in ipairs(S.turn_order) do l[#l + 1] = S.factions[k].face end return list("faction_list", l) end, faction_by_key = function(k) return S.factions[k] and S.factions[k].face or NULL end, whose_turn_is_it = function() return S.factions[S.whose].face end }) end })
	game.calls, game.warnings, game.desync, game.log = S.calls, S.warnings, S.desync, S.log; S.click = click; boot()
end
-- orders go through the command queue: they reach the model after the click that sent them
function game.settle() local n = 0 while #S.queue > 0 do n = n + 1 if n > 100 then error("the script keeps sending itself orders") end local q = table.remove(S.queue, 1) fire("UITrigger", context({ faction_cqi = q.cqi, trigger = q.text })) end end
function game.wait(seconds) local stop = S.time + seconds while true do local due for _, t in ipairs(S.timers) do if t.at <= stop and (not due or t.at < due.at) then due = t end end if not due then break end S.time = due.at if due.every then due.at = due.at + math.max(due.every, 0.01) else for i, t in ipairs(S.timers) do if t == due then table.remove(S.timers, i) break end end end safely("callback '" .. tostring(due.name) .. "'", due.fn) game.settle() end S.time = stop end
function game.click(id)
	local c = find_in(S.root, id) if not c then error("click: no component '" .. id .. "' on screen", 2) end local p = c while p do if not p.visible then error("click: '" .. id .. "' is hidden", 2) end p = p.parent end if c.disabled or c.state == "inactive" then error("click: '" .. id .. "' is inactive", 2) end S.click(c) end
function click(c) S.in_ui = "a click on " .. c.id; local ok, e = pcall(fire, "ComponentLClickUp", context({ string = c.id, component = c.address })) S.in_ui = nil if not ok then error(e, 0) end game.settle() end
function game.end_turn(n) for _ = 1, n or 1 do for _, k in ipairs(S.turn_order) do if S.whose == k then fire("FactionTurnEnd", context({ faction = S.factions[k].face })) game.settle() end if k ~= S.player then S.whose = k fire("FactionTurnStart", context({ faction = S.factions[k].face })) game.settle() fire("FactionTurnEnd", context({ faction = S.factions[k].face })) game.settle() end end
	S.turn = S.turn + 1 S.new_game = false S.whose = S.player fire("WorldStartRound", context({ world = S.model:world() })) fire("FactionTurnStart", context({ faction = S.factions[S.player].face })) game.settle() game.wait(2) end end
function game.save_and_load() S.new_game = false local keep = {} for k, v in pairs(S.saved) do keep[k] = savable(v, k) end S.saved = keep; boot() end
--- Plays the same on the machine of every human player and compares what the save would hold: game.on_every_machine({ faction = A, humans = { B } }, function() ... end)
function game.on_every_machine(o, fn)
	local all, first = { o.faction or "wh_main_dwf_dwarfs" }; for _, k in ipairs(o.humans or {}) do all[#all + 1] = k end; if #all < 2 then error("on_every_machine needs humans = { a second faction }", 2) end
	local function flat(v, path, out) if type(v) == "table" then for k, x in pairs(v) do flat(x, path .. "." .. tostring(k), out) end else out[path] = v end end
	for _, who in ipairs(all) do
		local mine = {}; for k, v in pairs(o) do mine[k] = v end; mine.faction = who; mine.humans = {}; for _, k in ipairs(all) do if k ~= who then mine.humans[#mine.humans + 1] = k end end; mine.order = all
		game.start(mine); fn(who); local now = {}; flat(S.saved, "saved", now); for k, f in pairs(S.factions) do now[k .. " treasury"] = f.treasury; flat(f.pool, k .. " pool", now); flat(f.bundles, k .. " bundle", now) end
		if not first then first = now else for _, pair in ipairs({ { first, now }, { now, first } }) do for k, v in pairs(pair[1]) do if pair[2][k] ~= v then __expected() error("expect: out of step: " .. k .. " is " .. tostring(first[k]) .. " on the machine of " .. all[1] .. " and " .. tostring(now[k]) .. " on that of " .. who, 0) end end end end
	end
	__expected()
end
function game.event(name, fields) fire(name, context(fields or {})) game.settle() end
function game.faction(k) return S.factions[k or S.player] end
function game.treasury(k) return S.factions[k or S.player].treasury end
function game.pool(k) local r = {} for u, p in pairs(S.factions[k or S.player].pool) do r[u] = p.count end return r end
function game.hire(unit, k) local f = S.factions[k or S.player] local p = f.pool[unit] if not p or p.count < 1 then error("hire: no '" .. unit .. "' waits in the pool", 2) end p.count = p.count - 1 fire("UnitTrained", context({ unit = object("unit", unit, "UNIT_SCRIPT_INTERFACE", { unit_key = function() return unit end, faction = function() return f.face end, is_null_interface = function() return false end }) })) game.settle() end
function game.saved(k) return S.saved[k] end
function game.turn() return S.turn end
function game.play(k) S.player = k end                     -- another faction is played on this screen
function game.eval(code) return __load("test", code, S.globals)() end
ui = {}
local function on_screen(id) local c = find_in(S.root, id) return c end
function ui.exists(id) return on_screen(id) ~= nil end
function ui.visible(id) local c = on_screen(id) while c do if not c.visible then return false end if c.root then return true end c = c.parent end return false end
function ui.text(id) local c = on_screen(id) if not c then error("ui.text: no component '" .. id .. "'", 2) end return c.text end
function ui.tooltip(id) return on_screen(id).tip end
function ui.state(id) local c = on_screen(id) if not c then error("ui.state: no component '" .. id .. "'", 2) end return c.state end
function ui.image(id, i) return on_screen(id).images[(i or 0) + 1] end
function ui.box(id) local c = on_screen(id) return c.x, c.y, c.w, c.h end
function ui.children(id) local r = {} for _, k in ipairs((id and on_screen(id) or S.root).kids) do r[#r + 1] = k.id end return r end
function ui.rebuild() for i = #S.root.kids, 1, -1 do S.root.kids[i].kill() end for _, path in ipairs(S.ui) do local c = S.root for part in string.gmatch(path, "[^/]+") do local k for _, x in ipairs(c.kids) do if x.id == part then k = x end end c = k or component(part, nil, c) end end end   -- the game does this after a battle

-- ---------------------------------------------------------------- the tables, for tests of the data
db = { get = function(t, k) return __find(t, k) or error("no row '" .. tostring(k) .. "' in " .. t, 2) end, find = __find, rows = __all, mine = __mine, text = __text }
pack = { has = __has_file }
card = function(unit) return __card(unit) end

-- ---------------------------------------------------------------- the tests
tests = {}
function test(name, fn) tests[#tests + 1] = { name = name, fn = fn } end
local EXPECT = "expect: "
local function fail(msg) error(EXPECT .. msg, 0) end
local expected = 0; function __expected() expected = expected + 1 end
function ok(v, what) expected = expected + 1 if not v then fail((what or "expected something true") .. ", got " .. show(v)) end return v end
function eq(got, want, what) expected = expected + 1 if got ~= want then fail((what and what .. ": " or "") .. "expected " .. show(want) .. ", got " .. show(got)) end end
function near(got, want, by, what) expected = expected + 1 if type(got) ~= "number" or math.abs(got - want) > by then fail((what and what .. ": " or "") .. "expected " .. want .. " +-" .. by .. ", got " .. show(got)) end end
function has(text, part, what) expected = expected + 1 if type(text) ~= "string" or not string.find(text, part, 1, true) then fail((what and what .. ": " or "") .. "expected " .. show(text) .. " to hold " .. show(part)) end end
function fails(fn, part) expected = expected + 1 local good, e = pcall(fn) if good then fail("expected an error" .. (part and " with " .. show(part) or "")) end if part then has(tostring(e), part) end end
function __run(i)
	local t = tests[i]; S = nil; expected = 0
	local good, e = pcall(function() game.start(__defaults) t.fn() end)
	return good, (not good) and tostring(e) or "", S and S.desync or {}, S and S.warnings or {}, expected
end
