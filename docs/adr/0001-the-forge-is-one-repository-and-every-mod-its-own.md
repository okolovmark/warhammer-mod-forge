# The forge is one repository and every mod its own

2026-12-30, accepted.

The two mods that exist (vc-morghasts, unlimited-mercenaries) are repositories of their own on GitHub, each with a copy of its own
PowerShell tools that drifted apart. The tools now live once, in the forge. A mod is a folder under `mods/` with its own repository,
ignored by the forge, as the addons repository sits inside a project of nixodoo-copier-template.

Rejected: one repository for everything (a mod could not be shared or released alone); a copier template that stamps the tools into
every mod (they would drift apart again, and an improvement would have to be pulled into each).
