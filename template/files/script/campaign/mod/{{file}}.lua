-- {{title}}
local function start()
	out("{{PREFIX}}: {{slug}} is running")
end

cm:add_first_tick_callback(start)
