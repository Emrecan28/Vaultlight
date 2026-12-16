<div align="center">

# VAULTLIGHT

**A one-night museum heist where light is your enemy and every guard shows what it is thinking.**

Isometric 3D stealth · Unity 6.3 LTS (URP) · AI-driven guards · Game Studio: AI in Game Development — Final Project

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
| **Team** | Emrecan Garip · Kartal Yavuz · Karahan Yüce · Muhammed Nebil Arslan |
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

Real player (`Test_Kartal.unity`, see [Player & Game Systems](docs/PLAYER_SYSTEMS.md)):

| Key | Action | Key | Action |
|---|---|---|---|
| `WASD` | Move (camera-relative) | Hold `LMB` | Aim coin (arc preview), release to throw |
| `Ctrl` / `C` | Sneak, crouched (silent) | `G` | EMP nearby camera |
| `Shift` | Run (loud) | Hold `E` | Steal relic / hide / fuse box |
| `Esc` | Pause | `Q` / `Tab`, wheel | Rotate / zoom camera |
| Gamepad | Left stick, B sneak, LT run, A interact, right stick + RT coin, Y EMP, Start pause | `F1` / `F2` | AI panel / AI overlay |

## AI Systems

| System | Summary |
|---|---|
| **Guard FSM** | Six states (Patrol, Suspicious, Investigate, Chase, Search, Return), one class per state, 0.5 s anti-flicker. |
| **Perception** | 90° / 10 m sight cone, line-of-sight raycast against an `Occluders` layer, light-weighted suspicion meter, hearing via a decoupled noise bus. |
| **Coordination** | Radio calls within 15 m. One guard (Tomas) answers every call. |
| **Alert Director** | Global heat that scales speed, view distance and forgetfulness. |
| **Guard Director** | Coffee breaks, power outages and delayed relic checks so that no two nights are the same. |
| **Procedural relics** | 3 of 6 pedestals, never two in one wing, reachability-checked, seeded, with a fixed backup layout. |
| **LLM radio chatter** | Optional Claude Haiku lines (1.5 s timeout, 12-word cap, word filter, 20 calls per run) with written fallback lines. The game never waits for it. |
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

## Getting Started

1. Install **Unity 6.3 LTS (6000.3.1f1)** from Unity Hub.
2. Clone the repository and choose **Hub → Add → Add project from disk**.
3. Open the project. `ProjectAutoSetup` configures URP, text serialization and the `Occluders` layer, then builds and opens the test scene.
4. Press **Play**.

The scene can be rebuilt at any time from **Vaultlight → Build Guard Test Scene**.
For the full game loop with the real player, GameManager and difficulty select, use **Vaultlight → Build Kartal Test Scene (real player + GameManager)**: it builds `Test_Kartal.unity` from the same museum.

## Quality

| Check | Result |
|---|---|
| Compile | Zero errors (Emrecan: 6000.3.1f1; Kartal's systems checked in batch mode on a copy of the project) |
| EditMode tests | 233 / 233 passing (perception, 200-seed relic layout, chatter filter, utility AI, memory, DDA; score, rank, light math, coin arc, difficulty assets) |
| PlayMode tests | 26 / 26 passing (guard AI: hearing, range, chase + catch, walls, light, null waypoint, unreachable noise, radio range; player: speeds, crouch, light, footsteps, landing, squeaky tile, coin, EMP, hiding, steal + escape, catches, Lockdown, dawn, restart, difficulty; museum bot run start → 3 relics → rank S → restart) |
| Code style | One class per file, assembly definitions per layer, every AI-assisted file carries an `AI-assisted:` header |

## Repository Layout

```
Assets/_Project/
  Scripts/AI/            Guard brain, perception, directors, relic PCG, LLM chatter   (Vaultlight.AI)
  Scripts/Presentation/  Camera, vision cones, noise rings, stealth feedback, relics   (Vaultlight.Presentation)
  Scripts/Player/        Player controller, light value, noise, coin/EMP, hiding, carry (Vaultlight.Player)
  Scripts/Core/          GameManager, dawn timer, exits, relic pickup, score, difficulty (Vaultlight.Core)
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
| [Player & Game Systems](docs/PLAYER_SYSTEMS.md) | Player controller, visibility, noise, gadgets, hiding, GameManager, difficulty (Kartal) |
| [Team Plan](docs/TEAM_TASKS.md) | Roles, tasks, integration hooks, milestones |
| [AI Usage Report](docs/AI_USAGE.md) | How AI tools were used, verified and logged |

## Team

| Member | Role |
|---|---|
| **Emrecan Garip** | Producer · AI Programmer |
| **Kartal Yavuz** | Player & Game Systems |
| **Karahan Yüce** | Level Design · Art · Lighting |
| **Muhammed Nebil Arslan** | UI · Audio · Integration |
