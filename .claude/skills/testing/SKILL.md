---
name: testing
description: "Tests of a WARHAMMER III mod without the game: the simulated campaign (factions, treasury, pools, saves, events, timers, screen), tests of the tables and unit cards, acceptance cases, mutants. Use when writing or judging tests, and for the judge's own scripts."
---

# Testing a mod

`tests/*.lua` run against the **built pack**: `./forge test <slug>`. Each `test(name, fn)` starts in a fresh campaign with the mod's
scripts loaded and the first tick done. Put the case into the name: `test("[C3] a full garage refuses", ...)`.

```lua
local DWARF = { faction = "wh_main_dwf_dwarfs", treasury = 20000 }

test("[C2] research takes gold and turns", function()
	game.start(DWARF)
	game.click("dwk_open"); game.click("dwk_dev_2")
	eq(game.treasury(), 18500)
	game.end_turn(3); game.save_and_load()
	eq(game.saved("dwk_done_gun"), true)
end)

test("[C5] the bomber outflies the copter in armour, not in speed", function()
	eq(card("dwk_bomber").armour, 120)
	ok(card("dwk_bomber").speed < card("wh_main_dwf_veh_gyrocopter_0").speed)
end)
```

## What there is

| Call | Does |
|---|---|
| `game.start{ faction=, treasury=, turn=, dlc={}, others={}, humans={}, new_game=, screen={w,h}, ui={"a/b/c"} }` | a new campaign; `ui` are component paths that exist before the mod |
| `game.click(id)`, `game.wait(seconds)`, `game.end_turn(n)`, `game.save_and_load()` | play |
| `game.event(name, { faction = ... })` | fire an event; the fields become methods of the context |
| `game.hire(unit)` | takes one from the pool into the army and fires `UnitTrained`; `game.faction().army` is a list of { key, rank, hp, upgrades } |
| `game.build(key, [faction], [camp])`, `game.raze(key)` | a building in a region of its own, or in a slot of the army's camp (Malakai's ship) |
| `game.select(n)` | the player chooses the n-th unit of `game.faction().army` in the army panel (0 the general, nil nothing): card `LandUnit <n>`, which stands for the unit (`GetContextObjectId("CcoCampaignUnit")` is its number), in the state `selected`, and the menu `button_group_unit` over it |
| `game.guard(unit)`, `game.leaderless(unit)`, `game.borrow(unit)` | a unit in the garrison, in a force without a general, or in an army that an ally has lent |
| `game.muster([faction])` | one more army with a general of its own; it answers with the list of its units, which is like `game.faction().army` |
| `game.besiege(units, on)` | the army with these units (`game.faction().army`, or the list of `game.muster`) stands in a town: `true` under siege, `false` in peace, nothing out in the field, where it has no `garrison_residence()` |
| `game.faction(k).income = 300` | what a faction earns a turn before the upkeep of its armies, parts of single units included: `faction:net_income()` is what is left, and it is in the treasury when that faction's turn begins. Without it money stands still and `net_income()` is 0 |
| `game.locked(unit, [faction])` | the reason an ordinary recruitment is locked with, or `false`, for the computer's factions too |
| `game.lead(faction, on)` | a player leads it from the next load on, or with `false` the computer: other people load a campaign of two players. What a player owns is `game.faction(k).dlc[flag] = true`, also changed before a load |
| `game.character{ agent=, rank=, skills={[key]=points}, points=, faction=, lent=, also= }` | a character on the map, in `faction:character_list()`; it answers with him, and `cm:add_skill` changes his `skills`, a moment later. `also` names a second faction whose list has him too |
| `game.battle(true)` | a battle is pending: `cm:model():pending_battle():is_active()`. The scripts of the campaign start anew after every battle, before its armies are sorted out |
| `game.grants_train("now")` | `UnitTrained` comes for a unit that a script grants, within the call or `"later"`; without it never. What the game does nobody has seen |
| `game.show_pool(true)` | the hire panel of a pool: a card `<unit>_mercenary` for every unit it knows, the empty ones too, which stands for its kind (`GetContextObject("CcoMainUnitRecord"):Call("Key")`); without `true` it closes |
| `game.treasury([faction])`, `game.pool([faction])`, `game.saved(key)`, `game.turn()`, `game.faction(key).bundles` | look |
| `game.calls`, `game.log`, `game.desync`, `game.warnings` | documented calls the simulator only records; `out()` lines; model changes from a click |
| `game.on_every_machine({ faction=A, humans={B} }, fn)` | plays `fn` on the machine of every player and compares treasury, pools, bundles and saved values |
| `game.play(faction)`, `ui.rebuild()` | another faction on this screen; the screen rebuilt as after a battle |
| `ui.exists/visible/text/state/tooltip/image/box/children(id)` | the screen |
| `db.get/find(table, key)`, `db.rows(table, column, value)`, `db.mine(table)`, `db.text(key)`, `pack.has(file)`, `pack.text(file)`, `pack.bytes(file)`, `card(unit)` | the data as the game merges it; `bytes` is for what is no text (a model, a movement): `string.byte` and `string.sub` read it |
| `ok(v, what)`, `eq(got, want, what)`, `near(got, want, by)`, `has(text, part)`, `fails(fn, part)` | expectations |

A new campaign opens as in the game: first tick, then `WorldStartRound` and the player's `FactionTurnStart` with turn 1. A loaded one runs
the first tick only. `game.desync` names changes of the model made from a click or after asking for the local faction; an empty list is
no proof, `on_every_machine` is. A test without an expectation counts as failed: it proves nothing.

The simulator holds every call against the game's own documentation: a wrong number or type of arguments, an unknown method, a dead
component, a state a layout does not have, a picture that is not there and a value a save cannot keep are errors at the script's line.
What it does not simulate it records in `game.calls`. When a mod needs more of the game, extend `engine/lua/sim.lua` from the
documentation and add a self test. **A simulator that is kinder than the game is a bug**: when the game did something it does not,
teach it that first.

It has no battle. What a unit does in a fight is a card, a `kind: game` case, or both.

## A test is worth something when

1. it reaches the line it is about (the right faction, enough gold, the panel open);
2. it fails without the change: run it once before;
3. its expectation can fail: not on a default nothing changed, not on what the test itself wrote.

## Mutants

`./forge mutate <slug>` breaks the scripts one token at a time and runs the tests. The first run of a big mod takes many minutes, later ones a fraction: it remembers which test
killed what. `./forge test <slug> --times` names the slowest tests. A survivor is a rule no test checks. Answer each one:

- the plan states the rule: write the test that states it;
- the plan is silent: ask the user, then write the case and the test;
- no player could see the difference: a line in `tests/mutants.txt`: `M1a2b3 equivalent: <why>`.

A promise in numbers gets a row mutant in the same file: `row:land_units:dwk_bomber:morale=1`.

## Cases

`CASES.md` is the contract with the user, in the words of a player. One `## C<n> Title` each with `- kind: pack|game`, `- steps:` and
`- expect:`. A case says what is seen, never how it is built. Every pack case needs a test, and the judge checks it again on its own.
