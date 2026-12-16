# Vaultlight: Progress (Kartal)

| Date | Done | Next | Problems |
|---|---|---|---|
| 16.12.2026 | K1–K8: PlayerController, PlayerVisibility, footstep/landing/squeaky-tile noise, coin + EMP, hiding spots, relic pickup + carry, GameManager (dawn timer, checkpoints, Lockdown exit, score/rank, pause, restart, fallback UI), Easy/Normal/Hard presets, `Test_Kartal.unity` builder, EditMode + PlayMode tests, museum bot | Emrecan reviews the PR (E1) and adds public setters so `AIBridge` can go; Nebil hooks the HUD/menus to `GameEvents` and turns off the fallback UI; Karahan adds a main exit and the final fuse box; Playtest 1 on 18.12 | Museum bot test leaked its scene into later tests (fixed, debug.md #1); start corner light 0.21 instead of 0.1 (fixed, #2); test floor not synced at high frame rate (fixed, #3); 6 m landing noise after every checkpoint teleport (fixed, #4). Final: build OK, EditMode 233 / 233, PlayMode 26 / 26, bot rank S |
