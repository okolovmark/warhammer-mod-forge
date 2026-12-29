# {{title}}: acceptance cases

One `## C<n> Title` each, with `- kind:`, `- steps:` and `- expect:`. Kind `pack`: the judge checks it on the built pack.
Kind `game`: only a person playing can see it.

## C1 The script loads in a new campaign and in a loaded one
- kind: pack
- steps: Start a campaign with the mod. Save it and load it again.
- expect: The script starts both times without an error.

## C2 The mod is switched on in the game
- kind: game
- steps: Switch the mod on in the mod manager. Start a new campaign. Then load a campaign that was started without the mod.
- expect: Both campaigns load. `forge log {{slug}}` finds the script loaded and no crash.
