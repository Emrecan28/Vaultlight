# Vaultlight: Final Game Design Document

| | |
|---|---|
| **Version** | 2.1, 13 December 2026 |
| **Base** | Midterm package (GDD, AI Tool Plan, Technical Production Plan) |
| **Status** | Vertical slice playable; final content in production |
| **Owner** | Emrecan Garip (Producer) |

---

## 1. Vision

> *A one-night museum heist where light is your enemy and the guards are readable, fair and never the same twice.*

Vaultlight is an isometric stealth game in which the player robs the Halden City Museum during a single night shift. The design goal is **systemic stealth that is never ambiguous**: the player should always understand why a guard reacted, and should lose because of a choice, not because of a hidden rule.

## 2. Design Pillars

| # | Pillar | Implication |
|---|---|---|
| 1 | **Light is the stealth meter** | Shadow is safety. Lamps, picture lights, fuses and moonlight shape every route. |
| 2 | **Readable, fair AI** | Every guard exposes its state through icon, cone colour, flashlight colour and voice line. |
| 3 | **Every mistake echoes** | Alerts raise museum heat, which makes the rest of the night harder. |
| 4 | **No two nights alike** | Seeded relic placement, coffee breaks and night events vary each run. |

## 3. Core Loop

```mermaid
flowchart LR
  A[Observe patrols & cameras] --> B[Move through shadows]
  B --> C[Distract: coin / EMP / fuse]
  C --> D[Steal relic]
  D --> E{Spotted?}
  E -- no --> F[Escape via loading dock]
  E -- yes --> G[Chase → hide / caught]
  G -- caught --> H[Back to staff room, −500]
  H --> B
  G -- escaped --> B
  F --> I[Rank screen S/A/B/C + seed]
```

A run lasts **8–12 minutes**. The seed is shown on the rank screen so that players can replay or share the same night.

## 4. Setting & Level

The museum is a 40 × 30 m Art Deco building in three wings:

| Area | Character | Gameplay role |
|---|---|---|
| **Staff room** (start) | Concrete, lockers, coffee machine | Safe start in a dark corner; coffee-break destination |
| **West wing** | Parquet, display cases, paintings | Tight rooms, many light pools from picture lights |
| **Central hall** | Marble checkerboard, red runner, columns | Open and well lit; the hardest crossing; columns give cover |
| **Storage** | Crates and shelves | Fuse box: triggers a power outage |
| **East wing** | Parquet, long galleries | Long sight lines, slow guard (Brann) |
| **Loading dock** (exit) | Concrete, hazard stripes, green EXIT | Escape zone; open only with at least one relic |

## 5. Systems

### 5.1 Detection

| Factor | Effect |
|---|---|
| Light on player | Fill rate 0.25× (dark) → 1.0× (lit) |
| Distance | ×1.5 inside the 4 m near zone |
| Walls | Line of sight on the `Occluders` layer only |
| Hiding spot | Invisible unless the guard saw the player enter |
| Meter thresholds | 0.4 → *Suspicious* · 1.0 → *Chase* · drains 0.2/s out of sight |

### 5.2 Guard Behaviour

| State | Behaviour | Exits |
|---|---|---|
| Patrol | Waypoint loop, pauses and looks around | Meter ≥ 0.4 · noise · radio |
| Suspicious | Stops, turns, "?" | Meter 1 → Chase · meter 0 → Patrol · 3 s → Investigate |
| Investigate | Walks to the point, looks around for 4 s | Sees player → Chase · done → Return |
| Chase | Runs at 6.5 m/s, "!", radios others | Touch → caught · out of sight for 3 s → Search |
| Search | 3 NavMesh points within 8 m, opens one hiding spot | 20 s → Return |
| Return | Back to the nearest waypoint, faster for 30 s | Arrives → Patrol |

**Personalities**

| Guard | Wing | Speed | Pause | Trait |
|---|---|---|---|---|
| Ilse | West | 1.2× | 0.6× | Fast, restless, investigates almost everything |
| Tomas | Central | 1.0× | 1.0× | Answers every radio call, delegates far noises |
| Brann | East | 0.8× | 1.5× | Slow and lazy: ignores faint sounds |

### 5.3 Museum Heat

| Level | Trigger | Guards | Presentation |
|---|---|---|---|
| Calm | Start | Base | Ambient only |
| Wary | 1 alert or camera | +5 % speed, +10 % view | Bar turns yellow |
| Alarmed | 2 alerts | +15 % speed, +20 % view, slower forgetting | Orange; never returns to Calm |
| Lockdown | 3 alerts | +25 % speed, +30 % view | Red pulse; main exit closed for 20 s |

