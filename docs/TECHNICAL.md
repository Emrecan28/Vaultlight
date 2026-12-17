# Vaultlight: Technical Reference

| | |
|---|---|
| **Engine** | Unity 6.3 LTS (6000.3.1f1), Universal Render Pipeline 17.3 |
| **Packages** | AI Navigation 2.0, Input System 1.17, Test Framework, URP |
| **Assemblies** | `Vaultlight.AI` (no package deps) · `Vaultlight.Presentation` · `Vaultlight.AI.Debug` · `Vaultlight.AI.Editor` · tests |
| **Owner** | Emrecan Garip (AI Programmer) |

This document covers the guard AI, the systems around it (heat, cameras, night events, relic PCG, LLM chatter), the presentation layer that makes the AI readable, and the editor tooling.

---

## 1. Quick Start

1. Open the project in Unity 6.3 LTS. `ProjectAutoSetup` enables URP, Force Text serialization, visible meta files and the `Occluders` layer.
2. If no scene is open, the test scene is built and opened automatically. Otherwise use **Vaultlight → Build Guard Test Scene**.
3. The builder creates the museum, bakes the NavMesh, places 3 guards, 3 cameras, lights, props, 6 pedestals, the player, camera, HUD and directors.
4. Press **Play**. Controls are listed in the [README](../README.md#controls).

## 2. Architecture
```mermaid
flowchart LR
  Player[Player<br/>GuardTarget] -- light value --> Perc
  Player -- NoiseSystem.Emit --> Noise[NoiseSystem]
  Noise -- hears --> Brain
  subgraph Guard
    Perc[GuardPerception<br/>cone · raycast · meter] --> Brain[GuardBrain<br/>6-state FSM]
    Brain --> Ind[GuardStateIndicator<br/>? ! meter arc]
    Brain --> Barks[GuardBarks]
  end
  Brain -- Chase --> Alert[AlertManager<br/>radio 15 m] --> Brain
  Alert --> Chatter[RadioChatter<br/>LLM + fallback]
  Brain -- GuardEvents --> GM[GameManager · UI · Audio]
```
Player and guards never reference each other. Everything goes through `GuardTarget`, `NoiseSystem`, `AlertManager` and `GuardEvents`.

### FSM (GDD §5)
| State | Behaviour | Exits |
|---|---|---|
| Patrol | waypoint loop, 2 s pause, looks left/right | meter ≥ 0.4 → Suspicious · noise/radio → Investigate |
| Suspicious | stops, turns to point, "?" | meter 1 → Chase · meter 0 → Patrol · after 3 s ≥ 0.4 → Investigate |
| Investigate | walks to point, looks 4 s | sees player → Chase · done → Return |
| Chase | 6.5 m/s, "!", radios others, −200 score event | touch → caught · lost 3 s → Search |
| Search | 3 random NavMesh points ≤ 8 m + opens 1 hiding spot | sees → Chase · 20 s → Return |
| Return | back to nearest waypoint, 30 s faster patrol | arrived → Patrol |

### Fallbacks (GDD §5 table)
| Failure | Detection | Fallback | Code |
|---|---|---|---|
| Stuck | < 0.2 m in 3 s | next waypoint, 3rd try warp | `GuardBrain.CheckStuck` |
| Target off NavMesh | `SamplePosition` 2 m fails | look from here, Return | `InvestigateState` |
| Partial path (Test 2 bug) | `PathPartial` | skip / treat as unreachable | `GuardBrain.TryMoveTo` |
| Null waypoint (Test 2 bug) | null in list | filtered in Awake | `GuardBrain.Awake` |
| Sees through walls | raycast on Occluders only | – | `GuardPerception` |
| State flicker | – | 0.5 s minimum time per state | `GuardBrain.ChangeState` |
| Unreachable pedestal | NavMesh path from start | pedestal removed, backup layout | `RelicSpawner` |
| LLM slow / offline / no key | 1.5 s timeout | written lines | `RadioChatter` |

## 3. Source Files
```
Scripts/AI/                 runtime (asmdef Vaultlight.AI, no package deps)
  GuardBrain  GuardPerception  GuardConfig  GuardTarget
  NoiseSystem  AlertManager  GuardEvents  HidingSpotRegistry
  GuardBarks  GuardStateIndicator  RadioChatter  RelicSpawner
  States/  Patrol Suspicious Investigate Chase Search Return
Scripts/AIDebug/            test-only helpers (asmdef Vaultlight.AI.Debug)
  DebugPlayerMover  SimpleLightSampler  DebugCameraFollow  GuardDebugHUD
Scripts/Editor/             GuardTestSceneBuilder (menu)  GuardSceneLabels
Tests/EditMode/             perception math · relic PCG (200 seeds) · chatter filter
Tests/PlayMode/             8 FSM tests: noise, range, chase+catch, wall, light, null WP, shelf coin, radio
```

## 4. Integration Contract
| Who | What to call |
|---|---|
| **Kartal** – PlayerVisibility | `GetComponent<GuardTarget>().LightValue = value; // 0..1 every frame` (then remove `SimpleLightSampler`) |
| **Kartal** – movement / coin / switch | `NoiseSystem.Emit(pos, radius, NoiseType.Run, gameObject);` walk 3 · run 8 · coin 7 · switch 4 · pickup 2 |
| **Kartal** – GameManager | `GuardEvents.PlayerCaught += g => { catches++; MoveToCheckpoint(); };` · `GuardEvents.AlertRaised += _ => alerts++;` · on restart: `foreach (var g in AlertManager.Guards) g.ResetToStart();` |
| **Kartal / Karahan** – HidingSpot | implement `IGuardSearchable`, `HidingSpotRegistry.Register(this)` in OnEnable, set `GuardTarget.IsHidden` |
| **Karahan** – level | walls on **Occluders** layer · room trigger calls `guard.NotifyDarkRoom(center)` when a should-be-lit room is dark · fill `RelicSpawner` pedestals (wing 0/1/2) |
| **Nebil** – UI / audio | `GuardEvents.StateChanged` (icons, stingers) · `guard.Meter` (arc) · `GuardEvents.Bark` (subtitles / voice clips) · `GuardStateIndicator` can be swapped for the final widget |

## 5. Tuning
All numbers are in `GuardConfig` (one asset, or one per guard). Personalities are on `GuardBrain`:

| Guard | Wing | Speed × | Pause × | Hears all radio |
|---|---|---|---|---|
| Ilse | West | 1.2 | 0.6 | – |
| Tomas | Central | 1.0 | 1.0 | ✔ |
| Brann | East | 0.8 | 1.5 | – |

## 6. LLM Radio Chatter (optional)
Off unless a key exists. Key from env var `ANTHROPIC_API_KEY` or `secrets.json` next to `Assets/`:
```json
{ "anthropicApiKey": "sk-ant-..." }
```
`secrets.json` is already listed in `.gitignore`. 1.5 s timeout, 12-word cap, word filter, 20 calls per run, written fallback always used on failure. Budget cap 5 USD in the provider dashboard.

## 7. Presentation Layer

Advanced AI layers (utility decisions, memory, DDA, F2 overlay) are documented in [ADVANCED_AI.md](ADVANCED_AI.md).


| Component | Responsibility | Reference |
|---|---|---|
| `IsoCameraRig` | 52° pitch, 32° FOV near-orthographic framing, look-ahead follow, Q/Tab 90° rotation, zoom, shake | Shadow Tactics, Desperados III |
| `VisionConeRenderer` | Per-frame fan mesh (48 rays) clipped by `Occluders`; near zone brighter; colour from state and meter | Shadow Tactics viewcone |
| `NoiseRingFX` | Pooled expanding rings at the true noise radius, coloured by noise type | Mark of the Ninja |
| `StealthFeedback` | Visor glow, ground ring, vignette and saturation driven by light; heat tint; hit-stop and shake on catch | Mark of the Ninja ("transparent stealth") |
| `CharacterBob` | Procedural bob, sway and lean until skeletal animation lands | — |
| `RelicVisual` | Procedural relics (Sun Disk, Glass Crown, Bronze Owl) with their own light | — |
| `VaultlightLook` (editor) | Creates the URP asset, the night post-processing profile, procedural textures and materials | — |

The presentation layer only **reads** AI state (`GuardBrain.StateId`, `Meter`, `GuardEvents`, `NoiseSystem`). The AI assembly has no dependency on it, so the AI can be tested headless.

## 8. Tests
Run them from **Window → General → Test Runner → EditMode / PlayMode → Run All**.

| Suite | Count | Covers |
|---|---|---|
| EditMode | 246 | Detection fill-rate maths; relic layout over 200 seeds (one relic per wing, deterministic, impossible layout → null); LLM line filter; utility decisions, memory, DDA; UI/audio (29): scoring and ranks, timer format, subtitle queue, guard widget rules, music layers, heartbeat, footstep surfaces, difficulty cycle |
| PlayMode | 8 | Noise in / out of range; lit player → alert + catch; wall blocks sight; dark vs. lit fill speed; null waypoint; unreachable noise; radio range |

**Last run:** 17.12.2026, all 254 passing (246 EditMode + 8 PlayMode) in 6000.3.1f1, batch mode.

Each test was checked against a deliberately broken implementation. For example, removing the `PathPartial` check in `TryMoveTo` makes the null-waypoint and shelf-coin tests fail. A test is only kept if it catches that kind of regression.
