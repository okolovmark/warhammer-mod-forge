# Gates are code, and acceptance is judged apart

2026-12-30, accepted. Follows records 0011, 0012 and 0014 of nixodoo-copier-template.

A model that wrote a mod is a poor judge of it, and a rule in a text is forgotten in a long session. So:

- **A verdict belongs to the code it saw.** Every step stores the hash of the mod's sources. A later change of one byte voids it.
- **The judge never sees the sources.** It gets the slug, checks the built pack and records each case. Hooks refuse it the sources, the
  tests and git, and refuse everybody else the recording. The closing line is counted from the records, not taken from its words.
- **Hidden scenarios** are written after the plan and before the code, by an agent that returns only their number. They advise until
  their worth is proven (`holdoutBlocks` in `forge.json`).
- **The judge runs last**, on code that check, tests, mutants and review no longer block.
- **One question starts a run**, and only the user's answer to it opens the code. There is no limit on fix rounds.
- **`forge publish` refuses** while anything is shut, and asks once more when nothing is.

The guard is against an honest model that is in a hurry, not against one that hunts for a way around: everything runs under one user.

**Tried once, 2026-12-30.** A demo mod paid a one-time grant at every load, with a test named after the case that could not see it. Check,
tests and mutants were all green. The reviewer found the fault, the empty test and a multiplayer fault nobody had planted. The judge,
without the sources, failed the case, found tables a cloned unit had lost, and failed two hidden scenarios, as it should. What a
machine can see of all that has become rules since: values saved and never read, lost tables, local factions in multiplayer, tests
without an expectation.

What was left out of the model's pipeline: mother and child sessions, tickets and the kb server. A mod has one owner and no tracker;
`BRIEF.md`, `CASES.md` and `knowledge/` carry what must outlive a session. If runs grow too long for one session, 0009 there shows how
to split them.
