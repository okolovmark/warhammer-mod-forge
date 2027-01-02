-- The campaign a mod's scripts run in during `forge test`: factions, treasury, mercenary pools, saved values, events, timers and the
-- screen, as far as mods here need them. The rules:
--   * what is simulated behaves like the game, its mistakes included (a component used after Destroy is an error, as it crashes there);
--   * every call is held against the game's own API documentation: count and types of the arguments;
--   * a documented call that is not simulated is recorded in game.calls and answers nil; an unknown one is an error.
-- Host functions, from LuaSim.cs: __method __find __all __mine __text __has_file __layout __measure __load __card
local S                                       -- the state of the running game
local fire, context                           -- announces an event to the listeners, with what they can ask of it
local unpack = unpack or table.unpack
-- the game replaced string.find, sub and len with its own, which know Russian letters; Lua's are string.find_lua, sub_lua and len_lua there. Its find looks for plain text and takes three arguments
string.find_lua, string.sub_lua, string.len_lua = string.find, string.sub, string.len
string.find = function(...) local s, text, from = ...
	if select("#", ...) > 3 then error("string.find takes three arguments in the game, a fourth can crash it: string.find_lua is Lua's own", 2) end
	if type(text) == "string" and (string.match(text, "^%^.") or string.match(text, "%%%a")) then error("string.find takes no patterns in the game, it looks for '" .. text .. "' as plain text: use string.match, string.sub or string.find_lua", 2) end
	return string.find_lua(s, text, from or 1, true) end
