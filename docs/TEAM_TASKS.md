# Vaultlight: Team Plan & Task Split

| | |
|---|---|
| **Deadline** | 25 December 2026 |
| **Repository** | [github.com/Emrecan28/Vaultlight](https://github.com/Emrecan28/Vaultlight) |
| **Producer** | Emrecan Garip |

## Ownership

| Member | Role | Folders |
|---|---|---|
| Emrecan Garip | Producer · AI Programmer | `Scripts/AI`, `Scripts/Presentation`, `Scripts/Editor` |
| Kartal Yavuz | Player & Game Systems | `Scripts/Player`, `Scripts/Core` |
| Karahan Yüce | Level Design · Art · Lighting | `Scenes/Museum.unity`, `Art/` |
| Muhammed Nebil Arslan | UI · Audio · Integration | `Scripts/UI`, `Audio/` |

**Already delivered:** guard AI, perception, heat, cameras, night events, relic PCG, LLM radio, isometric camera, vision cones, noise rings, stealth feedback, URP look, dressed test museum and a temporary demo loop. Everyone below plugs into this code through the listed hooks.

## Working Agreement

- **Branching:** `feature/<name>-<task>` → pull request to `main` → one review → merge.
- **Ownership:** no one edits another member's folder without a PR.
- **AI transparency:** every AI-assisted file starts with `// AI-assisted: <tool>, <date>; reviewed by <name>` and gets a line in [PROMPT_LOG.md](PROMPT_LOG.md).
- **Updates:** a daily five-line update in the group chat.

---

## Kartal Yavuz: Player & Game Systems
| # | Task | Hook into AI | Done when |
|---|---|---|---|
| K1 | **PlayerController**: walk 3.5 / sneak 1.8 / run 6 m/s, crouch, CharacterController, Input System | — | moves on NavMesh level, no jitter |
| K2 | **PlayerVisibility**: real light sampling (light probes or raycasts to lights) | `GuardTarget.LightValue = v` each frame | shadow ≈ 0.1, lamp ≈ 0.9 |
| K3 | **Noise**: footsteps, landing, squeaky tiles | `NoiseSystem.Emit(pos, 3/8/6, type, gameObject)` | debug circles match radii |
| K4 | **Gadgets**: coin throw (arc + preview), EMP (6 m) | coin: `NoiseSystem.Emit(land, 7, Coin)` · EMP: `SecurityCamera.Disable(12)` | counts shown in HUD |
| K5 | **HidingSpot** (locker, case) | implement `IGuardSearchable`, set `GuardTarget.IsHidden` | guard search opens it |
| K6 | **RelicPickup** + carry | `GuardDirector.Instance.ReportRelicTaken(pedestal)` | 30 s later guard checks |
| K7 | **GameManager**: replaces the temporary `DemoHeistLoop` (score, rank, checkpoints, restart, seed display) | `GuardEvents.PlayerCaught`, `AlertRaised`, `AlertDirector.LevelChanged` (Lockdown closes main exit 20 s), `g.ResetToStart()`, `AlertDirector.Instance.ResetForNewRun()` | full run playable start→rank |
| K8 | Difficulty select (Easy/Normal/Hard config assets) | swap `GuardConfig` on guards | 3 modes feel different |

## Karahan Yüce: Level, Art & Lighting
| # | Task | Hook into AI | Done when |
|---|---|---|---|
| Y1 | **Museum blockout → final** (3 wings, staff room, storage, loading dock) following the `Test_Emrecan.unity` layout and the procedural look in `VaultlightLook` | walls on **Occluders** layer, NavMeshSurface baked | guards patrol all wings |
| Y2 | **Lighting pass**: warm lamps, cold moonlight, clear dark pockets on every route | lamps listed in `GuardDirector._museumLights` | every room has a safe path |
| Y3 | **Light switches** + room triggers | room trigger → `guard.NotifyDarkRoom(center)` | 60 % checks visible in play |
| Y4 | **Fuse box** prop + interaction | `GuardDirector.Instance.TriggerPowerOutage(pos)` | outage + repair works |
| Y5 | **6 pedestals + 3 relic models** (Sun Disk, Glass Crown, Bronze Owl) | fill `RelicSpawner._pedestals` (wing 0/1/2) | 200-seed test still green |
| Y6 | **Camera props** (2–4) + squeaky tiles + pressure plates placement | `SecurityCamera` on each | readable from player view |
| Y7 | Guard models/animations (idle, walk, run, look-around) | Animator reads `NavMeshAgent.velocity` + `GuardBrain.StateId` | no T-pose anywhere |

## Muhammed Nebil Arslan: UI, Audio & Integration

> **Status 17.12:** N1–N6 implemented in `Scripts/UI` and `Scripts/Audio` (placeholder sounds generated in code). Details and the GameManager contract (`IRunInfo`): [UI_AUDIO.md](UI_AUDIO.md). Next: in-editor QA pass, real recorded / CC0 sounds, N7.

| # | Task | Hook into AI | Done when |
|---|---|---|---|
| N1 | **HUD**: relics, coins/EMP, timer, **heat bar** | `AlertDirector.Level`, `.CooldownProgress` | readable at 1080p |
| N2 | **Guard widget** (final look replaces `GuardStateIndicator`; vision cones already exist) | `GuardEvents.StateChanged`, `guard.Meter` | ? ! arc pulse at 0.4/1.0 |
| N3 | **Subtitles / toasts** for barks, radio and night events | `GuardEvents.Bark`, `GuardDirector.NightEvent` | max 2 lines, 3 s |
| N4 | **Adaptive music**: 4 layers by heat + chase stinger | `AlertDirector.LevelChanged`, `GuardEvents.AlertRaised` | smooth crossfades |
| N5 | **SFX**: steps by surface, coin, EMP, fuse, camera beep, heartbeat (meter > 0.6) | `NoiseSystem.NoiseEmitted`, `SecurityCamera.Triggered` | mixer groups + ducking |
| N6 | **Menus**: main, difficulty, pause, rank screen (score breakdown + seed) | GameManager events | gamepad + mouse |
| N7 | **Integration owner**: merges, weekly build, final video (see design §10) | — | build runs on a clean PC |

## Emrecan Garip: Producer & AI (remaining)
| # | Task |
|---|---|
| E1 | Review & merge all PRs touching AI hooks |
| E2 | Tune configs (Easy/Normal/Hard) after the first full playtest |
| E3 | 2 playtests (18.12, 22.12) with 3 outside players, fill playtest sheet |
| E4 | Prompt log + AI report section of the final document |

## Milestones
| Date | Goal |
|---|---|
| 14.12 | K1-K3, Y1, N1 merged; full blockout playable with real player |
| 18.12 | All gadgets, relics, HUD, music v1 → **Playtest 1** |
| 22.12 | Art/light final, menus, rank → **Playtest 2** |
| 24.12 | Bug-fix only, build + video |
| 25.12 | Submit |
