# Vaultlight · Guard AI module

**Owner:** Emrecan Garip (Producer, AI Programmer) · **Branch:** `feature/emrecan-guard-fsm`
**Unity:** 6.3 LTS (6000.3.1f1), Built-in RP · **Packages:** AI Navigation, Input System, Test Framework

Covers task board **T01, T05, T09, T13, T17** plus the AI parts of the GDD:
6-state guard FSM, perception (sight cone + light value + hearing), radio call, PCG relic placement,
LLM radio chatter (nice-to-have) and every fallback in GDD §5.

---

## 1. Five-minute start
1. Copy `Assets/_Project/...` into the project (keep the folders).
2. Make sure **AI Navigation**, **Input System** and **Test Framework** are installed (Package Manager).
3. Menu **Vaultlight → Build Guard Test Scene**.
   This creates `Scenes/Test_Emrecan.unity`, the `Occluders` layer, `Config/GuardConfig_Default.asset`, bakes the NavMesh and places 3 guards, 7 lamps, 6 pedestals, a debug player, camera and HUD.
4. Press **Play**.

| Key | Action |
|---|---|
| WASD | move (walk 3.5 m/s, noise 3 m) |
| Ctrl / Shift | sneak (silent) / run (noise 8 m) |
| Left click | throw coin (noise 7 m, range 10 m) |
| H | hide / unhide (test hiding rule) |
| R | reset all guards |
| F1 | AI debug panel |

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

## 3. Files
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

## 4. Contract for the team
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

## 6. LLM radio chatter (optional)
Off unless a key exists. Key from env var `ANTHROPIC_API_KEY` or `secrets.json` next to `Assets/`:
```json
{ "anthropicApiKey": "sk-ant-..." }
```
`secrets.json` **must** be in `.gitignore` (see `gitignore_additions.txt`). 1.5 s timeout, 12-word cap, word filter, 20 calls per run, written fallback always used on failure. Budget cap 5 USD in the provider dashboard.

## 7. Tests
Window → General → Test Runner → EditMode / PlayMode → Run All. Expected: all green.
Tip for the prompt log: break `TryMoveTo` (remove the `PathPartial` check) and `NullWaypoint`/`ShelfCoin` tests must fail. Then they count as kept tests.
