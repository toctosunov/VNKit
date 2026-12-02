# VNKit technical docs

This folder is where a feature gets specified **before** it gets built. The workflow, going
forward:

1. Write a spec under `docs/features/<slug>.md` describing what's being added, why, the exact API
   surface (new fields/methods/types), the UI it needs, and the edge cases/limitations. Commit and
   push that on its own.
2. Implement it, matching the spec (deviations get called out in the spec's own "Changes during
   implementation" section, not silently). Commit and push that separately.

This keeps a written record of *intent* alongside the code, and lets a spec be reviewed/discussed
before any code exists for it.

## Features

- [`backlog-auto-skip.md`](features/backlog-auto-skip.md) — dialogue backlog, auto-play, skip.
- [`save-load-controller.md`](features/save-load-controller.md) — the controller behind a save/load screen's buttons.
