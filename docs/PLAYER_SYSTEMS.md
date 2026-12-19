# Vaultlight: Player Systems (Kartal)

| | |
|---|---|
| **Owner** | Kartal Yavuz (Gameplay Programmer) |
| **Tasks** | K1–K6 in [TEAM_TASKS.md](TEAM_TASKS.md) and Issue #4 (sneak, hiding locker, lockpicking) |
| **Folders** | `Scripts/Player` (`Vaultlight.Player`), `Scripts/Player/Editor` (`Vaultlight.Player.Editor`), `Tests/Player` |
| **Config asset** | `Config/PlayerConfig_Default` (every player number) |
| **Scene** | none: `Museum.unity` is not touched. Integration is done by Emrecan (see §2) |

---

## 1. How it plugs into the game

Guards and the player never talk to each other directly. Everything goes through the hooks Emrecan exposed, and the player assembly references only `Vaultlight.AI`, `Vaultlight.Presentation` and the Input System:

| Player system | Hook used |
|---|---|
| `PlayerVisibility` | writes `GuardTarget.LightValue` every frame |
| `HidingSpot` | sets `GuardTarget.IsHidden`, implements `IGuardSearchable`, registers in `HidingSpotRegistry` |
| `PlayerNoise`, `SqueakyTile`, `CoinThrower`, `FuseBoxInteractable`, `LockpickTarget` | `NoiseSystem.Emit(position, radius, type, source)` |
| `EmpGadget` | `SecurityCamera.Disable(12)` |
| `FuseBoxInteractable` | `GuardDirector.TriggerPowerOutage` |
| `PlayerCarry` | `RelicVisual.Collected` (fires when `HeistGameManager` collects a relic) |
| `LockpickTarget` | `GuardEvents.PlayerCaught` (a catch cancels picking) |

