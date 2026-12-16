# Vaultlight: Player & Game Systems (Kartal)

| | |
|---|---|
| **Owner** | Kartal Yavuz (Gameplay Programmer) |
| **Tasks** | K1 to K8 in [TEAM_TASKS.md](TEAM_TASKS.md) |
| **Folders** | `Scripts/Player` (`Vaultlight.Player`), `Scripts/Core` (`Vaultlight.Core`), `Scripts/Core/Editor` (`Vaultlight.Core.Editor`), `Tests/Gameplay` |
| **Test scene** | `Assets/_Project/Scenes/Test_Kartal.unity`, built by **Vaultlight → Build Kartal Test Scene (real player + GameManager)** |
| **Config assets** | `Config/PlayerConfig_Default`, `Config/RunConfig_Default`, `Config/Difficulty_Easy/Normal/Hard`, `Config/GuardConfig_Easy/Hard` |

---

## 1. How it plugs into the AI

Guards and the player never talk to each other directly (Technical Plan, midterm package). Everything goes through the hooks Emrecan exposed:

| Player / run system | AI hook used |
|---|---|
| `PlayerVisibility` | writes `GuardTarget.LightValue` every frame |
| `HidingSpot` | sets `GuardTarget.IsHidden`, implements `IGuardSearchable`, registers in `HidingSpotRegistry` |
| `PlayerNoise`, `SqueakyTile`, `CoinThrower`, `RelicPickup`, `FuseBoxInteractable` | `NoiseSystem.Emit(position, radius, type, source)` |
| `EmpGadget` | `SecurityCamera.Disable(12)` |
| `RelicPickup` | `GuardDirector.Instance.ReportRelicTaken(pedestal)` |
| `GameManager` | listens to `GuardEvents.PlayerCaught`, `GuardEvents.AlertRaised`, `AlertDirector.LevelChanged`, `GuardDirector.NightEvent`; calls `GuardBrain.ResetToStart()`, `AlertDirector.ResetForNewRun()`, `AdaptiveDifficulty.ResetForNewRun()`, `RadioChatter.ResetForNewRun()`, `RelicSpawner.Spawn()` |
| `DifficultyApplier` | swaps the `GuardConfig` on every guard, sets the heat cooldown (see §9) |

Core never references the Player assembly: the GameManager talks to the player through the `IRunPlayer` interface (`RunPlayer.Current`). The dependency direction is `Player → Core → AI / Presentation`.

## 2. K1 PlayerController

| Item | Value (PlayerConfig) |
|---|---|
| Sneak | 1.8 m/s, crouched (body scaled to 72 %; the capsule keeps its size) |
| Walk | 3.5 m/s |
| Run | 6.0 m/s |
| Acceleration | 30 m/s² (no jitter, no ice) |
| Gravity | −20 m/s² |

- `CharacterController` movement, camera-relative: W is always "up the screen", whatever way the iso camera is rotated (`IsoCameraRig.Yaw`).
- Sneaking (hold Ctrl / gamepad B, or toggle with C / L3) crouches. Running cancels the crouch toggle.
- `CharacterController.minMoveDistance` is 0, so grounding and footsteps stay correct at any frame rate.
- `Landed(fallSpeed)` event feeds the landing noise.
- Input System actions are built in code in `PlayerInputReader` (keyboard + mouse and gamepad schemes, GDD §3 controls table). `PlayerInputReader.Bot` lets tests and demo bots drive the player.

### Controls

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD / arrows | Left stick |
| Sneak (silent, crouched) | Hold Left Ctrl, or C to toggle | Hold B, or L3 to toggle |
| Run (loud) | Hold Left Shift | Hold LT |
| Interact (steal, hide, fuse box) | Hold E | Hold A |
| Throw coin | Hold LMB to aim (arc preview), release to throw | Right stick to aim, RT to throw |
| EMP | G | Y |
| Pause | Esc | Start |
| Rotate / zoom camera | Q / Tab, mouse wheel | (camera rig) |

## 3. K2 PlayerVisibility

Real light sampling, no light probes needed:

- Three sample points on the body (feet, chest, head). Result = 70 % of the brightest point + 30 % of the average, so a lamp above the head and a spotlight on the feet both count.
- Point and spot lights: smoothstep falloff over the light's range, scaled by intensity (`fullIntensity` 2.5 = fully lit). Spot lights use their inner/outer cone.
- A raycast on the **Occluders** layer from every light to the sample point: walls cast shadow.
- Directional light (moon) counts only where the sky is not blocked.
- Disabled lights (light switches, power outage) and guard flashlights work automatically. The light list refreshes every second.
- The value is smoothed (12/s) and written to `GuardTarget.LightValue`. At dawn `DawnTimer.PlayerLightBonus` is added (shadows shrink).

