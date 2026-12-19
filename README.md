<div align="center">

# VAULTLIGHT

**A one-night museum heist where light is your enemy and every guard shows what it is thinking.**

**Team Pixel Forge** · Isometric 3D stealth · Unity 6.3 LTS (URP) · LLM night dispatcher · Game Studio: AI in Game Development, Final Project

![Vaultlight gameplay](docs/img/gameplay_noise.jpg)

</div>

---

## Overview

Vaultlight is a short-session stealth game set in the Halden City Museum after closing time. The player slips in through the staff room, steals up to three relics and escapes through the loading dock. Three night guards patrol the wings. They see, hear, radio each other and react to an escalating museum alert level.

The project is built around one question: **can stealth AI be both challenging and perfectly readable?** Every system therefore has two halves: the AI that makes the decision and the feedback that makes that decision visible to the player.

| | |
|---|---|
| **Genre** | Isometric stealth / heist |
| **Engine** | Unity 6.3 LTS (6000.3.1f1), Universal Render Pipeline |
| **Session** | 8–12 minutes, replayable (seeded relic layouts) |
| **Team** | Pixel Forge: Emrecan Garip · Kartal Yavuz · Karahan Yüce · Muhammed Nebil Arslan |
| **Course** | Game Studio: AI in Game Development, Final (25.12.2026) |

## Gameplay

<table>
<tr>
<td width="50%"><img src="docs/img/gameplay_hall.jpg" alt="Central hall"></td>
<td width="50%"><img src="docs/img/gameplay_spotted.jpg" alt="Spotted by a guard"></td>
</tr>
<tr>
<td><sub>Central hall: marble, columns and a guard on patrol. The player is hidden in shadow (blue ring).</sub></td>
<td><sub>Spotted: the vision cone turns red, the guard radios the others and the museum alert rises to <i>Wary</i>.</sub></td>
</tr>
</table>

**Core loop:** observe patrols → move through shadows → distract → steal → escape → rank.

| Mechanic | How it works |
|---|---|
| **Light = visibility** | Detection speed scales with the light on the player (0.25× in shadow, 1× in full light). Lamps, picture lights and moonlight create readable light pools. |
| **Sound** | Walking, running, coins and switches emit noise with a fixed radius. Guards inside the radius investigate. |
| **Vision cones** | Each guard's cone is drawn on the floor, clipped by walls. The near zone detects faster. Colour shows the guard's state. |
| **Museum alert (heat)** | Calm → Wary → Alarmed → Lockdown. Each alert makes all guards faster and sharper. Quiet time lowers it. |
| **Security cameras** | Sweep, track the player in light and call the two nearest guards. An EMP disables a camera for 12 s. |
| **Night events** | Coffee breaks open timed gaps. The fuse box causes a power outage. A missing relic is checked 30 s after theft. |
| **Gadgets** | 3 coins (distraction), 2 EMPs, hiding spots. |
| **Rank** | Score from relics, ghost bonus, time, alerts and catches → S / A / B / C. |

### Controls

| Key | Action | Key | Action |
|---|---|---|---|
| `WASD` | Move (camera-relative) | `Left click` | Throw coin |
| `Ctrl` | Sneak (silent) | `E` | EMP nearby camera |
| `Shift` | Run (loud) | `F` | Fuse box (when near) |
| `H` | Hide / unhide | `Q` / `Tab` | Rotate camera |
| `Mouse wheel` | Zoom | `F1` / `F2` | AI panel / AI overlay |
| `Esc` / `Start` | Pause menu | | |

## AI Systems

