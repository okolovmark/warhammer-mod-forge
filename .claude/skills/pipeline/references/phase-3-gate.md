# Phase 3: Quality gate

In this order. A blocking result goes back to a fresh `dev` with a brief, then the gate starts again from the top.

1. **`./forge qc <slug>`**: check (every rule over the built pack), test (the scripts in the simulated campaign, the data), mutate.
   - A warning is fixed, or accepted in `mod.json` with a reason that says why it is right.
   - A survivor gets a test that states the broken rule. Where nobody could see a difference: a line in `tests/mutants.txt`,
     `<id> equivalent: <why>`. A survivor the plan is silent on is a question to the user.
   - A number the plan promises gets a mutant of its own there: `row:land_units:<key>:<column>=<value>`.
2. **`./forge conflicts <slug>`**: what the user's other mods change too. An overlap is named to the user and in the description.
3. **Review.** Spawn `review`: "Review the mod run of <slug>. The plan's intent: <two sentences>. Changed on purpose: <list or none>."
   When it ends, its findings are in `./forge gate <slug>`.
4. **Verify.** One `verify` agent for each CRITICAL and MAJOR finding, all in one message, the finding's line as it stands plus the
   slug. REFUTED drops it. PLAUSIBLE keeps a CRITICAL shut and lets a MAJOR pass, named in the report. CONFIRMED is fixed.
5. **The judge, last**, once nothing above blocks. Spawn `judge` with exactly:

       Judge the acceptance of a mod run.
       mod: <slug>

   A failed case is fixed like a finding. A hidden scenario that failed comes back as a visible case: fix it when it is a real fault,
   and tell the user when it is not what they asked for (`holdoutBlocks` in forge.json decides whether it blocks).
   A case that is `not-run` needs a tool or a clearer case: mend that, never talk the judge into a pass.

Report: `Gate: check <...> · tests <n> · mutants <k of n> · review <...>, verified <...> · <the JUDGE line>`.