string.starts_with = function(s, with) return string.sub(s, 1, #with) == with end
string.ends_with = function(s, with) return string.sub(s, -#with) == with end
-- the game's own too (lib_lua_extensions.lua): a copy of a table with all the tables in it
table.copy = function(t, seen) seen = seen or {} local c = {} seen[t] = c for k, v in pairs(t) do c[k] = type(v) == "table" and (seen[v] or table.copy(v, seen)) or v end return c end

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

local hired_unit
local function pool_unit(f, key) return object("mercenary_pool_unit", key, "MERCENARY_POOL_UNIT_SCRIPT_INTERFACE", {
	unit_count = function() return f.pool[key] and f.pool[key].count or 0 end, base_max_units = function() return f.pool[key].max end, current_max_units = function() return f.pool[key].max end,
	unit_record = function() return object("unit_record", key, "MAIN_UNIT_RECORD_SCRIPT_INTERFACE", { key = function() return key end, is_null_interface = function() return false end }) end, is_null_interface = function() return false end }) end
local function upgrade(key) return object("unit_purchasable_effect", key, "UNIT_PURCHASABLE_EFFECT_SCRIPT_INTERFACE", { record_key = function() return key end, is_null_interface = function() return false end }) end
-- u: { key, rank, hp, upgrades }, as it stands in f.army. One that was taken out of its army is gone, and whoever kept it has nothing in hand
function hired_unit(f, u)
	local function alive(answer) return function() if u.gone then error("the unit '" .. u.key .. "' is used after it was removed from its army", 3) end return answer() end end
	if not u.cqi then S.unit_cqi = (S.unit_cqi or 1000) + 1 u.cqi = S.unit_cqi end
	local o = object("unit", u.key, "UNIT_SCRIPT_INTERFACE", { unit_key = alive(function() return u.key end), command_queue_index = alive(function() return u.cqi end), has_unit_commander = alive(function() return u == f.general end), faction = alive(function() return f.face end), experience_level = alive(function() return u.rank end), percentage_proportion_of_full_strength = alive(function() return u.hp end),
		-- upgrades of this one unit: what the tables offer its key, and what was bought for it
		get_unit_purchasable_effects = alive(function() local l = {} for _, r in ipairs(__all("unit_purchasable_effect_sets", "unit", u.key)) do l[#l + 1] = upgrade(r.purchasable_effect) end return list("unit_purchasable_effect_list", l) end),
		get_unit_purchased_effects = alive(function() local l = {} for _, k in ipairs(u.upgrades) do l[#l + 1] = upgrade(k) end return list("unit_purchasable_effect_list", l) end),
		can_purchase_effect = function(_, effect) local k = rawget(effect, "__name") for _, had in ipairs(u.upgrades) do if had == k then return false end end return true end, is_null_interface = function() return false end })
	S.made[o] = u return o end
local function recruit(key) return { key = key, rank = 0, hp = 100, upgrades = {} } end
-- an army with its general holds 20 units
local ROOM = 19
-- One character. c: { cqi, agent, rank, skills = { [key] = points }, awaiting, points, lent }, as game.character made it; a general of an army that no test has named is nobody in particular
local function person(f, c) return object("character", c.cqi, "CHARACTER_SCRIPT_INTERFACE", { cqi = function() return c.cqi end, command_queue_index = function() return c.cqi end, faction = function() return f.face end, is_loaned = function() return c.lent or false end, is_null_interface = function() return false end,
	rank = function() return c.rank or 1 end, character_subtype_key = function() return c.agent or "general" end, character_subtype = function(k) return c.agent == k end, has_skill = function(k) return (c.skills or {})[k] ~= nil end,
	character_details = function() return object("character_details", c.cqi, "CHARACTER_DETAILS_SCRIPT_INTERFACE", { has_skill = function(k) return (c.skills or {})[k] ~= nil end, is_skill_awaiting_commit = function(k) return (c.awaiting or {})[k] ~= nil end, character_subtype_key = function() return c.agent or "general" end, is_null_interface = function() return false end }) end }) end
-- What a faction pays each turn for the units of its armies, each with the share of its own upgrades. A garrison costs nothing, and who pays for an army on loan nobody has seen: it is left out
local function upkeep_of(f) local sum = 0 for _, units in ipairs({ f.army, unpack(f.more) }) do for _, u in ipairs(units) do sum = sum + math.floor(__find("main_units", u.key).upkeep_cost * (1 + game.modifier(u.key, "upkeep_mod", f.name, u.upgrades) / 100) + 0.5) end end return sum end
-- What a faction earns is for a test to say: game.faction(k).income, before the upkeep of its armies. Without it nobody counts money: nothing comes in, nothing goes out, and the treasury stands still
local function net_income_of(f) return f.income and f.income - upkeep_of(f) or 0 end
local function new_faction(o)
	local rec = __find("factions", o.name); if not rec then error("game.start: no faction '" .. tostring(o.name) .. "' in the factions table", 4) end
	local f = { name = o.name, subculture = rec.subculture, culture = (__find("cultures_subcultures", rec.subculture) or {}).culture, human = o.human or false, treasury = o.treasury or 10000, pool = {}, order = {}, bundles = {}, custom = {}, resources = {}, locked = {}, army = {}, guards = {}, lost = {}, lent = {}, queue = {}, buildings = {}, camp = {}, general = recruit("general"), more = {}, people = {}, missions = {}, rituals = {}, ancillaries = {}, lords = {}, dlc = {}, cqi = o.cqi, dead = o.dead or false }
	for _, d in ipairs(o.dlc or {}) do f.dlc[d] = true end for k, v in pairs(o.resources or {}) do if not __find("pooled_resources", k) then error("game.start: no pooled resource '" .. k .. "'", 4) end f.resources[k] = v end
	f.face = object("faction", o.name, "FACTION_SCRIPT_INTERFACE", {
		name = function() return f.name end, subculture = function() return f.subculture end, culture = function() return f.culture end, is_human = function() return f.human end, is_dead = function() return f.dead end, is_null_interface = function() return false end,
		treasury = function() return f.treasury end, income = function() return f.income or 0 end, upkeep = function() return f.income and upkeep_of(f) or 0 end, net_income = function() return net_income_of(f) end, command_queue_index = function() return f.cqi end, is_factions_turn = function() return S.whose == f.name end, has_effect_bundle = function(k) return f.bundles[k] ~= nil end, model = function() return S.model end,
		is_quest_battle_faction = function() return rec.is_quest_faction end, is_rebel = function() return rec.is_rebel end,
		-- those made with game.character. The generals of the armies are nobody in particular here, and not in the list
		character_list = function() local l = {} for i, c in ipairs(f.people) do l[i] = person(f, c) end return list("character_list", l) end,
		pooled_resource_manager = function() return object("pooled_resource_manager", f.name, "POOLED_RESOURCE_MANAGER_SCRIPT_INTERFACE", { is_null_interface = function() return false end, owning_faction = function() return f.face end,
			resource = function(k) if not __find("pooled_resources", k) then return NULL end return object("pooled_resource", k, "POOLED_RESOURCE_SCRIPT_INTERFACE", { key = function() return k end, value = function() return f.resources[k] or 0 end, is_null_interface = function() return false end }) end }) end,
		-- game.build(key): each building in a region of its own. What a camp or Malakai's ship has built stands with the army instead
		region_list = function() local l = {} for i, key in ipairs(f.buildings) do local slot = object("slot", "slot " .. i, "SLOT_SCRIPT_INTERFACE", { has_building = function() return true end, building = function() return object("building", key, "BUILDING_SCRIPT_INTERFACE", { name = function() return key end, is_null_interface = function() return false end }) end, is_null_interface = function() return false end })
			l[i] = object("region", "region " .. i, "REGION_SCRIPT_INTERFACE", { name = function() return "region " .. i end, building_exists = function(k) return k == key end, slot_list = function() return list("slot_list", { slot }) end, owning_faction = function() return f.face end, is_null_interface = function() return false end,
				settlement = function() return object("settlement", "settlement " .. i, "SETTLEMENT_SCRIPT_INTERFACE", { slot_list = function() return list("slot_list", { slot }) end, is_null_interface = function() return false end }) end }) end return list("region_list", l) end,
		-- the army, and a garrison beside it: a force list holds both
		military_force_list = function(no_garrison) local function force(units, citizens, headless, lent, nth) return object("military_force", f.name, "MILITARY_FORCE_SCRIPT_INTERFACE", { faction = function() return f.face end, is_armed_citizenry = function() return citizens end, is_null_interface = function() return false end,
			horde_details = function() if citizens or #f.camp == 0 then return NULL end return object("horde_details", f.name, "HORDE_DETAILS_SCRIPT_INTERFACE", { is_null_interface = function() return false end, slot_list = function() local l = {} for i, key in ipairs(f.camp) do l[i] = object("military_force_slot", "camp slot " .. i, "MILITARY_FORCE_SLOT_SCRIPT_INTERFACE", { has_building = function() return true end, building = function() return key end, is_null_interface = function() return false end }) end return list("military_force_slot_list", l) end }) end,
			-- what is ordered for the army in ordinary recruitment and has not come yet: game.queue
			recruitment_item_count = function() return units == f.army and #f.queue or 0 end,
			-- the general's own unit stands first, as its card does on the screen
			unit_list = function() local l = {} if not citizens and not headless and not lent then l[1] = hired_unit(f, units.general or f.general) end for _, u in ipairs(units) do l[#l + 1] = hired_unit(f, u) end return list("unit_list", l) end,
			-- in a town or out in the field: game.besiege. A garrison is always in its town
			has_garrison_residence = function() return citizens or units.besieged ~= nil end, garrison_residence = function() if not citizens and units.besieged == nil then return NULL end return object("garrison_residence", f.name, "GARRISON_RESIDENCE_SCRIPT_INTERFACE", { faction = function() return f.face end, is_under_siege = function() return units.besieged == true end, is_null_interface = function() return false end }) end,
			-- a garrison has its commander too
			has_general = function() return not headless end, general_character = function() if headless then return NULL end return person(f, { cqi = f.cqi * 100 + (citizens and 1 or lent and 3 or nth and 10 + nth or 2), lent = lent }) end }) end
			local l = {} if not no_garrison then l[1] = force(f.guards, true) end l[#l + 1] = force(f.army, false) if not no_garrison and #f.lost > 0 then l[#l + 1] = force(f.lost, false, true) end if #f.lent > 0 then l[#l + 1] = force(f.lent, false, false, true) end for i, units in ipairs(f.more) do l[#l + 1] = force(units, false, false, false, i) end return list("military_force_list", l) end,
		mercenary_pool = function() return object("mercenary_pool", f.name, "MERCENARY_POOL_SCRIPT_INTERFACE", { mercenary_pool_units = function() local u = {} for _, k in ipairs(f.order) do u[#u + 1] = pool_unit(f, k) end return list("mercenary_pool_units", u) end, is_null_interface = function() return false end }) end })
	return f
end
local function need(key, what) local f = S.factions[key]; if not f then error(what .. ": no faction '" .. tostring(key) .. "' in this game", 4) end return f end
local function by_cqi(cqi, what) for _, f in pairs(S.factions) do if f.cqi == cqi then return f end end error(what .. ": no faction with the command queue index " .. tostring(cqi), 4) end
-- the faction whose army the character of a lookup string leads, and the units of that army: "character_cqi:1002", and 1011 and on for those of game.muster
local function army_of(lookup, what) local cqi = tonumber(string.match(tostring(lookup), "^character_cqi:(%d+)$")) for _, f in pairs(S.factions) do if cqi == f.cqi * 100 + 2 then return f, f.army end for i, units in ipairs(f.more) do if cqi == f.cqi * 100 + 10 + i then return f, units end end end error(what .. ": no army is led by '" .. tostring(lookup) .. "'", 4) end
local function unit_in_hand(o, what) local u = S.made[o] if kind(o) ~= "unit" or not u then error(what .. ": the first argument is a unit, got " .. show(o), 4) end if u.gone then error(what .. ": the unit '" .. u.key .. "' was removed from its army", 4) end return u end

local function savable(v, path, seen)
	local t = type(v); if t == "number" or t == "string" or t == "boolean" then return v end
	if t ~= "table" or rawget(v, "__is") then error("saved value " .. path .. " is " .. show(v) .. ": a save keeps only numbers, strings, booleans and tables of them", 4) end
	seen = seen or {}; if seen[v] then error("saved value " .. path .. " holds itself", 4) end seen[v] = true; local c = {}
	for k, x in pairs(v) do if type(k) ~= "string" and type(k) ~= "number" then error("saved value " .. path .. " has a key that is " .. show(k), 4) end c[k] = savable(x, path .. "." .. tostring(k), seen) end seen[v] = nil; return c
end
-- whose function it is: what a script of the game (game.start{ scripts = }) hands over runs as the game's own, and not as the mod's
local function owned(fn) if S.theirs then S.of[fn] = true end return fn end
local function timer(set, fn, delay, name, again) if type(fn) ~= "function" then error("a callback must be a function, got " .. show(fn), 4) end owned(fn) set[#set + 1] = { fn = fn, at = S.time + delay, every = again and delay or nil, name = name } end
local function drop(set, name) for i = #set, 1, -1 do if set[i].name == name then table.remove(set, i) end end end

-- ---------------------------------------------------------------- the map and missions
-- a region belongs to who was told so with game.own, else to the first faction nobody plays
local province_of
local function region_of(key) if not __find("regions", key) then return false end return object("region", key, "REGION_SCRIPT_INTERFACE", { name = function() return key end, is_null_interface = function() return false end, is_abandoned = function() return false end, province_name = function() return (__all("region_to_province_junctions", "region", key)[1] or {}).province end,
	province = function() return province_of((__all("region_to_province_junctions", "region", key)[1] or {}).province) or NULL end, owning_faction = function() local k = S.owners[key] if not k then for _, n in ipairs(S.turn_order) do if not k and not S.factions[n].human then k = n end end end return k and S.factions[k].face or NULL end }) end
function province_of(key) if not __find("provinces", key) then return false end return object("province", key, "PROVINCE_SCRIPT_INTERFACE", { key = function() return key end, is_null_interface = function() return false end, regions = function() local l = {} for _, r in ipairs(__all("region_to_province_junctions", "province", key)) do l[#l + 1] = region_of(r.region) end return list("region_list", l) end }) end
-- the window that a message opens for a player. One that is switched off is lost, not kept for later
local function muted(event) local row = __find("event_feed_events", event) if not row then error("no message '" .. tostring(event) .. "' in event_feed_events", 3) end return S.muted["||" .. event] or S.muted["|" .. row.subcategory .. "|"] or false end
local function message(f, event, about) if f.human and not muted(event) then S.messages[#S.messages + 1] = { faction = f.name, event = event, about = about } end end
-- a mission as the library writes it: its key, its objectives and what it pays. What the payload has beyond bundles and resources is an error here, not silence
local function issue_mission(k, text)
	local f, key = need(k, "trigger_custom_mission_from_string"), string.match(text, "key ([%w_]+)") if not key or not __find("missions", key) then error("trigger_custom_mission_from_string: no mission '" .. tostring(key) .. "' in missions", 4) end if f.missions[key] and f.missions[key].status == "ACTIVE" then error("trigger_custom_mission_from_string: '" .. key .. "' is active already, the game would have it twice", 4) end
	local m = { status = "ACTIVE", objectives = {}, bundles = {}, resources = {}, text = text } for kind_of, rest in string.gmatch(text, "objective{type ([%u_]+);([^{}]*)}") do local says = string.match(rest, "override_text ([%w_]+)") if says and not __text(says) then error("trigger_custom_mission_from_string: no text '" .. says .. "'", 4) end m.objectives[#m.objectives + 1] = { type = kind_of, script_key = string.match(rest, "script_key ([%w_]+)"), text = says, done = false } end
	if #m.objectives == 0 then error("trigger_custom_mission_from_string: '" .. key .. "' has no objective", 4) end local pays = false
	for block in string.gmatch(text, "[;}]payload(%b{})") do local left = string.sub_lua(block, 2, -2) left = string.gsub(left, "effect_bundle{bundle_key ([%w_]+);turns (%d+);}", function(b, t) if not __find("effect_bundles", b) then error("a mission pays the effect bundle '" .. b .. "', which is not there", 0) end m.bundles[b] = tonumber(t) pays = true return "" end)
		left = string.gsub(left, "faction_pooled_resource_transaction{resource ([%w_]+);factor ([%w_]+);amount (%-?%d+);context absolute;}", function(r, factor, n) m.resources[#m.resources + 1] = { key = r, factor = factor, amount = tonumber(n) } pays = true return "" end) if string.match(left, "%w") then error("sim.lua does not know what the mission '" .. key .. "' pays: " .. left, 4) end end
	if not pays then error("trigger_custom_mission_from_string: '" .. key .. "' pays nothing, the game does not take it", 4) end
	f.missions[key] = m message(f, "faction_event_mission_issued", key) fire("MissionIssued", context({ mission = object("mission", key, "CAMPAIGN_MISSION_SCRIPT_INTERFACE", { mission_record_key = function() return key end, faction = function() return f.face end, is_null_interface = function() return false end }), faction = f.face })) return true
end
local ENDS = { SUCCEEDED = { "MissionSucceeded", "faction_event_mission_success" }, CANCELLED = { "MissionCancelled", "faction_event_mission_aborted" } }
local function end_mission(f, key, status) local m, how = f.missions[key], ENDS[status] if not how then error("sim.lua does not simulate the mission status '" .. tostring(status) .. "'", 4) end if not m or m.status ~= "ACTIVE" then return false end m.status = status
	if status == "SUCCEEDED" then for b, t in pairs(m.bundles) do f.bundles[b] = t end for _, r in ipairs(m.resources) do S.globals.cm:faction_add_pooled_resource(f.name, r.key, r.factor, r.amount) end end
	message(f, how[2], key) fire(how[1], context({ mission = object("mission", key, "CAMPAIGN_MISSION_SCRIPT_INTERFACE", { mission_record_key = function() return key end, faction = function() return f.face end, is_null_interface = function() return false end }), faction = f.face })) return true end
local function face_of(v, what) if kind(v) ~= "faction" then error(what .. " takes a faction object, not its name, got " .. show(v), 4) end return need(rawget(v, "__name"), what) end

local function make_cm()
	return object("cm", "cm", "cm", { __open = true,
		get_saved_value = function(k) return S.saved[k] end,
		-- the library answers nil with a script error and leaves the value as it was (lib_campaign_manager.lua); it is taken out with clear_saved_value. Scripts of the game do it too (the legendary grudges) and go on after it
		set_saved_value = function(k, v) if v == nil then if S.theirs then S.warnings[#S.warnings + 1] = "a script of the game saves nil as '" .. tostring(k) .. "', which saves nothing" return false end error("set_saved_value: '" .. tostring(k) .. "' is nil, which the game answers with a script error and does not save. Take it out with cm:clear_saved_value(name), or save false", 3) end model_change("set_saved_value(" .. k .. ")") S.saved[k] = savable(v, k) end,
		clear_saved_value = function(k) model_change("clear_saved_value(" .. tostring(k) .. ")") S.saved[k] = nil end,
		get_faction = function(k) local f = S.factions[k]; return f and f.face or false end, get_human_factions = function() local h = {} for _, k in ipairs(S.turn_order) do if S.factions[k].human then h[#h + 1] = k end end return h end,
		get_local_faction_name = function(force) return local_faction("get_local_faction_name", force).name end, get_local_faction = function(force) return local_faction("get_local_faction", force).face end, get_local_faction_culture = function(force) return local_faction("get_local_faction_culture", force).culture end, get_local_faction_subculture = function(force) return local_faction("get_local_faction_subculture", force).subculture end, is_multiplayer = function() return #S.humans > 1 end,
		model = function() return S.model end, turn_number = function() return S.turn end, whose_turn_is_it = function() return S.whose end, is_new_game = function() return S.new_game end, get_campaign_name = function() return S.campaign end, is_dlc_flag_enabled = function(d, k) if k == nil then return need(S.player, "is_dlc_flag_enabled").dlc[d] or false end local f = need(k, "is_dlc_flag_enabled") if not f.human then error("is_dlc_flag_enabled: nobody plays '" .. k .. "', and the documentation has an answer for players alone. Ask cm:is_dlc_flag_enabled_by_anyone(dlc)", 4) end return f.dlc[d] or false end,
		is_dlc_flag_enabled_by_anyone = function(d) for _, k in ipairs(S.humans) do if S.factions[k].dlc[d] then return true end end return false end, is_dlc_flag_enabled_by_everyone = function(d) for _, k in ipairs(S.humans) do if not S.factions[k].dlc[d] then return false end end return true end,
		-- A skill for a character, as the Vampire Lairs give a mount (wh3_dlc29_vampire_lairs.lua). Who has it gets a second point, says the documentation. Whether has_skill knows of it at once nobody has seen: here a moment later
		add_skill = function(who, key, free_of_needs, free_of_points) model_change("add_skill") if kind(who) ~= "character" then error("add_skill takes the character, not his lookup string, got " .. show(who), 4) end if not __find("character_skills", key) then error("add_skill: no skill '" .. tostring(key) .. "' in character_skills", 4) end
			for _, f in pairs(S.factions) do for _, c in ipairs(f.people) do if c.cqi == rawget(who, "__name") then local level = __all("character_skill_level_details", "skill_key", key)[1] if not free_of_needs and level and c.rank < level.unlocked_at_rank then return end if not free_of_points then c.points = c.points - 1 end timer(S.timers, function() c.skills[key] = (c.skills[key] or 0) + 1 end, 0.1) return end end end
			error("add_skill: " .. show(who) .. " was not made with game.character", 4) end,
		treasury_mod = function(k, n) model_change("treasury_mod") local f = need(k, "treasury_mod") f.treasury = f.treasury + n end,
		apply_effect_bundle = function(b, k, t) model_change("apply_effect_bundle") if not __find("effect_bundles", b) then error("apply_effect_bundle: no effect bundle '" .. b .. "'", 4) end need(k, "apply_effect_bundle").bundles[b] = t end,
		remove_effect_bundle = function(b, k) model_change("remove_effect_bundle") local f = need(k, "remove_effect_bundle") f.bundles[b] = nil f.custom[b] = nil end,
		-- a locked unit stays in the list of the recruitment panel, grey, with the reason (recruit-probe, seen in game)
		add_event_restricted_unit_record_for_faction = function(unit, k, reason) model_change("add_event_restricted_unit_record_for_faction") if not __find("main_units", unit) then error("add_event_restricted_unit_record_for_faction: no unit '" .. unit .. "' in main_units", 4) end
			if reason and not __text("campaign_localised_strings_string_" .. reason) then error("add_event_restricted_unit_record_for_faction: no text campaign_localised_strings_string_" .. reason, 4) end need(k, "add_event_restricted_unit_record_for_faction").locked[unit] = reason or true end,
		remove_event_restricted_unit_record_for_faction = function(unit, k) model_change("remove_event_restricted_unit_record_for_faction") need(k, "remove_event_restricted_unit_record_for_faction").locked[unit] = nil end,
		faction_add_pooled_resource = function(k, resource, factor, n) model_change("faction_add_pooled_resource") local f = need(k, "faction_add_pooled_resource") local rec = __find("pooled_resources", resource) if not rec then error("faction_add_pooled_resource: no resource '" .. resource .. "'", 4) end
			local j for _, r in ipairs(__all("pooled_resource_factor_junctions", "resource", resource)) do if r.factor == factor then j = r end end if not j then error("faction_add_pooled_resource: '" .. resource .. "' has no factor '" .. factor .. "' in pooled_resource_factor_junctions", 4) end
			n = math.max(j.minimum, math.min(j.maximum, n)) f.resources[resource] = math.max(rec.minimum, math.min(rec.maximum, (f.resources[resource] or 0) + n)) end,
		create_new_custom_effect_bundle = function(key) if not __find("effect_bundles", key) then return NULL end local b = { effects = {}, turns = 0 }
			for _, r in ipairs(__all("effect_bundles_to_effects_junctions", "effect_bundle_key", key)) do b.effects[r.effect_key] = { scope = r.effect_scope, value = r.value } end
			local o = object("custom_effect_bundle", key, "CUSTOM_EFFECT_BUNDLE_SCRIPT_INTERFACE", { key = function() return key end, is_null_interface = function() return false end, duration = function() return b.turns end, set_duration = function(n) b.turns = n end,
				add_effect = function(e, scope, value) if not __find("effects", e) then error("add_effect: no effect '" .. tostring(e) .. "'", 4) end if not __find("campaign_effect_scopes", scope) then error("add_effect: no scope '" .. tostring(scope) .. "'", 4) end if b.effects[e] then return false end b.effects[e] = { scope = scope, value = value } return true end,
				set_effect_value_by_key = function(e, value) if not b.effects[e] then return false end b.effects[e].value = value return true end, remove_effect_by_key = function(e) local had = b.effects[e] ~= nil b.effects[e] = nil return had end }) S.made[o] = b return o end,
		apply_custom_effect_bundle_to_faction = function(o, face) model_change("apply_custom_effect_bundle_to_faction") local b = S.made[o] if not b then error("apply_custom_effect_bundle_to_faction: the first argument is a bundle of create_new_custom_effect_bundle, got " .. show(o), 4) end if kind(face) ~= "faction" then error("apply_custom_effect_bundle_to_faction: the second argument is a faction object, not its name, got " .. show(face), 4) end
			local f = need(rawget(face, "__name"), "apply_custom_effect_bundle_to_faction") local key = rawget(o, "__name") f.bundles[key] = b.turns local copy = {} for e, x in pairs(b.effects) do copy[e] = { scope = x.scope, value = x.value } end f.custom[key] = copy end,
		char_lookup_str = function(c) if kind(c) == "character" then return "character_cqi:" .. c:cqi() end return "character_cqi:" .. tostring(c) end,
		-- how the game itself turns a unit into another one (wh3_dlc29_glottkin_marks_of_nurgle.lua): the first of that key goes, the new one stands last, fresh and without experience
		remove_unit_from_character = function(lookup, key) model_change("remove_unit_from_character") local _, army = army_of(lookup, "remove_unit_from_character") for i, u in ipairs(army) do if u.key == key then u.gone = true table.remove(army, i) return end end end,
		grant_unit_to_character = function(lookup, key, _, n) model_change("grant_unit_to_character") local f, army = army_of(lookup, "grant_unit_to_character") if not __find("main_units", key) then error("grant_unit_to_character: no unit '" .. tostring(key) .. "' in main_units", 4) end
			-- nobody has seen the game grant a unit that is locked: here it does not
			local came = {} for _ = 1, n or 1 do if #army < ROOM and not f.locked[key] then local u = recruit(key) army[#army + 1] = u came[#came + 1] = hired_unit(f, u) end end
			-- whether the game announces such a unit with UnitTrained nobody has seen: game.grants_train
			for _, unit in ipairs(came) do local function tell() fire("UnitTrained", context({ unit = unit })) end if S.trains == "now" then tell() elseif S.trains == "later" then timer(S.timers, tell, 0.1) end end return list("unit_list", came) end,
		add_experience_to_unit = function(unit, n) model_change("add_experience_to_unit") local u = unit_in_hand(unit, "add_experience_to_unit") u.rank = math.max(0, math.min(9, u.rank + n)) end,
		set_unit_hp_to_unary_of_maximum = function(unit, part) model_change("set_unit_hp_to_unary_of_maximum") local u = unit_in_hand(unit, "set_unit_hp_to_unary_of_maximum") if part < 0 or part > 1 then error("set_unit_hp_to_unary_of_maximum takes a part from 0 to 1, got " .. part, 4) end u.hp = part * 100 end,
		-- an upgrade of one unit, as the scrap of the Greenskins and the Flesh Lab give it: it stays with that unit. Its cost is not simulated
		faction_purchase_unit_effect = function(face, unit, effect) model_change("faction_purchase_unit_effect") need(rawget(face, "__name"), "faction_purchase_unit_effect") local u = unit_in_hand(unit, "faction_purchase_unit_effect") if kind(effect) ~= "unit_purchasable_effect" then error("faction_purchase_unit_effect: the third argument is an effect of unit:get_unit_purchasable_effects(), got " .. show(effect), 4) end
			local key, offered = rawget(effect, "__name"), false for _, r in ipairs(__all("unit_purchasable_effect_sets", "unit", u.key)) do if r.purchasable_effect == key then offered = true end end if not offered then error("faction_purchase_unit_effect: '" .. key .. "' is not offered to '" .. u.key .. "' in unit_purchasable_effect_sets", 4) end
			for _, had in ipairs(u.upgrades) do if had == key then return end end u.upgrades[#u.upgrades + 1] = key end,
		faction_unpurchase_unit_effect = function(unit, effect) model_change("faction_unpurchase_unit_effect") local u = unit_in_hand(unit, "faction_unpurchase_unit_effect") for i, had in ipairs(u.upgrades) do if had == rawget(effect, "__name") then table.remove(u.upgrades, i) return end end end,
		add_unit_to_faction_mercenary_pool = function(face, unit, source, count, chance, max, per_turn, _, _, _, _, group) model_change("add_unit_to_faction_mercenary_pool") local f = need(rawget(face, "__name"), "add_unit_to_faction_mercenary_pool")
			if not __find("main_units", unit) then error("add_unit_to_faction_mercenary_pool: no unit '" .. unit .. "' in main_units", 4) end if not __find("recruitment_sources", source) then error("add_unit_to_faction_mercenary_pool: no recruitment source '" .. source .. "'", 4) end if not __find("mercenary_unit_groups", group) then error("add_unit_to_faction_mercenary_pool: no mercenary unit group '" .. group .. "'", 4) end
			if f.pool[unit] then return end f.pool[unit] = { count = math.min(count, max), max = max, source = source, chance = chance, per_turn = per_turn } f.order[#f.order + 1] = unit end,   -- an entry once made never changes: a second call does nothing
		add_units_to_faction_mercenary_pool = function(cqi, unit, n) model_change("add_units_to_faction_mercenary_pool") local f = by_cqi(cqi, "add_units_to_faction_mercenary_pool") local p = f.pool[unit] if not p then error("add_units_to_faction_mercenary_pool: '" .. unit .. "' is not in the pool of " .. f.name .. " yet", 4) end p.count = math.min(p.count + n, p.max) end,
		get_human_factions_of_culture = function(c) local h = {} for _, k in ipairs(S.turn_order) do if S.factions[k].human and S.factions[k].culture == c then h[#h + 1] = k end end return h end, get_human_factions_of_subculture = function(c) local h = {} for _, k in ipairs(S.turn_order) do if S.factions[k].human and S.factions[k].subculture == c then h[#h + 1] = k end end return h end,
		get_region = region_of, get_province = province_of,
		-- the library registers a mission with a scripted objective when it is issued, and every registered one again at a load (lib_campaign_manager.lua)
		register_mission_manager = function(mm) local id = mm.faction_name .. " " .. mm.mission_key if S.managers[id] then error("script_error: register_mission_manager() called but the mission manager " .. id .. " is already registered", 4) end S.managers[id] = true return true end,
		-- missions (wh3_campaign_grudges_legendary.lua, lib_campaign_mission_manager.lua). Whether the game pays before or after MissionSucceeded nobody has seen: here before
		trigger_custom_mission_from_string = function(k, text) model_change("trigger_custom_mission_from_string") return issue_mission(k, text) end, cancel_custom_mission = function(k, key) model_change("cancel_custom_mission") end_mission(need(k, "cancel_custom_mission"), key, "CANCELLED") end,
		mission_is_active_for_faction = function(face, key) local m = face_of(face, "mission_is_active_for_faction").missions[key] return m ~= nil and m.status == "ACTIVE" end,
		set_active_mission_status_for_faction = function(who, key, status) model_change("set_active_mission_status_for_faction") end_mission(type(who) == "string" and need(who, "set_active_mission_status_for_faction") or face_of(who, "set_active_mission_status_for_faction"), key, status) end,
		complete_scripted_mission_objective = function(k, key, script_key, ok) model_change("complete_scripted_mission_objective") local f = need(k, "complete_scripted_mission_objective") local m, left = f.missions[key], 0 if not m then return end for _, o in ipairs(m.objectives) do if o.script_key == script_key and ok then o.done = true end if not o.done then left = left + 1 end end if left == 0 then end_mission(f, key, "SUCCEEDED") end end,
		-- "we had a single save file where something disabled the event feed events and never enabled them" (lib_campaign_manager.lua): what is switched off stays so in the save
		disable_event_feed_events = function(off, category, sub, event) model_change("disable_event_feed_events") S.muted[(category or "") .. "|" .. (sub or "") .. "|" .. (event or "")] = off and true or nil end,
		add_event_restricted_building_record_for_faction = function(b, k, reason) model_change("add_event_restricted_building_record_for_faction") if not __find("building_levels", b) then error("add_event_restricted_building_record_for_faction: no building '" .. b .. "' in building_levels", 4) end need(k, "add_event_restricted_building_record_for_faction").locked[b] = reason or true end,
		remove_event_restricted_building_record_for_faction = function(b, k) model_change("remove_event_restricted_building_record_for_faction") need(k, "remove_event_restricted_building_record_for_faction").locked[b] = nil end,
		unlock_ritual = function(face, key) model_change("unlock_ritual") if not __find("rituals", key) then error("unlock_ritual: no ritual '" .. key .. "'", 4) end face_of(face, "unlock_ritual").rituals[key] = true end,
		add_ancillary_to_faction = function(face, key) model_change("add_ancillary_to_faction") if not __find("ancillaries", key) then error("add_ancillary_to_faction: no ancillary '" .. tostring(key) .. "'", 4) end local a = face_of(face, "add_ancillary_to_faction").ancillaries a[#a + 1] = key end,
		spawn_character_to_pool = function(k, _, _, _, _, _, _, _, subtype) model_change("spawn_character_to_pool") if not __find("agent_subtypes", subtype) then error("spawn_character_to_pool: no agent subtype '" .. tostring(subtype) .. "'", 4) end local l = need(k, "spawn_character_to_pool").lords l[#l + 1] = subtype end,
		add_saving_game_callback = function(fn) S.saving[#S.saving + 1] = fn end, add_loading_game_callback = function(fn) S.loading[#S.loading + 1] = fn end, save_named_value = function(k, v) S.named[k] = savable(v, k) end, load_named_value = function(k, default) if S.named[k] == nil then return default end return savable(S.named[k], k) end,
		add_first_tick_callback = function(fn) S.first_tick[#S.first_tick + 1] = owned(fn) end, add_first_tick_callback_new = function(fn) if S.new_game then S.first_tick[#S.first_tick + 1] = fn end end, add_pre_first_tick_callback = function(fn) table.insert(S.first_tick, 1, fn) end, add_post_first_tick_callback = function(fn) S.first_tick[#S.first_tick + 1] = fn end,
		callback = function(fn, t, name) timer(S.timers, fn, t, name) end, repeat_callback = function(fn, t, name) timer(S.timers, fn, t, name, true) end, remove_callback = function(name) drop(S.timers, name) end,
		real_callback = function(fn, ms, name) timer(S.timers, fn, ms / 1000, name) end, repeat_real_callback = function(fn, ms, name) timer(S.timers, fn, ms / 1000, name, true) end, remove_real_callback = function(name) drop(S.timers, name) end,
		random_number = function(max, min) max, min = max or 100, min or 1; S.seed = (S.seed * 16807) % 2147483647 return min + S.seed % (max - min + 1) end,
		get_campaign_ui_manager = function() return object("campaign_ui_manager", "cuim", "cuim", { get_char_selected_cqi = function() return S.selected end }) end })
end

-- ---------------------------------------------------------------- events
local function safely(what, fn, ...) S.asked_local = nil; local was = S.theirs S.theirs = S.of[fn] or false local ok, e = pcall(fn, ...) S.theirs = was if not ok then S.errors[#S.errors + 1] = what .. ": " .. tostring(e) error(what .. ": " .. tostring(e), 0) end return e end
function fire(event, context)
	local snapshot = {} for i, l in ipairs(S.listeners) do snapshot[i] = l end
	for _, l in ipairs(snapshot) do if l.event == event and not l.gone then
		local hit = l.test == true or safely("listener '" .. l.name .. "' (" .. event .. "), its condition", l.test, context)
		if hit then if not l.keep then l.gone = true for i, x in ipairs(S.listeners) do if x == l then table.remove(S.listeners, i) break end end end safely("listener '" .. l.name .. "' (" .. event .. ")", l.fn, context) end
	end end
end
-- a context: its fields are methods, as in the game; .string is the plain field UI events carry
function context(fields) return setmetatable({}, { __index = function(_, k) if k == "string" then return fields.string end local v = fields[k] if v == nil then error("this event's context has no " .. tostring(k) .. "()", 2) end return function() return v end end }) end

-- ---------------------------------------------------------------- the screen
-- texts and tooltips belong to a state: the mouse alone changes active to hover, and a text set by SetStateText is gone then
local function at(c) return c.states and c.state or "" end
local function takes_clicks(c) if c.interactive ~= nil then return c.interactive end return not c.states or not c.states[c.state] or c.states[c.state].interactive end
local function moved(c, by) local s = c.states and c.states[c.state] if s and s.next[by] then c.state = s.next[by] end end   -- 0 the mouse comes, 1 it goes, 2 button down, 3 button up
-- how large a text is in the font of the component's state, broken into lines at `width` where that state breaks lines. Without a layout there is no font: nil
local function measure(c, text, width) local s = c.states and c.states[c.state] if not s or not s.font then return nil end return __measure(s.font, text, s.wraps and width or 0) end
local function shift(c, dx, dy) c.x, c.y = c.x + dx, c.y + dy for _, k in ipairs(c.kids) do shift(k, dx, dy) end end
-- info: one component of a layout file with its children, from LuaSim.cs; nil for a bare one
-- What a component stands for, as the game's interface has it: its object of one of the interface's own types, "CcoCampaignUnit" by the number of the unit,
-- "CcoMainUnitRecord" by its key. A script reads it with Call, as vanilla does: Call("Key"), Call("UnitRecordContext"):Call("Key")
local function interface_object(kind_of, id)
	return object("cco", kind_of, "cco", { Call = function(what)
		if kind_of == "CcoMainUnitRecord" and what == "Key" then return id end
		if kind_of == "CcoCampaignUnit" and what == "UnitRecordContext" then for _, f in pairs(S.factions) do for _, u in ipairs(f.army) do if tostring(u.cqi) == id then return interface_object("CcoMainUnitRecord", u.key) end end end end
		error(kind_of .. ":Call(\"" .. tostring(what) .. "\") is not simulated", 4) end })
end
local function component(id, info, parent)
	local c = { id = id, kids = {}, stands_for = {}, x = 0, y = 0, w = info and info.w or 100, h = info and info.h or 100, visible = not (info and info.hidden), state = info and info.default or "active", states = info and info.states, texts = {}, tips = {}, images = {}, parent = parent, props = {}, resize_w = false, resize_h = false }
	if info then for n, s in pairs(info.states) do c.texts[n] = s.text end for i, p in ipairs(info.images) do c.images[i] = p end
		if info.fx then c.x, c.y = math.floor(parent.x + info.fx * parent.w - info.ax * c.w + info.dx + 0.5), math.floor(parent.y + info.fy * parent.h - info.ay * c.h + info.dy + 0.5) else c.x, c.y = parent.x + info.x, parent.y + info.y end end
	S.next_address = S.next_address + 1; c.address = S.next_address
	local M = {
		Id = function() return c.id end, Address = function() return c.address end, Visible = function(all) if all then local p = c while p do if not p.visible then return false end p = p.parent end end return c.visible end, SetVisible = function(v) c.visible = v end,
		Parent = function() return c.parent and c.parent.address end, ChildCount = function() return #c.kids end, Find = function(k) if type(k) == "number" then return c.kids[k + 1] and c.kids[k + 1].address end for _, x in ipairs(c.kids) do if x.id == k then return x.address end end return nil end,
		MoveTo = function(x, y) shift(c, x - c.x, y - c.y) end, Position = function() return c.x, c.y end, Dimensions = function() return c.w, c.h end, Width = function() return c.w end, Height = function() return c.h end, Bounds = function() return c.w, c.h end, SetCanResizeWidth = function(v) c.resize_w = v end, SetCanResizeHeight = function(v) c.resize_h = v end,
		Resize = function(w, h) if not c.root and (w ~= c.w and not c.resize_w or h ~= c.h and not c.resize_h) then S.warnings[#S.warnings + 1] = "Resize of '" .. c.id .. "' does nothing: call SetCanResizeWidth and SetCanResizeHeight first" return end c.w, c.h = w, h end,
		SetState = function(s) if c.states and not c.states[s] then local n = {} for k in pairs(c.states) do n[#n + 1] = k end table.sort(n) error("component '" .. c.id .. "' has no state '" .. s .. "'. It has: " .. table.concat(n, " "), 4) end c.state = s return true end, CurrentState = function() return c.state end,
		SetStateText = function(t) c.texts[at(c)] = t end, SetText = function(t) c.texts[at(c)] = t for n in pairs(c.states or {}) do c.texts[n] = t end end, GetStateText = function() return c.texts[at(c)] or "", "" end, SetTooltipText = function(t, _, all) c.tips[at(c)] = t if all then for n in pairs(c.states or {}) do c.tips[n] = t end end end, GetTooltipText = function() return c.tips[at(c)] or "", "" end, TextDimensions = function() return measure(c, c.texts[at(c)] or "", c.w) end, TextDimensionsForText = function(t) return measure(c, t, c.w) end,
		SetImagePath = function(p, i) if not __has_file(p) then error("SetImagePath: no picture " .. p, 4) end if info and (i or 0) >= #info.images then error("SetImagePath: '" .. c.id .. "' has " .. #info.images .. " images, there is no number " .. (i or 0), 4) end c.images[(i or 0) + 1] = p end, GetImagePath = function(i) return c.images[(i or 0) + 1] end,
		SetProperty = function(k, v) c.props[k] = v end, GetProperty = function(k) return c.props[k] or "" end, SetInteractive = function(v) c.interactive = v end, IsInteractive = function() return takes_clicks(c) end, SetDisabled = function(v) c.disabled = v end,
		Adopt = function(a) local k = S.by_address[a] if not k then error("Adopt: no component with that address", 4) end if k.parent then for i, x in ipairs(k.parent.kids) do if x == k then table.remove(k.parent.kids, i) break end end end k.parent = c c.kids[#c.kids + 1] = k end,
		Divorce = function(a) for i, x in ipairs(c.kids) do if x.address == a then table.remove(c.kids, i) S.root.kids[#S.root.kids + 1] = x x.parent = S.root return end end end, DestroyChildren = function() while #c.kids > 0 do c.kids[#c.kids].kill() end end, Destroy = function() c.kill() end,
		GetContextObjectId = function(t) return c.stands_for[t] end, GetContextObject = function(t) return c.stands_for[t] and interface_object(t, c.stands_for[t]) end,
		SimulateLClick = function() S.click(c) end }
	function c.kill() while #c.kids > 0 do c.kids[#c.kids].kill() end c.dead = true S.by_address[c.address] = nil local same = S.by_id[c.id] for i = 1, #same do if same[i] == c then table.remove(same, i) break end end if c.parent then for i, x in ipairs(c.parent.kids) do if x == c then table.remove(c.parent.kids, i) break end end end end
	local face = object("uicomponent", id, "uicomponent", M); local mt = getmetatable(face); local index = mt.__index
	mt.__index = function(t, k) if c.dead and k ~= "__is" then error("component '" .. c.id .. "' is used after Destroy: the game crashes here", 2) end return index(t, k) end
	c.face = face; S.by_address[c.address] = c; S.by_face[face] = c; local same = S.by_id[id] or {} S.by_id[id] = same same[#same + 1] = c if parent then parent.kids[#parent.kids + 1] = c end for _, k in ipairs(info and info.kids or {}) do component(k.id, k, c) end return c
end
local function comp(face, what) if type(face) ~= "table" or rawget(face, "__is") ~= "uicomponent" then error(what .. ": a uicomponent is needed, got " .. show(face), 3) end local c = S.by_face[face] if c and not c.dead then return c end error(what .. ": this component is destroyed", 3) end
-- a script searches the screen hundreds of times for one redraw: a name that is there once is looked up, only among several does their order count
local function find_in(c, id) local same = S.by_id[id] if not same or #same == 0 then return nil end if #same == 1 then local p = same[1].parent while p do if p == c then return same[1] end p = p.parent end return nil end
	local kids = c.kids for i = 1, #kids do local k = kids[i] if k.id == id then return k end if #k.kids > 0 then local r = find_in(k, id) if r then return r end end end end
local function find_component(parent, ...)
	local names = { ... } local c if type(parent) == "string" then table.insert(names, 1, parent) c = S.root else c = comp(parent, "find_uicomponent") end
	for _, n in ipairs(names) do c = find_in(c, n) if not c then return false end end return c.face
end
local function make_core()
	return object("core", "core", "core", { __open = true,
		add_listener = function(name, event, test, fn, keep) if type(test) ~= "function" and test ~= true then error("add_listener '" .. tostring(name) .. "': the condition is a function or true, got " .. show(test), 4) end if type(fn) ~= "function" then error("add_listener '" .. tostring(name) .. "': no callback function", 4) end owned(test) owned(fn) S.listeners[#S.listeners + 1] = { name = name, event = event, test = test, fn = fn, keep = keep } end,
		remove_listener = function(name) for i = #S.listeners, 1, -1 do if S.listeners[i].name == name then S.listeners[i].gone = true table.remove(S.listeners, i) end end end,
		trigger_event = function(event, ...) fire(event, ...) end, trigger_custom_event = function(event, fields) fire(event, context(fields)) end,
		get_ui_root = function() return S.root.face end, is_ui_created = function() return true end, get_screen_resolution = function() return S.root.w, S.root.h end, is_campaign = function() return true end, is_battle = function() return false end, is_mod_loaded = function() return false end,
		get_or_create_component = function(name, path, parent) local p = parent and comp(parent, "get_or_create_component") or S.root for _, k in ipairs(p.kids) do if k.id == name then return k.face, false end end local info = __layout(path) if not info then error("no layout file " .. path, 4) end return component(name, info, p).face, true end })
end

-- ---------------------------------------------------------------- what a script finds in the global table
local function globals()
	local g = {}
	for _, k in ipairs({ "assert", "error", "ipairs", "next", "pairs", "pcall", "print", "rawequal", "rawget", "rawset", "select", "setmetatable", "getmetatable", "tonumber", "tostring", "type", "xpcall", "coroutine", "math", "string", "table", "os" }) do g[k] = _G[k] end
	-- the game's own Lua has gaps that a script falls into: they are here too, for everything that runs in the simulator
	g.math = {} for k, v in pairs(math) do if k ~= "huge" then g.math[k] = v end end
	g.unpack = unpack; g._G = g; g.loadstring = function(s) return __load("loadstring", s, g) end
	g.cm = make_cm(); g.core = make_core(); g.out = setmetatable({}, { __call = function(_, t) S.log[#S.log + 1] = tostring(t) end, __index = function() return function(t) S.log[#S.log + 1] = tostring(t) end end }); g.ModLog = g.out
	g.script_error = function(t) error("script_error: " .. tostring(t), 2) end
	g.find_uicomponent = find_component; g.UIComponent = function(a) local c = S.by_address[a] if not c then error("UIComponent: no component at this address", 2) end return c.face end; g.is_uicomponent = function(v) return kind(v) == "uicomponent" end
	for _, t in ipairs({ "string", "number", "boolean", "function", "table", "nil" }) do g["is_" .. t] = function(v) return type(v) == t end end
	g.common = { get_localised_string = function(k) return __text(k) or "" end, get_context_value = function() return nil end, call_context_command = function() end }; g.effect = g.common
	-- the game's own library of missions, read when a script first asks for it
	setmetatable(g, { __index = function(_, k) if k ~= "mission_manager" then return nil end g.set_class_custom_type = function(c) c.__index = c end g.set_class_tostring = function() end g.set_object_class = function(o, c) return setmetatable(o, c) end g.is_missionmanager = function(v) return type(v) == "table" and getmetatable(v) == rawget(g, "mission_manager") end
		rawset(g, k, {}) __load("lib_campaign_mission_manager.lua", __file_text("script/_lib/lib_campaign_mission_manager.lua"), g)() return rawget(g, k) end })
	g.CampaignUI = { TriggerCampaignScriptEvent = function(cqi, text) if type(cqi) ~= "number" or type(text) ~= "string" then error("TriggerCampaignScriptEvent(number faction cqi, string event), got " .. show(cqi) .. ", " .. show(text), 2) end S.queue[#S.queue + 1] = { cqi = cqi, text = text } end }
	return g
end

-- ---------------------------------------------------------------- running the game
local function boot()
	S.of, S.theirs = {}, false
	S.listeners, S.timers, S.first_tick, S.by_address, S.next_address, S.queue, S.in_ui, S.made = {}, {}, {}, {}, 1000, {}, nil, {} S.by_face, S.by_id, S.saving, S.loading = {}, {}, {}, {}
	S.root = component("root", nil, nil); S.root.root = true; S.root.w, S.root.h = S.screen[1], S.screen[2]
	for _, path in ipairs(S.ui) do local c = S.root for part in string.gmatch(path, "[^/]+") do local k for _, x in ipairs(c.kids) do if x.id == part then k = x end end c = k or component(part, nil, c) end end
	S.globals = globals()
	-- scripts of the game that a mod works with come first, as the game has them: read before any mod, their first tick before the mods'
	S.theirs = true for _, path in ipairs(S.scripts) do safely(path, owned(__load(path, __file_text(path) or error("game.start: no script '" .. path .. "' in the pack or the game"), S.globals))) end if S.begin then S.first_tick[1] = owned(__load("begin", S.begin, S.globals)) end S.theirs = false
	if not S.bare then for _, f in ipairs(__scripts()) do safely(f.name, __load(f.name, f.code, S.globals)) end end
	for _, fn in ipairs(S.loading) do safely("loading the game", fn, {}) end
	local t = S.first_tick; S.first_tick = {}; for _, fn in ipairs(t) do safely("first tick", fn) end game.settle()
	-- a new campaign opens with a round and a turn of its own: the game's scripts wait for both with turn_number() == 1. A loaded one goes on in the middle of a turn
	if S.new_game then fire("WorldStartRound", context({ world = S.model:world() })) fire("FactionTurnStart", context({ faction = S.factions[S.player].face })) game.settle() end
end
S = nil; game = { calls = {} }; local click
--- game.start{ faction = "wh_main_dwf_dwarfs", treasury = 50000, resources = { dwf_oathgold = 200 }, turn = 1, dlc = {"..."}, others = {"..."}, humans = {"..."}, new_game = true }
--- scripts of the game to run beside the mod's, and what its first tick calls: scripts = { "script/campaign/wh3_campaign_grudges_legendary.lua" }, begin = "legendary_grudges:initialise()". bare = true leaves the mod out until game.install()
function game.start(o)
	o = o or {}; S = { calls = {}, desync = {}, warnings = {}, errors = {}, log = {}, saved = {}, named = {}, managers = {}, muted = {}, messages = {}, owners = {}, scripts = o.scripts or {}, begin = o.begin, bare = o.bare or false, factions = {}, turn_order = {}, turn = o.turn or 1, time = 0, seed = o.seed or 42, player = o.faction or "wh_main_dwf_dwarfs", new_game = o.new_game ~= false, campaign = o.campaign or "main_warhammer", screen = o.screen or { 1920, 1080 }, ui = o.ui or { "hud_campaign/faction_buttons_docker/button_group_management", "hud_campaign/resources_bar_holder/resources_bar" } }
	local function add(name, human) if S.factions[name] then return end S.factions[name] = new_faction({ name = name, human = human, treasury = human and o.treasury, resources = human and o.resources, dlc = human and o.dlc, cqi = 10 + #S.turn_order }); S.turn_order[#S.turn_order + 1] = name end
	S.humans = {}; local seats = o.order or { S.player, unpack(o.humans or {}) }   -- every machine numbers the factions in the same order
	for _, k in ipairs(seats) do if not S.factions[k] then S.humans[#S.humans + 1] = k add(k, true) end end; for _, k in ipairs(o.others or { "wh_main_emp_empire", "wh2_main_skv_clan_skryre" }) do add(k, false) end
	S.whose = S.player; S.model = object("model", "model", "MODEL_SCRIPT_INTERFACE", { pending_battle = function() return object("pending_battle", "pending battle", "PENDING_BATTLE_SCRIPT_INTERFACE", { is_active = function() return S.battle or false end, is_null_interface = function() return false end }) end, turn_number = function() return S.turn end, is_multiplayer = function() return S.globals.cm:is_multiplayer() end, faction_for_command_queue_index = function(cqi) return by_cqi(cqi, "faction_for_command_queue_index").face end, is_player_turn = function() return S.factions[S.whose].human end,
		world = function() return object("world", "world", "WORLD_SCRIPT_INTERFACE", { faction_list = function() local l = {} for _, k in ipairs(S.turn_order) do l[#l + 1] = S.factions[k].face end return list("faction_list", l) end, faction_by_key = function(k) return S.factions[k] and S.factions[k].face or NULL end, whose_turn_is_it = function() return S.factions[S.whose].face end }) end })
	-- the pools a mod gives a faction in the tables are there from the first turn of a campaign that began with the mod, not in an older one
	if S.new_game then local groups, sets = __mine("mercenary_pool_to_groups_junctions"), {} for _, k in ipairs(S.turn_order) do local f = S.factions[k] for _, r in ipairs(groups) do local ok = (r.faction_requirement or "") == "" or r.faction_requirement == k if (r.subculture_requirement or "") ~= "" and r.subculture_requirement ~= f.subculture then ok = false end
		local held = false if ok and not sets[r.pool] then sets[r.pool] = __all("faction_to_mercenary_set_junctions", "mercenary_set", r.pool) end for _, set in ipairs(ok and sets[r.pool] or {}) do if (set.faction or "") == "" or set.faction == k then held = true end end
		if ok and held then local g = __find("mercenary_unit_groups", r.group) f.pool[g.unit_record] = { count = r.initial_unit_count, max = g.max_count, chance = g.chance_to_replenish, per_turn = g.max_replenish_per_turn } f.order[#f.order + 1] = g.unit_record end end end end
	game.calls, game.warnings, game.desync, game.log, game.messages = S.calls, S.warnings, S.desync, S.log, S.messages; S.click = click; boot()
end
-- orders go through the command queue: they reach the model after the click that sent them
function game.settle() local n = 0 while #S.queue > 0 do n = n + 1 if n > 100 then error("the script keeps sending itself orders") end local q = table.remove(S.queue, 1) fire("UITrigger", context({ faction_cqi = q.cqi, trigger = q.text })) end end
function game.wait(seconds) local stop = S.time + seconds while true do local due for _, t in ipairs(S.timers) do if t.at <= stop and (not due or t.at < due.at) then due = t end end if not due then break end S.time = due.at if due.every then due.at = due.at + math.max(due.every, 0.01) else for i, t in ipairs(S.timers) do if t == due then table.remove(S.timers, i) break end end end safely("callback '" .. tostring(due.name) .. "'", due.fn) game.settle() end S.time = stop end
-- the mouse goes to a component: the one it was on is told, then this one
local function point_at(c) if S.mouse ~= c then if S.mouse and not S.mouse.dead then moved(S.mouse, 1) end S.mouse = c moved(c, 0) end end
local function dead_to_mouse(c) local s = c.states and c.states[c.state] return c.disabled or c.state == "inactive" or s and s.disabled end
function game.hover(id) local c = find_in(S.root, id) if not c then error("hover: no component '" .. id .. "' on screen", 2) end point_at(c) end
--- game.click("stx_buy", 2): two clicks before the game answers the first
function game.click(id, times)
	local c = find_in(S.root, id) if not c then error("click: no component '" .. id .. "' on screen", 2) end local p = c while p do if not p.visible then error("click: '" .. id .. "' is hidden", 2) end p = p.parent end if dead_to_mouse(c) then error("click: '" .. id .. "' is inactive", 2) end if not takes_clicks(c) then error("click: '" .. id .. "' takes no clicks, its state '" .. c.state .. "' is not interactive", 2) end S.click(c, times) end
function click(c, times)
	point_at(c)
	for _ = 1, times or 1 do if c.dead or dead_to_mouse(c) then break end moved(c, 2) moved(c, 3) S.in_ui = "a click on " .. c.id; local ok, e = pcall(fire, "ComponentLClickUp", context({ string = c.id, component = c.address })) S.in_ui = nil if not ok then error(e, 0) end end
	game.settle()
end
-- the income is there when the turn of a faction begins
local function earn(k) local f = S.factions[k] f.treasury = f.treasury + net_income_of(f) end
function game.end_turn(n) for _ = 1, n or 1 do for _, k in ipairs(S.turn_order) do if S.whose == k then fire("FactionTurnEnd", context({ faction = S.factions[k].face })) game.settle() end if k ~= S.player then S.whose = k earn(k) fire("FactionTurnStart", context({ faction = S.factions[k].face })) game.settle() fire("FactionTurnEnd", context({ faction = S.factions[k].face })) game.settle() end end
	S.turn = S.turn + 1 S.new_game = false S.whose = S.player for _, k in ipairs(S.turn_order) do local f = S.factions[k] local left, come = {}, {} for _, q in ipairs(f.queue) do if q.due <= S.turn then come[#come + 1] = q.unit else left[#left + 1] = q end end f.queue = left for _, key in ipairs(come) do game.give(key, 1, k) fire("UnitTrained", context({ unit = hired_unit(f, f.army[#f.army]) })) game.settle() end end fire("WorldStartRound", context({ world = S.model:world() })) earn(S.player) fire("FactionTurnStart", context({ faction = S.factions[S.player].face })) game.settle() game.wait(2) end end
function game.save_and_load() S.new_game = false for _, fn in ipairs(S.saving) do safely("saving the game", fn, {}) end local keep = {} for k, v in pairs(S.saved) do keep[k] = savable(v, k) end S.saved = keep; boot() end
--- The mod is switched on: it runs from the next load
function game.install() S.bare = false end
--- The missions of a faction by key: { status = "ACTIVE", objectives = { { type, script_key, text, done } }, bundles = { [key] = turns }, resources = { { key, factor, amount } } }. They change as the game goes on
function game.missions(k) return S.factions[k or S.player].missions end
--- The player meets the conditions of a mission
function game.succeed(key, k) if not end_mission(S.factions[k or S.player], key, "SUCCEEDED") then error("succeed: '" .. tostring(key) .. "' is not active", 2) end game.settle() end
--- Is this message switched off? "faction_event_mission_success"
function game.muted(event) return muted(event) end
--- A region changes hands
function game.own(region, k) if not __find("regions", region) then error("own: no region '" .. tostring(region) .. "'", 2) end S.owners[region] = k or S.player end
--- Plays the same on the machine of every human player and compares what the save would hold: game.on_every_machine({ faction = A, humans = { B } }, function() ... end)
function game.on_every_machine(o, fn)
	local all, first = { o.faction or "wh_main_dwf_dwarfs" }; for _, k in ipairs(o.humans or {}) do all[#all + 1] = k end; if #all < 2 then error("on_every_machine needs humans = { a second faction }", 2) end
	local function flat(v, path, out) if type(v) == "table" then for k, x in pairs(v) do flat(x, path .. "." .. tostring(k), out) end else out[path] = v end end
	for _, who in ipairs(all) do
		local mine = {}; for k, v in pairs(o) do mine[k] = v end; mine.faction = who; mine.humans = {}; for _, k in ipairs(all) do if k ~= who then mine.humans[#mine.humans + 1] = k end end; mine.order = all
		game.start(mine); fn(who); local now = {}; flat(S.saved, "saved", now); for k, f in pairs(S.factions) do now[k .. " treasury"] = f.treasury; flat(f.pool, k .. " pool", now); flat(f.bundles, k .. " bundle", now) flat(f.custom, k .. " effects", now) flat(f.resources, k .. " resource", now) flat(f.locked, k .. " locked", now) flat(f.missions, k .. " mission", now) flat(f.rituals, k .. " ritual", now) flat(f.ancillaries, k .. " ancillary", now) flat(f.lords, k .. " lord", now) for n, army in ipairs({ f.army, unpack(f.more) }) do for i, u in ipairs(army) do now[k .. " army " .. n .. " " .. i] = u.key .. " " .. u.rank .. " " .. u.hp .. " " .. table.concat(u.upgrades, ",") end end for i, c in ipairs(f.people) do flat(c.skills, k .. " character " .. i, now) end end
		if not first then first = now else for _, pair in ipairs({ { first, now }, { now, first } }) do for k, v in pairs(pair[1]) do if pair[2][k] ~= v then __expected() error("expect: out of step: " .. k .. " is " .. tostring(first[k]) .. " on the machine of " .. all[1] .. " and " .. tostring(now[k]) .. " on that of " .. who, 0) end end end end
	end
	__expected()
end
function game.event(name, fields) fire(name, context(fields or {})) game.settle() end
function game.faction(k) return S.factions[k or S.player] end
function game.treasury(k) return S.factions[k or S.player].treasury end
function game.pool(k) local r = {} for u, p in pairs(S.factions[k or S.player].pool) do r[u] = p.count end return r end
function game.hire(unit, k) local f = S.factions[k or S.player] local p = f.pool[unit] if not p or p.count < 1 then error("hire: no '" .. unit .. "' waits in the pool", 2) end p.count = p.count - 1 if #f.army >= ROOM then error("hire: the army is full", 2) end game.give(unit, 1, k) fire("UnitTrained", context({ unit = hired_unit(f, f.army[#f.army]) })) game.settle() end
-- normal recruitment. queue: the player orders a unit, it is paid now and joins the army after its create_time; give: it stands in the army already
function game.price(unit, k) local u = __find("main_units", unit) if not u then error("price: no unit '" .. unit .. "'", 2) end return math.floor(u.recruitment_cost * (1 + game.modifier(unit, "cost_mod", k) / 100) + 0.5) end
function game.queue(unit, k) local f = S.factions[k or S.player] if f.locked[unit] then error("queue: '" .. unit .. "' is locked for " .. f.name, 2) end local price = game.price(unit, k) if f.treasury < price then error("queue: '" .. unit .. "' costs " .. price .. ", the treasury holds " .. f.treasury, 2) end f.treasury = f.treasury - price f.queue[#f.queue + 1] = { unit = unit, price = price, due = S.turn + math.max(1, __find("main_units", unit).create_time) } fire("RecruitmentItemIssuedByPlayer", context({ main_unit_record = unit, faction = f.face })) game.settle() end
function game.cancel(unit, k) local f = S.factions[k or S.player] for i, q in ipairs(f.queue) do if q.unit == unit then table.remove(f.queue, i) f.treasury = f.treasury + q.price fire("RecruitmentItemCancelledByPlayer", context({ main_unit_record = unit, faction = f.face })) game.settle() return end end error("cancel: no '" .. unit .. "' in the queue", 2) end
-- the army is game.faction().army, a list of { key, rank, hp, upgrades }: a test may write rank and hp
function game.give(unit, n, k) if not __find("main_units", unit) then error("give: no unit '" .. unit .. "'", 2) end local f = S.factions[k or S.player] for _ = 1, n or 1 do f.army[#f.army + 1] = recruit(unit) end end
function game.disband(unit, k) local f = S.factions[k or S.player] for i, u in ipairs(f.army) do if u.key == unit then table.remove(f.army, i) fire("UnitDisbanded", context({ unit = hired_unit(f, u) })) game.settle() return end end error("disband: no '" .. unit .. "' in the army", 2) end
--- A unit in a garrison, where the player has no say
function game.guard(unit, k) if not __find("main_units", unit) then error("guard: no unit '" .. unit .. "'", 2) end local f = S.factions[k or S.player] f.guards[#f.guards + 1] = recruit(unit) end
--- A unit in a force that nobody leads: it has no general to be asked for
function game.leaderless(unit, k) if not __find("main_units", unit) then error("leaderless: no unit '" .. unit .. "'", 2) end local f = S.factions[k or S.player] f.lost[#f.lost + 1] = recruit(unit) end
--- A unit in an army that an ally has lent: the player leads it for a while, and its general says is_loaned
function game.borrow(unit, k) if not __find("main_units", unit) then error("borrow: no unit '" .. unit .. "'", 2) end local f = S.factions[k or S.player] f.lent[#f.lent + 1] = recruit(unit) end
--- One more army of a faction, with a general of its own: the list of its units, as game.faction().army is that of the first
function game.muster(k) local f = S.factions[k or S.player] local units = {} units.general = recruit("general") f.more[#f.more + 1] = units return units end
--- An army stands in a town of its faction, and somebody lies before it or not: game.besiege(game.faction().army, true). units is that list, the one of game.muster or game.faction().guards; on is true under siege, false in peace, nil when the army is out in the field, as at the start
function game.besiege(units, on) if type(units) ~= "table" then error("besiege: no army, but " .. show(units), 2) end if on == nil then units.besieged = nil else units.besieged = on == true end end
--- A character on the map: game.character{ agent = "wh_main_dwf_lord", rank = 24, skills = { [key] = points }, points = free ones, faction = key }. lent = true: an ally has lent him, also = key: he stands in the list of that faction too. It answers with him, and his skills change as the game goes on
function game.character(o) if not __find("agent_subtypes", o.agent) then error("character: no agent subtype '" .. tostring(o.agent) .. "'", 2) end S.people = (S.people or 0) + 1 local c = { cqi = 90000 + S.people, agent = o.agent, rank = o.rank or 1, skills = o.skills or {}, awaiting = o.awaiting or {}, points = o.points or 0, lent = o.lent or false } for _, k in pairs({ o.faction or S.player, o.also }) do local p = S.factions[k].people p[#p + 1] = c end return c end
--- Does the game send UnitTrained for a unit that a script grants? "now", within the call, "later", or nil: not at all
function game.grants_train(when) S.trains = when end
--- A battle is about to begin, or was just fought and its armies are not sorted out yet: the scripts of the campaign start anew then, too
function game.battle(on) S.battle = on == true end
--- A building in a region of its own, or with camp = true one of the army's own slots, as on Malakai's ship; raze takes one away
function game.build(key, k, camp) if not __find("building_levels", key) then error("build: no building '" .. tostring(key) .. "' in building_levels", 2) end local f = S.factions[k or S.player] local at = camp and f.camp or f.buildings at[#at + 1] = key end
function game.raze(key, k) local f = S.factions[k or S.player] for _, at in ipairs({ f.buildings, f.camp }) do for i, have in ipairs(at) do if have == key then table.remove(at, i) return end end end error("raze: no '" .. key .. "'", 2) end
--- The player chooses their army, and the n-th unit of game.faction().army in it: a card "LandUnit <n>" for each, and the menu "button_group_unit" over the chosen one, whose state is "selected" ("selected_hover" under the mouse), as measured in the game.
--- 0 is the general; nil chooses nothing
function game.select(n) local path = S.root for _, id in ipairs({ "units_panel", "main_units_panel", "units" }) do local at for _, x in ipairs(path.kids) do if x.id == id then at = x end end path = at or component(id, nil, path) end
	if not find_in(S.root, "button_group_unit") then component("button_group_unit", nil, path.parent) end for i = #path.kids, 1, -1 do path.kids[i].kill() end S.selected = n and S.factions[S.player].cqi * 100 + 2 or nil if not n then find_in(S.root, "button_group_unit").visible = false return end
	local menu = find_in(S.root, "button_group_unit") menu.w, menu.x, menu.y = 55, 818 + 60 * n, 1020
	for i = 0, #S.factions[S.player].army do local card, f = component("LandUnit " .. i, nil, path), S.factions[S.player] card.x, card.y, card.w, card.h = 816 + 60 * i, 1218, 60, 130 card.state = i == n and "selected" or "active" card.stands_for.CcoCampaignUnit = tostring(hired_unit(f, i == 0 and f.general or f.army[i]):command_queue_index()) end menu.visible = true fire("CharacterSelected", context({ character = S.factions[S.player].face:military_force_list():item_at(1):general_character() })) game.settle() end
--- The player opens the hire panel of a pool at their army: a card for every unit the pool knows, the empty ones too, as the game draws it. nil closes it
function game.show_pool(open) local path = S.root for id in string.gmatch("units_panel/main_units_panel/recruitment_docker/recruitment_options/mercenary_display/mercenary_recruitment_pool_list/list_clip/list_box/template_mercenary_recruitment_entry/listview/list_clip/list_box", "[^/]+") do local at for _, x in ipairs(path.kids) do if x.id == id then at = x end end path = at or component(id, nil, path) end
	find_in(S.root, "mercenary_display").visible = open == true for i = #path.kids, 1, -1 do path.kids[i].kill() end if not open then return end local keys = {} for unit in pairs(S.factions[S.player].pool) do keys[#keys + 1] = unit end table.sort(keys)
	for _, unit in ipairs(keys) do local card = component(unit .. "_mercenary", nil, path) card.stands_for.CcoMainUnitRecord = unit component("unit_icon", nil, card) end end
function game.locked(unit, k) return S.factions[k or S.player].locked[unit] or false end
function game.resource(key, k) return S.factions[k or S.player].resources[key] or 0 end
--- What the effects on a faction add to one bonus value of a unit, through the unit sets it is in: game.modifier("wh_main_dwf_veh_gyrocopter_0", "armour_mod"). upgrades: and those that were bought for this one unit
function game.modifier(unit, bonus, k, upgrades) local f, sets, sum = S.factions[k or S.player], {}, 0 for _, r in ipairs(__all("unit_set_to_unit_junctions", "unit_record", unit)) do if not r.exclude then sets[r.unit_set] = true end end
	local function add(effect, value) for _, r in ipairs(__all("effect_bonus_value_ids_unit_sets", "effect", effect)) do if r.bonus_value_id == bonus and sets[r.unit_set] then sum = sum + value end end end
	for _, key in ipairs(upgrades or {}) do for _, r in ipairs(__all("effect_bundles_to_effects_junctions", "effect_bundle_key", __find("unit_purchasable_effects", key).effect_bundle)) do add(r.effect_key, r.value) end end
	for b in pairs(f.bundles) do if f.custom[b] then for e, x in pairs(f.custom[b]) do add(e, x.value) end else for _, r in ipairs(__all("effect_bundles_to_effects_junctions", "effect_bundle_key", b)) do add(r.effect_key, r.value) end end end return sum end
function game.saved(k) return S.saved[k] end
function game.turn() return S.turn end
function game.play(k) S.player = k end                     -- another faction is played on this screen
--- A player leads this faction from now on, or with false nobody does: a campaign of two players is loaded with other people. What the scripts make of it they make at the load: game.lead(k, true) game.save_and_load()
function game.lead(k, on) local f = S.factions[k] or error("lead: no faction '" .. tostring(k) .. "' in this game", 2) f.human = on ~= false S.humans = {} for _, key in ipairs(S.turn_order) do if S.factions[key].human then S.humans[#S.humans + 1] = key end end
	if #S.humans == 0 then error("lead: then nobody would play", 2) end if not S.factions[S.player].human then S.player = S.humans[1] S.whose = S.player end end
function game.eval(code) return __load("test", code, S.globals)() end
ui = {}
local function on_screen(id) local c = find_in(S.root, id) return c end
function ui.exists(id) return on_screen(id) ~= nil end
function ui.visible(id) local c = on_screen(id) while c do if not c.visible then return false end if c.root then return true end c = c.parent end return false end
function ui.text(id) local c = on_screen(id) if not c then error("ui.text: no component '" .. id .. "'", 2) end return c.texts[at(c)] or "" end
function ui.tooltip(id) local c = on_screen(id) if not c then error("ui.tooltip: no component '" .. id .. "'", 2) end return c.tips[at(c)] or "" end
--- Does the text of a component fit into its box, even one that is `longer` times as long (1.33: room for a translation)? true, or false and what it needs
function ui.fits(id, longer) local c = on_screen(id) if not c then error("ui.fits: no component '" .. id .. "'", 2) end longer = longer or 1
	local w, h = measure(c, c.texts[at(c)] or "", c.w / longer) if not w then error("ui.fits: '" .. id .. "' has no font in state '" .. c.state .. "'", 2) end
	w = math.ceil(w * longer) if w <= c.w and h <= c.h then return true end return false, string.format("%s needs %d x %d, it has %d x %d: %s", id, w, h, c.w, c.h, c.texts[at(c)]) end
function ui.state(id) local c = on_screen(id) if not c then error("ui.state: no component '" .. id .. "'", 2) end return c.state end
function ui.image(id, i) return on_screen(id).images[(i or 0) + 1] end
function ui.box(id) local c = on_screen(id) return c.x, c.y, c.w, c.h end
function ui.children(id) local r = {} for _, k in ipairs((id and on_screen(id) or S.root).kids) do r[#r + 1] = k.id end return r end
function ui.rebuild() for i = #S.root.kids, 1, -1 do S.root.kids[i].kill() end for _, path in ipairs(S.ui) do local c = S.root for part in string.gmatch(path, "[^/]+") do local k for _, x in ipairs(c.kids) do if x.id == part then k = x end end c = k or component(part, nil, c) end end end   -- the game does this after a battle

-- ---------------------------------------------------------------- the tables, for tests of the data
db = { get = function(t, k) return __find(t, k) or error("no row '" .. tostring(k) .. "' in " .. t, 2) end, find = __find, rows = __all, mine = __mine, text = __text }
pack = { has = __has_file, text = __file_text, bytes = __file_bytes }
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
function has(text, part, what) expected = expected + 1 if type(text) ~= "string" or not string.find_lua(text, part, 1, true) then fail((what and what .. ": " or "") .. "expected " .. show(text) .. " to hold " .. show(part)) end end
function fails(fn, part) expected = expected + 1 local good, e = pcall(fn) if good then fail("expected an error" .. (part and " with " .. show(part) or "")) end if part then has(tostring(e), part) end end
function __run(i)
	local t = tests[i]; S = nil; expected = 0
	local good, e = pcall(function() game.start(__defaults) t.fn() end)
	return good, (not good) and tostring(e) or "", S and S.desync or {}, S and S.warnings or {}, expected
end
