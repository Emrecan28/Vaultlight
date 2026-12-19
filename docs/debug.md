# Vaultlight: Debug Log (Kartal)

Real bugs found while building K1–K8, with what fixed them.

---

## 1. Museum bot test leaked its scene into every later PlayMode test

| | |
|---|---|
| **When I** | ran all PlayMode tests in batch mode (`-runTests -testPlatform PlayMode`) |
| **I expected** | each test in `PlayerAndRunTests` to run in its own small test world |
| **But** | after `MuseumRunBotTest` the run slowed to a crawl; later tests reported museum guards ("alerts 1, caught 1" in the dawn test) and some waited until the 180 s timeout |
| **Output Log** | `[GameManager] Run ended: Dawn broke. Score 0, rank -, relics 0, alerts 1, caught 1` inside a test that has no guards |
| **My prompt** | "The bot test passes but the next tests see museum guards. Why?" |
| **The fix** | the bot loaded `Test_Kartal.unity` with `LoadSceneMode.Single`, so the museum replaced the test runner's scene and stayed loaded. It now loads the museum **additively**, remembers the `Scene`, and unloads it in `[UnityTearDown]` (also resets `Time.timeScale`, because the rank screen pauses time and `WaitForSeconds` never ends at time scale 0). |
| **Did it work?** | Yes for the scene leak. The next run then hung in the dawn test: the run ended (timeScale 0) while the test was inside `WaitForSeconds`. That wait now uses unscaled time. After both fixes the full PlayMode suite runs in one pass. |

**Gotcha:** a PlayMode test that loads a real scene must load it additively and unload it in TearDown; a test that can end the run must put `Time.timeScale` back to 1.

## 2. Start corner read as "lit" (0.21 instead of about 0.1)

| | |
|---|---|
| **When I** | ran the museum bot and printed the player's light value at the start position |
| **I expected** | about 0.1 in the dark staff-room corner (GDD: shadow ≈ 0.1) |
| **But** | `#BOT light at start 0.21` |
| **Output Log** | `#BOT light at start 0.21 (dark staff-room corner)` |
| **My prompt** | "Start corner should be about 0.1, why 0.21?" |
| **The fix** | two things added light everywhere: the moon (directional weight 0.25 × intensity 0.35 ≈ 0.09 on every open spot) and a soft falloff that let the dim staff-room lamp 5.6 m away still add 0.09. Moon weight is now 0.12 and the falloff is smoothstep squared (bright pools, quick drop into shadow). Under a lamp stays ≈ 0.9. |
| **Did it work?** | Yes: see the bot line in the PlayMode log after the change (bot asserts < 0.2). |

## 3. Sneak test: speed 0, a 6 m noise, squeaky tile silent

| | |
|---|---|
| **When I** | ran the PlayMode tests in batch mode (very high frame rate, about 0.3 ms per frame) |
| **I expected** | sneaking to move at 1.8 m/s silently, walking over a squeaky tile to squeak |
| **But** | sneak speed measured 0 m/s, sneaking produced a 6 m noise, the squeaky tile never fired, and the escape test ran out of frames |
| **Output Log** | diagnostic test, frame by frame: `f0 pos(0.00, 1.00, 0.00)` → `f1 pos(0.00, 1.58, 0.00)`, then `grounded False` and later `LANDED fall 4.64` + `noise Other r6` |
| **My prompt** | "Log position, gait, grounded and capsule size every frame while sneaking." then "List every collider under the start point." |
| **The fix** | the collider list showed `Cube (BoxCollider) y0.50`: the test's own floor, still a 1 m cube at the origin. New colliders keep their creation transform until the next physics step, and at 0.3 ms per frame that step had not run yet, so the player stood on the "cube", walked off it and "landed" (6 m noise). The test SetUp now calls `Physics.SyncTransforms()`. Tests that waited a fixed number of frames now wait in seconds. Not a game bug: in a real scene the floor is in place from the start. |
| **Did it work?** | Yes: all PlayMode tests pass (see PROGRESS.md). |

