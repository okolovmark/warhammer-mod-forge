---
name: publish
description: "Release a mod to the Steam Workshop: version, changelog, description, preview, commit and push, `forge publish`, and what follows. Use only when the user asks for a release or says деплой."
---

# Release

Only on the user's word in this session. "Деплой" means all of it: commit to master, push, publish.

1. `./forge gate <slug>` says "ready to publish". Anything shut is work, not a question to the user.
2. `CHANGELOG.md`: the version, what changed for a player. The change note of the Workshop is its short form, in English.
3. `WORKSHOP.txt` (Steam's BBCode, 8,000 bytes at most), in this order: what it is in two sentences; what is inside, as a list; how to
   use it; DLC; compatibility and saves; known limits; credits. True for this version: numbers come from the build, not from memory.
   No promise of what is not in the pack. Say what was not tested.
4. `preview.png`: 512x512 or 1024x1024, under 1 MB, readable at thumbnail size. `./forge shot` gives the pictures. More pictures for the
   page lie in `screenshots/` as `.jpg` or `.png`, under 1 MB each, in the order of their names: `--first` sends them along, an update
   does not. The page says which are drawn and which are from the game.
5. Commit and push in the mod's own repository. The message says why.
6. `./forge publish <slug> "<change note>"`. Steam must run, signed in as the owner. The first time `--first` makes a new item, private:
   the user looks at the page and makes it public. Its id lands in `mod.json`: commit that, and `released.txt`.
   The forge writes the present time into the header of the upload: the launcher marked a pack without a real time as outdated after a
   patch (Unlimited Mercenaries, 2026-10). Whether it also marks a real time from before the patch is not known.
7. Only the text of the page has to change, and no run is open: `./forge page <slug>` sends `WORKSHOP.txt` alone, asks the user first, and leaves the mod there as it is. While a run is open it refuses: the text may
   speak of what is not released.
8. Read the page back in the browser: version, description, preview. Tell the user the link.

`released.txt` holds the keys a player's save may contain. The `saves` rule keeps them alive in every later version: a unit that was
released is never deleted, only taken out of recruitment.
