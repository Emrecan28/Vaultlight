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
| 8 | 17.12.2026 | Nebil | Claude | Build my parts from the midterm GDD and the team plan (N1–N6): HUD, guard widget, subtitles, adaptive music, SFX, menus, rank screen | `Vaultlight.UI` + `Vaultlight.Audio` assemblies, code-built uGUI, procedural placeholder audio, `IRunInfo` contract for the GameManager, 29 EditMode tests, UI_AUDIO.md | Written without a Unity editor: syntax-checked only. To do: open in 6000.3.1f1, run the tests, play the QA checklist in UI_AUDIO.md §7 |
| 9 | 17.12.2026 | Nebil | Claude Code (local) | Open the UI/audio branch in Unity 6000.3.1f1, fix compile errors, run all tests | Batch-mode compile: 0 errors, no code changes needed | 246 EditMode + 8 PlayMode tests run in batch mode, all passing. Still to do: QA checklist in UI_AUDIO.md §7 in Play mode |
| 8 | 18.12.2026 | Emrecan | Claude (+ computer use) | Pull all members' work into main, fix what is wrong, do what the final brief requires | Merged UI/audio and level branches; LLM night dispatcher (A1–A7); lose states; scene integration pass; build menu; credits; README per brief; Museum tests fixed | Compiled in 6000.3.1f1; 257 EditMode tests passing; Museum played: menu → game → dispatcher fallback → pause; Windows build produced |
