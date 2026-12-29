# Phase 4: Play, docs, release, closure

1. **Play test.** On the user's word `./forge install <slug>` puts the pack into the game (the game must be closed) and lists the game
   cases. The user plays. Then `./forge log <slug>`: scripts loaded, the game's own table check, crashes since the install.
   Ask for each game case what they saw, one question with the cases as options. Record their words:
   `./forge case <slug> C7 passed "user: <their words>"`. A failed one goes back to phase 2 with a case or a test that shows it first.
2. **Docs**, from what the mod is, not from memory: `README.md` (what it does, how it works, known limits), `CHANGELOG.md`,
   `WORKSHOP.txt` (the `publish` skill has its form). Pictures for the page: `./forge shot`, or screenshots of the user.
3. **Release**, only when the user says so ("деплой"): the `publish` skill. Commit and push first, then publish.
4. **Closure.** Every fact that cost work goes into `knowledge/`. A decision that is hard to turn back, surprising and a real trade-off
   becomes a record in `docs/adr/`. Open threads go to the user as a list, each a choice: now, later, drop. `./forge run <slug> end`.

End with: what the player gets, the gate line, the link, what is open.