Heat drops one level after 45 s without a chase.

### 5.4 Threats & Tools

| Threat | Counter |
|---|---|
| Guards ×3 | Shadows, coins, hiding spots |
| Security cameras ×3 (sweep 70°, need light ≥ 0.3) | Stay dark, EMP (12 s), power outage |
| Picture lights and lamps | Route planning; power outage |
| Delayed relic check (30 s) | Leave the room quickly |

| Tool | Count | Effect |
|---|---|---|
| Coin | 3 | Noise (7 m) at the landing point |
| EMP | 2 | Disables a camera for 12 s |
| Fuse box | 1 | Lights off for up to 40 s; a guard repairs it in 6 s |
| Hiding spot | Several | Hidden unless seen entering |

### 5.5 Night Events

| Event | Timing | Opportunity |
|---|---|---|
| Coffee break | Every 2.5–3.5 min | A guard leaves their route for 25 s |
| Power outage | Player-triggered | Cross lit areas, but a guard heads to the fuse box |
| Missing relic check | 30 s after a theft | The room becomes dangerous |

## 6. Feedback & Readability

| Information | Channel |
|---|---|
| What a guard sees | Floor vision cone clipped by walls; bright near zone |
| What a guard thinks | Cone and flashlight colour, ? / ! icon, meter arc, voice line |
| What a sound reaches | Expanding noise ring with its true radius |
| Whether the player is hidden | Visor glow, ground ring, vignette + desaturation, HUD tag |
| How bad the night is | Heat bar, vignette tint, guard speed |
| Getting caught | Hit-stop, camera shake, red flash |

## 7. Scoring & Rank

| Item | Points |
|---|---|
| Relic | +1000 each |
| Ghost bonus (no alerts) | +1500 |
| Time bonus | +5 per second under 10 min |
| Unused gadget | +100 each |
| Alert | −200 each |
| Caught | −500 each |

**Rank:** S ≥ 4500 · A ≥ 3500 · B ≥ 2500 · C otherwise.

## 8. Difficulty

| | Easy | Normal | Hard |
|---|---|---|---|
| Guard speed | ×0.85 | ×1.0 | ×1.15 |
| Heat cooldown | 30 s | 45 s | 70 s |
| Coins / EMPs | 5 / 3 | 3 / 2 | 2 / 1 |

Each mode is a separate `GuardConfig` asset.

## 9. Art & Audio Direction

| Area | Direction |
|---|---|
| **Palette** | Warm tungsten lamps (amber) against cold moonlight (blue); brass accents; red used only for danger |
| **Post-processing** | ACES tonemapping, bloom on light sources, cool shadows / warm highlights, light film grain, vignette |
| **Materials** | Marble, parquet, plaster with dark-wood skirting and brass trim, carpet runner, glass cases |
| **Readability rules** | No ambient occlusion; dark wall caps; strong value contrast between light pools and shadow |
| **Audio (planned)** | Four music layers driven by heat, chase stinger, surface-based footsteps, heartbeat when any meter > 0.6 |

## 10. Current Status

| Area | Status |
|---|---|
| Guard AI, perception, heat, cameras, night events, relic PCG, LLM radio | **Done**, tested |
| Utility AI reactions, guard memory, adaptive difficulty, AI debug overlay | **Done**, tested ([details](ADVANCED_AI.md)) |
| Isometric camera, vision cones, noise rings, stealth feedback, URP look | **Done** |
| Dressed test museum, demo run with rank screen | **Done** (temporary GameManager) |
| Final player controller, hiding spots, gadgets UI | In progress (Kartal) |
| Final level art, models, animations | In progress (Karahan) |
| Final HUD, menus, adaptive music, SFX | Code done with placeholder sounds, in-editor check pending (Nebil, [UI_AUDIO.md](UI_AUDIO.md)) |

## 11. Demo Script (final video, about 3 min)

1. Calm patrol: readable cones and icons.
2. Coin distraction → *Investigate*.
3. EMP on a camera.
4. Power outage to cross the central hall.
5. Steal a relic → delayed relic check.
6. Deliberate mistake → *Chase* → heat rises to *Alarmed*.
7. Hide; the guard's search fails.
8. Escape → rank screen with seed.