| System | Summary |
|---|---|
| **Guard FSM** | Six states (Patrol, Suspicious, Investigate, Chase, Search, Return), one class per state, 0.5 s anti-flicker. |
| **Perception** | 90° / 10 m sight cone, line-of-sight raycast against an `Occluders` layer, light-weighted suspicion meter, hearing via a decoupled noise bus. |
| **Coordination** | Radio calls within 15 m. One guard (Tomas) answers every call. |
| **Alert Director** | Global heat that scales speed, view distance and forgetfulness. |
| **Guard Director** | Coffee breaks, power outages and delayed relic checks so that no two nights are the same. |
| **Procedural relics** | 3 of 6 pedestals, never two in one wing, reachability-checked, seeded, with a fixed backup layout. |
| **LLM night dispatcher (AI mode)** | When you are spotted, Claude Haiku reads the situation and orders a free guard to search a room or block the exit. Validated, async, with a rule-based fallback. See below. |
| **Utility AI layer** | Noise reactions scored (Investigate / Ignore / Radio a colleague) with response curves, fatigue and per-guard personality. |
| **Guard memory** | Sighting hotspots that fade over time; hunch detours; false-alarm tracking. |
| **Adaptive difficulty** | DDA scalar (0.85–1.15) nudged by catches, alerts and calm streaks; eased, clamped, fair. |
| **AI debug overlay** | F2 shows paths, last known positions, memory and every utility decision with its scores. |
| **Fail-safes** | Stuck detection and warp, unreachable targets, partial paths, null waypoints, offline LLM. |

Full technical reference: **[docs/TECHNICAL.md](docs/TECHNICAL.md)** · Advanced AI: **[docs/ADVANCED_AI.md](docs/ADVANCED_AI.md)**

## Design References

