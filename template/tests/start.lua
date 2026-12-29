-- Each test starts in a fresh campaign. game, ui, db, pack and card are described in the `testing` skill.
local function running()
	for _, line in ipairs(game.log) do if line == "{{PREFIX}}: {{slug}} is running" then return true end end
	return false
end

test("[C1] the script starts in a new campaign", function() ok(running(), "the start line in the log") end)

test("[C1] the script starts again after a load", function()
	for i = #game.log, 1, -1 do game.log[i] = nil end
	game.save_and_load()
	ok(running(), "the start line in the log")
end)