**Gotcha:** after creating or moving colliders in a test, call `Physics.SyncTransforms()` before anything moves on them; wait in seconds, not frames.

## 4. A 6 m landing noise at the checkpoint after every catch

| | |
|---|---|
| **When I** | was checking the landing noise while working on #3 |
| **I expected** | a catch to put the player back at the checkpoint quietly |
| **But** | `GameManager` teleported to `checkpoint + 1 m up`; the player fell 1 m (about 6.3 m/s) and the landing made a 6 m noise right at the checkpoint, which could call a guard straight back |
| **Output Log** | landing test: `teleport must not make a landing noise` (failing before the fix) |
| **My prompt** | "Teleports should not count as falls." |
| **The fix** | `PlayerController.TeleportTo` snaps the position to the ground (feet + skin width) and sweeps the controller down without a `Landed` event. A short probe under the feet also backs up `isGrounded`. While there, crouch became a posture only (body scaled, sneak speed) instead of resizing the CharacterController at runtime, and `minMoveDistance` is 0 (Unity's recommended value). |
| **Did it work?** | Yes: the landing test checks both "teleport = no noise" and "real 3 m fall = 6 m noise". |

**Gotcha:** teleports (checkpoints, restarts) should snap to the ground, never drop the player.

## 5. Leaving a locker, or being caught while hidden, made a 6 m noise

| | |
|---|---|
| **When I** | moved my player onto the latest main (19.12) and wrote a test that copies how `HeistGameManager` sends the player back after a catch |
| **I expected** | leaving a hiding spot and being sent back to the staff room to be silent, and the player to be out of the locker |
| **But** | `HidingSpot` put the player 1 m above the floor in front of the locker, so every exit was a 1 m fall: a 6 m landing noise right next to the locker. `HeistGameManager` sets the transform directly (also 1 m up), which skipped my `TeleportTo`: the player fell again, and a hidden player stayed "inside" the locker while standing in the staff room |
| **Output Log** | new assertions `stepping out of the locker is silent` and `a catch teleport takes the player out of the locker` (written before the fix) |
| **My prompt** | "Make the player safe for the way HeistGameManager moves it, without touching HeistGameManager." |
| **The fix** | `ExitHiding` snaps to the floor and settles the controller (no drop). `PlayerController` remembers its last position; a jump of more than 3 m in one frame is treated as a teleport: it leaves the hiding spot, keeps the new position, settles on the floor, no landing event. |
| **Did it work?** | Yes: both assertions pass (PlayMode 35 / 35 on the latest main). |

**Gotcha:** other scripts will move the player by its transform. Detect big jumps instead of trusting that everyone calls `TeleportTo`.

## 6. Three player tests failed only when run after the museum tests

| | |
|---|---|
| **When I** | ran the whole PlayMode suite on the latest main (19.12) |
| **I expected** | the same results as on 16.12 |
| **But** | run speed 5.08 instead of 6, the dark corner 0.25 instead of ≈ 0.1, and the squeaky tile test silent. All three passed on their own |
| **Output Log** | `mode 2 Expected: 6.0d +/- 0.25d But was: 5.08`, `dark ~0.1 ... But was: 0.2538`; fixture order in the results: `GuardFsmTests → MuseumSceneTests → PlayerSystemsTests` |
| **My prompt** | "Which fixture runs before mine, and does it unload its scene?" |
| **The fix** | `MuseumSceneTests` (Karahan) loads `Museum.unity` with `LoadSceneMode.Single` and never unloads it, so the museum's lamps, moon and floor were still there during my tests. Same kind of bug as #1. I did not change Karahan's test; my fixture now creates a fresh empty scene in every SetUp and unloads every other scene first. |
| **Did it work?** | Yes: PlayMode 35 / 35 (1 skipped by design) on the latest main. |

**Gotcha:** PlayMode tests share one process: a test that loads a scene must unload it, and a test that needs an empty world should make one itself.