| Game | What we took | Where it lives |
|---|---|---|
| *Shadow Tactics: Blades of the Shogun* | Floor vision cones with a dangerous near zone; isometric camera | `VisionConeRenderer`, `IsoCameraRig` |
| *Mark of the Ninja* | Every audible noise is drawn as a ring; hidden vs. visible is never a guess | `NoiseRingFX`, `StealthFeedback` |
| *Splinter Cell* (Clint Hocking's lighting talk) | Realistic lighting can hurt stealth readability → no ambient occlusion, dark wall caps, clear light pools | `VaultlightLook`, scene builder |
| *Monaco*, *Invisible Inc.* | Short heist runs, scoring and rank for replay | `DemoHeistLoop` |

## Run the Build (clean Windows PC)

1. Unzip `PixelForge_Final_Build.zip`.
2. Optional, for the cloud AI: put `vaultlight_api_key.txt` (one line, an Anthropic API key) **next to `Vaultlight.exe`**. It is included only in the private Uzem upload.
3. Run `Vaultlight.exe`. No Unity, no installs. Without the key file or internet the game plays to the end with the rule-based dispatcher.

## The AI Feature: LLM Night Dispatcher

**Key setup.** Put a key in `vaultlight_api_key.txt` next to `Vaultlight.exe`: a free Google AI Studio key (https://aistudio.google.com/apikey, uses Gemini Flash) or an Anthropic key (`sk-ant-…`, uses Claude Haiku). The game picks the provider from the key. With no key it runs the rule-based fallback.

| | |
|---|---|
| **What it does** | When a guard spots you or a camera fires, the dispatcher (a cloud LLM) gets the rooms, the free guards and where you were seen, and orders **one guard** to `search_room` or `guard_exit`. That guard really walks there, so the next minute of play changes. |
| **Model** | Claude Haiku (`claude-haiku-5-5`), Anthropic Messages API (cloud) |
| **Trigger** | Player spotted (chase start) or a security camera alarm; 15 s cooldown, 20 calls per run |
| **Code decides** | Reply must be JSON with a known guard, an allowed action and a known room. The radio line is cut to 12 words and word-filtered. Anything else is rejected. |
| **Fallback** | No key, no internet, a 4 s timeout or a rejected reply → rule-based plan (nearest guard searches; if relics are missing, guard the exit). The game never waits. |
| **Waiting state** | The call is async; "DISPATCH thinking..." pulses on screen and the spotter radios in. |
| **Key** | `vaultlight_api_key.txt` next to the .exe (or env var `ANTHROPIC_API_KEY`). Git-ignored; never in the repository. |
| **Measured** | Latency, tokens and cost per call → `%USERPROFILE%/AppData/LocalLow/<company>/Vaultlight/vaultlight_ai_metrics.csv`; live in the F2 overlay |

Code: `Scripts/AI/LLMDispatcher.cs`, `Scripts/AI/MuseumRooms.cs` · Tests: `Tests/EditMode/DispatcherTests.cs`.

## Open the Project

1. Install **Unity 6.3 LTS (6000.3.1f1)**.
2. Clone and choose **Hub → Add → Add project from disk**. Main scene: `Assets/_Project/Scenes/Museum.unity`.
3. Press **Play**. `GameSceneSetup` adds any missing runtime system (directors, dispatcher, game manager, UI) automatically.

**Packages:** Universal RP 17.3, AI Navigation 2.0, Input System, uGUI, Test Framework.

## Highlights (final build)

| Feature | What you see |
|---|---|
| **3-night campaign** | Each night guards are faster and see farther, dawn comes earlier, you get one fewer catch and need one more relic |
| **LLM night dispatcher** | Claude Haiku sends a guard to a room or the exit when you are spotted; validated in code, rule-based fallback |
| **LLM morning newspaper** | The end screen shows tomorrow's front page, written live about your run (relics, alarms, catches, time); template headlines without a key |
| **Caught cam** | Slow motion, camera close-up, shake and a red flash naming the guard who caught you |
| **Heist replay map** | Your path through the museum and every alarm, drawn on the end screen |
| **Cinematic main menu** | Searchlight sweeps, drifting dust, flickering neon title, animated menu entries |
| **Real player kit** | Sneak, run, coin throw, EMP, lockers to hide in, lockpicking minigame (Kartal) |

## Known Bugs

| Issue | Workaround |
|---|---|
| The cloud dispatcher needs internet and a key; without them it always uses the fallback | Intended (A3) |
| Point-light shadows are off for performance; only guard flashlights cast shadows | — |
| Characters use simple primitive or blocky rigs; no facial animation | — |

## Quality

| Check | Result |
|---|---|
| Compile | Zero errors in 6000.3.1f1 |
| EditMode tests | 217 / 217 passing (perception, 200-seed relic layout, chatter filter, utility AI, memory, DDA) |
| PlayMode tests | 8 / 8 passing (hearing, range, chase + catch, walls, light, null waypoint, unreachable noise, radio range) |
| Code style | One class per file, assembly definitions per layer, every AI-assisted file carries an `AI-assisted:` header |

## Repository Layout

```
Assets/_Project/
  Scripts/AI/            Guard brain, perception, directors, relic PCG, LLM chatter   (Vaultlight.AI)
  Scripts/Presentation/  Camera, vision cones, noise rings, stealth feedback, relics   (Vaultlight.Presentation)
  Scripts/UI/            HUD, guard widgets, subtitles, menus, rank screen             (Vaultlight.UI)
  Scripts/Audio/         Adaptive music, SFX, procedural placeholder sounds            (Vaultlight.Audio)
  Scripts/AIDebug/       Test player, light sampler, demo heist loop, debug HUD        (Vaultlight.AI.Debug)
  Scripts/Editor/        Scene builder, URP look, project auto-setup                   (Vaultlight.AI.Editor)
  Tests/                 EditMode + PlayMode
docs/                    Design, technical reference, team plan, AI usage
```

## Documentation

| Document | Contents |
|---|---|
| [Final Design](docs/FINAL_DESIGN.md) | Pillars, loop, systems, scoring, difficulty, demo script |
| [Technical Reference](docs/TECHNICAL.md) | Architecture, FSM, fail-safes, APIs, tuning |
| [Advanced AI](docs/ADVANCED_AI.md) | Utility AI, guard memory, dynamic difficulty, debug overlay |
| [UI & Audio](docs/UI_AUDIO.md) | HUD, guard widget, subtitles, menus, rank screen, adaptive music, SFX |
| [Team Plan](docs/TEAM_TASKS.md) | Roles, tasks, integration hooks, milestones |
| [AI Usage Report](docs/AI_USAGE.md) | How AI tools were used, verified and logged |

## Team

| Member | Role |
|---|---|
| **Emrecan Garip** | Producer · AI Programmer |
| **Kartal Yavuz** | Player & Game Systems |
| **Karahan Yüce** | Level Design · Art · Lighting |
| **Muhammed Nebil Arslan** | UI · Audio · Integration |
