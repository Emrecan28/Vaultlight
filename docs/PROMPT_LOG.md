# Vaultlight: Prompt Log

Each significant AI interaction: what was asked, what came back, and what the team checked or changed.
Add your own rows; keep prompts short and paraphrased.

| # | Date | Member | Tool | Prompt (summary) | Output | Verification / changes |
|---|---|---|---|---|---|---|
| 1 | 10.12.2026 | Emrecan | Claude | Implement the guard AI from our midterm package (GDD §5) | 6-state FSM, perception, AlertManager, noise bus, fallbacks | Reviewed against the GDD tables; one class per state enforced |
| 2 | 10.12.2026 | Emrecan | Claude | Raise quality; add systems that make the night dynamic | Heat (AlertDirector), cameras, GuardDirector, relic PCG, LLM radio, debug HUD, scene builder, tests | Scope checked against the course week topics (PCG, LLM NPCs) |
| 3 | 11.12.2026 | Emrecan | Claude (computer use) | Open the project in Unity and make it hand-off ready | Project opened in 6000.3.1f1, compile error fixed, config bug fixed, settings and metas committed | 207 EditMode + 8 PlayMode tests run, all passing |
| 4 | 13.12.2026 | Emrecan | Claude | Teammates get an empty scene on open | Auto-build / open the test scene on first load | Confirmed in a fresh open |
| 5 | 13.12.2026 | Emrecan | Claude + web research | Make it look and feel professional; study similar games | Research (Shadow Tactics, Mark of the Ninja, Splinter Cell lighting); URP look, iso camera, vision cones, noise rings, stealth feedback, dressed museum, demo loop | Play-tested in the editor; spawn fairness and shadow budget fixed |
| 6 | 13.12.2026 | Emrecan | Claude | Make the documentation submission-ready | README, design, technical, team plan, AI usage report | Read and approved by the team before submission |
| 7 | 13.12.2026 | Emrecan | Claude | Add AI depth in my own area only: utility AI, memory, DDA, debug overlay | Hybrid FSM + utility layer, GuardMemory, AdaptiveDifficulty, F2 overlay, 10 new tests, ADVANCED_AI.md | Curves tuned against unit tests; play-tested in editor; 217 EditMode + 8 PlayMode passing |
| 8 | 16.12.2026 | Kartal | Claude (Claude Code) | Implement my tasks K1–K8 on top of Emrecan's AI hooks, with tests | PlayerController, PlayerVisibility, noise, coin/EMP, hiding spots, relic pickup + carry, GameManager (dawn timer, checkpoints, Lockdown exit, score/rank, fallback UI), difficulty presets, scene builder, EditMode + PlayMode tests, museum bot | Compiled in Unity batch mode with zero errors; EditMode 233 / 233 and PlayMode 26 / 26 passing; bot run start → 3 relics → escape → rank S → restart; light tuned (start corner 0.21 → 0.10); 4 bugs found and fixed by the tests (debug.md #1–#4) |
