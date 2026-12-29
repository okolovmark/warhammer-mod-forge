# The engine is C# and reads the game itself

2026-12-30, accepted.

The machine has the .NET SDK and no Python; RPFM and the Assembly Kit are not installed. PowerShell read tables byte by byte and took
minutes where C# takes seconds. So the engine is one C# program with two outside parts: the community's table schema (RPFM's
`schema_wh3.ron`, MIT, turned into `engine/schema/schema.txt`) and MoonSharp, a Lua interpreter. Everything else comes from the
installed game: tables, texts, models, scripts, the script documentation.

Build code of a mod is C# too, because a mod with parts is a program that writes tables. A mod of a few rows needs none: `db/*.tsv`.

Rejected: RPFM's command line (another install, no checks of the kind we want); guessing layouts by brute force as before (it once gave
a layout that parsed and was wrong).