| Spot | Value |
|---|---|
| Dark corner (ambient + moon) | ≈ 0.1 |
| Under a museum lamp (2.8 intensity, 7.5 m range) | ≈ 0.9 |
| Lamp behind a wall | ≈ 0.1 |

## 4. K3 Noise

| Source | Radius | NoiseType |
|---|---|---|
| Sneak step | 0 m (silent) | — |
| Walk step | 3 m | Footstep |
| Run step | 8 m | Run |
| Landing from a fall (> 4 m/s) | 6 m | Other |
| Squeaky tile | 6 m (3 m while sneaking) | Other |

Steps are counted by distance covered (stride 1.0 / 1.5 / 2.1 m), not by a timer, so a player stuck against a wall makes no footsteps. `PlayerNoise.Step(gait, position, radius)` fires on every step (also silent ones) for Nebil's surface footstep SFX. The noise rings (`NoiseRingFX`) show the true radius, which is how the "debug circles match radii" check is done.

Squeaky tiles in the test scene: the west, east, storage and dock doorways.

## 5. K4 Gadgets

| Gadget | Count (Normal) | Effect |
|---|---|---|
| Coin | 3, +1 per stolen relic | Arc + landing ring + 7 m noise ring preview; 10 m range; stops at walls and drops; 7 m noise where it lands |
| EMP | 2 | Nearest security camera within 6 m disabled for 12 s; no camera in range = no charge used |

Counts go to the HUD through `GameEvents.GadgetsChanged(coins, emps)`. `GameEvents.GadgetUsed`, `CoinThrower.CoinLanded` and `EmpGadget.Fired` are there for SFX.

## 6. K5 HidingSpot

- Hold Interact 0.6 s to get in (GDD §4), 0.2 s to get out.
- While inside: `GuardTarget.IsHidden = true`, the body is hidden, movement is off.
- "Invisible unless a guard saw them enter" is enforced by `GuardPerception` (it remembers a player who was visible when they hid).
- `OpenBy(guard)`: a guard in Search opens the nearest spot; if the player is inside they are pulled out in front of the guard ("Got you!").
- Test scene: 6 spots (GDD max 6): staff lockers, west display case, east display case, south display case, storage crates, dock crate.

## 7. K6 RelicPickup and carry

- Every relic the `RelicSpawner` creates gets a `RelicPickup` (the GameManager installs it in the spawner's factory, and tags prefab relics too when Karahan's models are assigned).
- Hold Interact 1.0 s. On pick-up: 2 m noise, `GuardDirector.ReportRelicTaken(pedestal)` (a guard checks the empty pedestal 30 s later), `GameEvents.RelicCollected`.
- The GameManager counts it, moves the checkpoint to the pick-up position and gives +1 coin.
- `PlayerCarry` shows each carried relic as a small glowing charm circling the player.

## 8. K7 GameManager

| Rule | Value (RunConfig) |
|---|---|
| Dawn timer | 8:00; dawn phase in the last 2:00 (ambient ×2.2, lamps ×1.3, +0.25 light on the player) |
| Catches | 3rd catch ends the run; before that the player returns to the last relic pick-up (checkpoint) with the relic, frozen 1 s |
| Exit | Loading dock opens with at least 1 relic (FINAL_DESIGN §4) |
| Lockdown | Main exit sealed 20 s, loading dock stays open |
| Score | Relic +1000, ghost +1500, +5/s under 10 min, unused gadget +100, alert −200, caught −500 |
| Rank | S ≥ 4500, A ≥ 3500, B ≥ 2500, C |

- States: `None → Playing ⇄ Paused → Won / Lost` (`GameEvents.StateChanged`).
- `StartRun()` / `RestartRun()` resets in place: guards `ResetToStart()`, heat, adaptive difficulty, radio budget, new relic seed, timer, exits, player gadgets and carry. No scene reload.
- `RunResult` holds everything the rank screen needs, including a line-by-line breakdown and the seed.
- **Fallback UI**: until Nebil's HUD and menus land, the GameManager draws a simple IMGUI HUD (relics, coins/EMP, chances, alerts, dawn timer, heat bar, toasts, interaction prompt with hold progress), the pause menu, the difficulty picker and the rank screen. Turn off **Fallback UI** on the GameManager when the real UI is in. Everything the fallback shows comes from public properties and `GameEvents`, so the real UI can read the same data.

