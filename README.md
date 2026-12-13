# Vaultlight

One-night museum heist stealth game · Unity 6.3 LTS (6000.3.1f1) · Game Studio: AI in Game Development (final project)

**Team:** Emrecan Garip (Producer, AI) · Kartal Yavuz (Player & Systems) · Karahan Yüce (Level & Art) · Muhammed Nebil Arslan (UI, Audio, Integration)

| Read first | |
|---|---|
| [docs/FINAL_DESIGN.md](docs/FINAL_DESIGN.md) | what we are building for the final |
| [docs/TEAM_TASKS.md](docs/TEAM_TASKS.md) | who does what, hooks, deadlines |
| [README_GuardAI.md](README_GuardAI.md) | guard AI module, API, tests |

## Start
1. Clone, open the folder with **Unity 6.3 LTS (6000.3.1f1)** from Unity Hub (Add → Add project from disk).
2. Menu **Vaultlight → Build Guard Test Scene**, press Play.
3. Branch per task: `feature/<name>-<task>`, PR into `main`.

## Status (11.12.2026)
- Opens clean in **Unity 6.3 LTS (6000.3.1f1)**, zero errors/warnings.
- Tests: **207 EditMode + 8 PlayMode, all green**.
- `ProjectAutoSetup` sets Force Text, visible meta files and the `Occluders` layer on every machine automatically.
- `Test_Emrecan.unity` is not in git: it is built and opened automatically the first time the project opens (or use **Vaultlight → Build Guard Test Scene**). Then press Play.

## Look & feel (13.12.2026)
Built on what makes stealth readable in Shadow Tactics and Mark of the Ninja:
- **3/4 iso camera** (Q/Tab rotate, wheel zoom, look-ahead, shake on catch); W is always "up the screen".
- **Floor vision cones** clipped by walls, bright near zone, colour = guard state.
- **Noise rings** show exactly how far every sound travels.
- **Hidden/visible** is never a guess: visor glow, ground ring, vignette + desaturation in shadow, HUD tag.
- **URP night look**: ACES, warm bloom on lamps, cold moonlight, grain; marble/parquet/carpet, paintings with picture lights (light pools = danger), display cases, columns, rope barriers, loading dock exit.
- **Full demo run** (temporary until GameManager): steal relics, get caught → staff room, escape → rank screen.
