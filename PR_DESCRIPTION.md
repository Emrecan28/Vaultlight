## Guard AI (T01, T05, T09, T13, T17)

**What**
- 6-state guard FSM (Patrol, Suspicious, Investigate, Chase, Search, Return), one class per state
- Perception: 90° / 10 m cone, Occluders raycast, light-scaled suspicion meter, hearing via NoiseSystem
- AlertManager radio call (15 m, Tomas hears all), GuardEvents for GameManager/UI
- RelicSpawner PCG (3 of 6, one per wing, seeded, reachability check, backup layout)
- RadioChatter: optional LLM lines with 1.5 s timeout + written fallback, key never in repo
- GuardStateIndicator (? ! meter arc), GuardBarks, debug HUD (F1), scene labels
- Menu: Vaultlight → Build Guard Test Scene
- Tests: 4 EditMode + 8 PlayMode

**How to test**
Vaultlight → Build Guard Test Scene → Play. Test Runner → Run All.

**Checklist**
- [ ] zero console errors/warnings
- [ ] all tests green
- [ ] no key files staged (`git status`)
- [ ] reviewer: Kartal
