# Checks read the built pack and learn from vanilla

2026-12-30, accepted.

`forge check` opens the pack as the game would and never looks at the sources: what is wrong in the pack is wrong for the player,
however it got there. How strict a rule is comes from the game's own data. A reference that vanilla always keeps blocks; one that
vanilla itself breaks in places only warns; a word is odd when vanilla never uses it; a number is a note when it lies outside
everything vanilla has. Installed Workshop mods that work are the second yardstick: a rule that blocks them is wrong.

Every rule has a mod in `forge selftest` that breaks it, and a test that fails when a rule has none.

A warning is not waved through: it is fixed or accepted in `mod.json` with a reason, and an acceptance that matches nothing any more is
a finding itself.