### Events for UI and audio (`Vaultlight.Core.GameEvents`)

| Event | Use |
|---|---|
| `StateChanged(old, new)` | pause menu, rank screen |
| `RunStarted`, `RunEnded(RunResult)` | reset HUD, rank screen |
| `RelicCollected(RelicInfo)` | relic counter, toast |
| `GadgetsChanged(coins, emps)` | gadget counters |
| `CatchesChanged(catches, max)` | catch icons |
| `InteractPrompt(text, progress)` | interaction prompt |
| `Toast(message)` | subtitles / toasts (also forwards `GuardDirector.NightEvent`) |
| `DawnStarted`, `MainExitLocked(bool)` | music, warnings |

## 9. K8 Difficulty

| | Easy | Normal | Hard |
|---|---|---|---|
| GuardConfig | `GuardConfig_Easy` (speeds ×0.85) | `GuardConfig_Default` | `GuardConfig_Hard` (speeds ×1.15) |
| Coins / EMPs | 5 / 3 | 3 / 2 | 2 / 1 |
| Heat cooldown | 30 s | 45 s | 70 s |

- `DifficultyApplier` runs before the guards' `Awake` (execution order −1000) and on every change; the choice is saved in `PlayerPrefs` (`DifficultySelection`).
- The picker is shown before the first run and on the pause and rank screens.
- **Request for Emrecan (E1)**: `GuardBrain._config` and `AlertDirector._cooldown` are private, so `AIBridge` sets them by reflection in one small file. Two public setters (`GuardBrain.SetConfig`, `AlertDirector.Cooldown`) would let us delete that file.

## 10. Tests

| Suite | Tests |
|---|---|
| `Tests/Gameplay/EditMode/GameplayRulesTests` | score table, rank thresholds, failed run has no rank, light falloff and spot cone, dark ≈ 0.1, coin arc, PlayerConfig and RunConfig defaults match the GDD, difficulty assets ordered Easy < Normal < Hard |
| `Tests/Gameplay/PlayMode/PlayerAndRunTests` | speeds 1.8 / 3.5 / 6; crouch toggle lowers the body without popping; light under a lamp / in the dark / behind a wall; footstep radii 0 / 3 / 8; landing 6 m; squeaky tile 6 m; coin lands on target with 7 m noise, range clamp 10 m; EMP only in range; hide / leave / guard search pulls out; steal relic → escape → rank; exit closed without a relic; checkpoint and third catch; Lockdown seals main exit only; pause and restart; dawn phase then loss; difficulty swaps GuardConfig, gadgets and heat cooldown |
| `Tests/Gameplay/PlayMode/MuseumRunBotTest` | loads `Test_Kartal.unity`, picks Normal, checks the start corner is dark, steals all 3 relics, escapes, checks rank and seed, restarts; prints `#BOT PASS` lines and saves two screenshots to `Logs/BotShots/` when a GPU is present |

Last run (16.12.2026, Unity batch mode): EditMode **233 / 233**, PlayMode **26 / 26** (8 of them Emrecan's guard tests). Bot output:

```
#BOT PASS start (Normal)
#BOT light at start 0.10 (dark staff-room corner)
#BOT PASS relics 3/3, catches 0, alerts 0
#BOT PASS rank S score 8275 seed 1058539957 time 5.0s
#BOT PASS restart
```

| Start corner (light 0.10) | Relic stolen, carried charm, 2 m pickup noise ring |
|---|---|
| ![start](img/kartal_start_dark_corner.png) | ![carry](img/kartal_relic_carry.png) |

Run them from **Window → General → Test Runner**, or from a terminal:

```
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults play.xml
```

## 11. Open points

| Item | Owner |
|---|---|
| Public setters instead of `AIBridge` reflection | Emrecan (E1) |
| Final FuseBox prop replaces the temporary `FuseBoxInteractable` | Karahan (Y4) |
| Final HUD / menus replace the fallback UI (turn off "Fallback UI") | Nebil (N1, N6) |
| Main exit in the final museum: add an `ExitZone` with **Main Exit** on | Karahan (Y1) |
| Surface footstep SFX on `PlayerNoise.Step` | Nebil (N5) |
