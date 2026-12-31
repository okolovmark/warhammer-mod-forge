# Scripts run in a simulated campaign held to the game's documentation

2026-12-30, accepted.

Nobody but the user can start the game, and a round of build, install, load and click costs them minutes. So a mod's scripts run in a
small campaign of our own (`engine/lua/sim.lua`): factions, treasury, pools, saves, events, timers, the screen.

The danger of a simulator is that it is kinder than the game. Three things work against it: every call is checked against the
signatures Creative Assembly documents, in number and type; what the simulator does not know is an error and never a silent nil; what
the documentation knows but the simulator does not do is recorded for the test to see. Where the game did something the simulator did
not, the simulator is fixed first.

Rejected: running the game's own script library on top of faked engine calls (thousands of engine functions to fake); no tests of
scripts, only the play test (errors in a click would be found by players).

2027-01-01, added: `test` and `mutate` share their work out to processes (`engine/Crew.cs`), not to threads. MoonSharp numbers every value from one static
counter, and with twelve threads the cores waited for that one number: 34 s alone, 24 s with two, 22 s with twelve. `mutate` keeps in `build/killers.tsv` which test killed
which mutant and tries that one first; the verdict is always a new one.