What the player tells the rest of the game goes out through `PlayerEvents` (static C# events), so the UI and the run manager subscribe without the player knowing them:

| `PlayerEvents` | Use |
|---|---|
| `Toast(message)` | short HUD messages ("No coins left.", "Pin 2/3 set.") |
| `InteractPrompt(text, progress)` | interaction prompt with hold progress (null = hide) |
| `GadgetsChanged(coins, emps)`, `GadgetUsed(name)` | gadget counters, SFX |
| `LockpickStarted(lock)`, `LockpickEnded(lock, success)` | lockpick UI, SFX |

`PlayerController.Current` is the active player. `PlayerController.GameRunning` is false while `Time.timeScale` is 0 (pause menu, results screen), and the gadgets and interactions wait.

## 2. Integration (for Emrecan)

The K7 run loop and the K8 difficulty are already in main (`HeistGameManager`, 3-night campaign, Nebil's UI), so this branch ships the player only. The earlier `GameManager` / dawn timer / exits / difficulty work is kept on the branch `kartal/k7-core-archive` in case any part of it is wanted.

1. Open `Museum.unity`, menu **Vaultlight → Player → Use Real Player In Open Scene (not saved)**. It finds the `GuardTarget` object, removes `DebugPlayerMover` and `SimpleLightSampler`, adds the player components with `PlayerConfig_Default` and the Occluders mask, and makes Karahan's `FuseBox` usable. Nothing is saved; Cmd/Ctrl+Z undoes it.
2. Hiding: add `HidingSpot` to the lockers / crates. Lockpicking: add `LockpickTarget` to a display case or door and drag its glass / door collider into **Blockers**.
3. `HeistGameManager` still reads coins and EMPs from `DebugPlayerMover`; with the real player it can read `PlayerGadgets.Coins` / `Emps` instead (and set them with `SetCounts`).
4. `HeistGameManager` moves the player back to the staff room by setting the transform 1 m above the floor. The player detects such a jump, leaves any hiding spot and settles on the floor without a landing noise, so no change is needed there.
5. Nebil's HUD can subscribe to `PlayerEvents` (prompt, toasts, gadgets, lockpick). Until then `LockpickTarget` draws a small built-in bar (turn off **Draw Fallback UI** later).

## 3. K1 PlayerController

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
| Interact (hide, fuse box, start lockpick / set a pin) | Hold E | Hold A |
| Throw coin | Hold LMB to aim (arc preview), release to throw | Right stick to aim, RT to throw |
| EMP | G | Y |
| Rotate / zoom camera | Q / Tab, mouse wheel | (camera rig) |

## 4. K2 PlayerVisibility

Real light sampling, no light probes needed:

- Three sample points on the body (feet, chest, head). Result = 70 % of the brightest point + 30 % of the average, so a lamp above the head and a spotlight on the feet both count.
- Point and spot lights: smoothstep falloff over the light's range, scaled by intensity (`fullIntensity` 2.5 = fully lit). Spot lights use their inner/outer cone.
- A raycast on the **Occluders** layer from every light to the sample point: walls cast shadow.
- Directional light (moon) counts only where the sky is not blocked.
- Disabled lights (light switches, power outage) and guard flashlights work automatically. The light list refreshes every second.
- The value is smoothed (12/s) and written to `GuardTarget.LightValue`. `PlayerVisibility.ExtraLight` is added on top (0 by default; a dawn phase can raise it so shadows shrink).

| Spot | Value |
|---|---|
| Dark corner (ambient + moon) | ≈ 0.1 |
| Under a museum lamp (2.8 intensity, 7.5 m range) | ≈ 0.9 |
| Lamp behind a wall | ≈ 0.1 |

## 5. K3 Noise

| Source | Radius | NoiseType |
|---|---|---|
| Sneak step | 0 m (silent) | — |
| Walk step | 3 m | Footstep |
| Run step | 8 m | Run |
| Landing from a fall (> 4 m/s) | 6 m | Other |
| Squeaky tile | 6 m (3 m while sneaking) | Other |

Steps are counted by distance covered (stride 1.0 / 1.5 / 2.1 m), not by a timer, so a player stuck against a wall makes no footsteps. `PlayerNoise.Step(gait, position, radius)` fires on every step (also silent ones) for Nebil's surface footstep SFX. The noise rings (`NoiseRingFX`) show the true radius, which is how the "debug circles match radii" check is done.

`SqueakyTile` goes on any floor tile with a trigger-sized footprint; it reacts to the player standing on it (edge-triggered, 0.8 s cooldown).

## 6. K4 Gadgets

| Gadget | Count (Normal) | Effect |
|---|---|---|
| Coin | set by the run manager (`PlayerGadgets.SetCounts`, `AddCoins`) | Arc + landing ring + 7 m noise ring preview; 10 m range; stops at walls and drops; 7 m noise where it lands |
| EMP | set by the run manager | Nearest security camera within 6 m disabled for 12 s; no camera in range = no charge used |

Counts go to the HUD through `PlayerEvents.GadgetsChanged(coins, emps)`. `PlayerEvents.GadgetUsed`, `CoinThrower.CoinLanded` and `EmpGadget.Fired` are there for SFX.

## 7. K5 HidingSpot

- Hold Interact 0.6 s to get in (GDD §4), 0.2 s to get out.
- While inside: `GuardTarget.IsHidden = true`, the body is hidden, movement is off.
- "Invisible unless a guard saw them enter" is enforced by `GuardPerception` (it remembers a player who was visible when they hid).
- `OpenBy(guard)`: a guard in Search opens the nearest spot; if the player is inside they are pulled out in front of the guard ("Got you!").
- Leaving puts the player on the floor in front of the spot without a drop (no landing noise, debug.md #5).
- Setup: add `HidingSpot` to a locker / crate, set the front offset (where the player stands) and optionally the door transform. GDD: at most 6 in the museum.

## 8. Lockpicking (Issue #4)

`LockpickTarget` on a display case or a door.

| Step | What happens |
|---|---|
| Interact | the minigame opens, the player stands still |
| A pick sweeps left and right over a bar | 1.2 sweeps/s |
| Press Interact while the pick is in the gold window | the pin is set; the window moves and shrinks to 85 % |
| Press outside the window | a slip: 3 m noise at the lock (guards can hear it) |
| 3 slips | the lock jams for 5 s, the minigame closes |
| All pins set (3 by default) | the lock opens: **Blockers** are switched off, `Unlocked` and **On Unlocked** fire |
| Move, get caught, or get teleported away | the minigame is cancelled, no penalty |

Every number is on the component (pins 1–6, sweep speed, window width, shrink, slips, noise, jam time), so each lock can be tuned (an easy staff door, a hard vault case). The state (`Needle`, `WindowCenter`, `WindowWidth`, `PinsSet`, `Slips`) is public for the final UI. Clean picking makes no noise at all.

## 9. Carry and fuse box

- `PlayerCarry` shows each collected relic as a small glowing charm circling the player's back, so the player (and the video) can see what is being carried. It listens to `RelicVisual.Collected`, so it works with `HeistGameManager`'s pick-up as it is.
- `FuseBoxInteractable` makes Karahan's `FuseBox` prop usable with the real player: hold E 0.8 s → 4 m noise, power outage, the nearest guard goes to repair it (same as the debug player's F key).

## 10. Tests

| Suite | Tests |
|---|---|
| `Tests/Player/EditMode/PlayerRulesTests` (6) | light falloff and spot cone, dark corner ≈ 0.1, coin arc, PlayerConfig defaults match the GDD |
| `Tests/Player/PlayMode/PlayerSystemsTests` (15) | speeds 1.8 / 3.5 / 6; crouch lowers the body without popping; light under a lamp / in the dark / behind a wall; footstep radii 0 / 3 / 8; landing 6 m; squeaky tile 6 m; coin lands on target with 7 m noise, range clamp 10 m; EMP only in range; hide / leave silently / guard search pulls out; HeistGameManager-style teleport leaves the locker with no landing noise; carry charm on `RelicVisual.Collect`; lockpick: all pins open the case silently, slips make 3 m noise then jam, moving cancels |

Last run (19.12.2026, Unity batch mode, on the latest main `22608a1` + this branch): compile with zero errors, EditMode **263 / 263**, PlayMode **35 / 35** passing (1 skipped by design: Karahan's screenshot capture). The player tests are 6 EditMode and 15 PlayMode; the rest are Emrecan's, Nebil's and Karahan's, and they still pass with the player in the project.

Run them from **Window → General → Test Runner**, or from a terminal:

```
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults play.xml
```

Screenshots from the 16.12 test scene (now on `kartal/k7-core-archive`):

| Start corner (light 0.10) | Relic carried as a charm, 2 m pick-up noise ring |
|---|---|
| ![start](img/kartal_start_dark_corner.png) | ![carry](img/kartal_relic_carry.png) |

## 11. Open points

| Item | Owner |
|---|---|
| Put the real player in `Museum.unity` (§2), read gadgets from `PlayerGadgets` | Emrecan |
| Hiding spots on Karahan's lockers, `LockpickTarget` on chosen cases / doors | Emrecan / Karahan |
| HUD for `PlayerEvents` (prompt, toasts, lockpick bar), then turn off the lockpick fallback bar | Nebil |
| Surface footstep SFX on `PlayerNoise.Step`, lockpick SFX on `PlayerEvents.Lockpick*` | Nebil |
