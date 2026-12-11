# Vaultlight — Final Design (v2, 11.12.2026)

> Midterm GDD stays the base. This file lists what the final build adds on top of it.
> **Pitch:** a one-night museum heist where light is your enemy and the guards are readable, fair and never the same twice.

## 1. Pillars
1. **Light is the stealth meter.** If you're in shadow, you're safe. Switches, fuses and lamps are your tools.
2. **Readable, fair AI.** Every guard shows what it thinks (? / ! / meter arc / flashlight colour / voice line). Players should never ask "why did he see me?".
3. **Every mistake echoes.** Alerts raise the museum's *heat*. One sloppy moment makes the rest of the night harder.
4. **No two nights alike.** Relic placement, shift changes and night events change every run.

## 2. Core loop (one run ≈ 8–12 min)
```
Plan (study patrols, cameras) → Sneak (shadows, distractions) → Steal relic (noise + delayed check)
      ↑                                                                         ↓
   Restart ← Caught (checkpoint, -score)          Escape via loading dock with ≥1 relic → Rank screen
```

## 3. Museum heat (AlertDirector)
| Level | Trigger | Guards | Audio / UI |
|---|---|---|---|
| Calm | start | base values | ambient layer only |
| Wary | 1 alert or camera | +5 % speed, +10 % view | low strings layer, bar yellow |
| Alarmed | 2 alerts | +15 % speed, +20 % view, meter drains slower | percussion layer, bar orange, never returns to Calm |
| Lockdown | 3 alerts | +25 % speed, +30 % view | main exit closes 20 s, red pulse, siren |

Heat drops one level after 45 s with no guard chasing.

## 4. Threats
| Threat | Rule | Counter |
|---|---|---|
| Guards ×3 (Ilse, Tomas, Brann) | 6-state FSM, personalities | shadows, coins, hiding spots |
| Security cameras ×2–4 | sweep 70°, need light ≥ 0.3, 1.5 s lock → 2 nearest guards come, heat +1 | stay dark, EMP (12 s), fuse box |
| Squeaky floor tiles | step = noise 6 m | walk around, sneak doesn't help |
| Pressure plates (Gallery A) | stepping with a relic = alarm | throw coin to bait guard off it first |

## 5. Night events (GuardDirector)
- **Coffee break:** every 2.5–3.5 min a calm guard walks to the staff room for 25 s → a timed window.
- **Power outage:** fuse box (1 per map). All museum lights off for up to 40 s; nearest guard goes to repair (6 s at the box). Great for crossing the lit central hall, risky if you're near the box.
- **Missing relic check:** 30 s after a relic is taken, the nearest calm guard checks the empty pedestal. Get out of that room.

## 6. Player kit
| Item | Count | Effect |
|---|---|---|
| Coin | 3 (+1 hidden per wing) | noise 7 m at landing spot |
| EMP | 2 | camera off 12 s |
| Light switch | in rooms | room dark; 60 % guard checks "why is it dark?" |
| Hiding spots | lockers, display cases | invisible unless a guard saw you enter |

## 7. Scoring & rank (shown at exit)
| | Points |
|---|---|
| Relic | +1000 each |
| Ghost bonus (no alert) | +1500 |
| Time bonus | +5 per second under 10 min |
| Alert | −200 each |
| Caught | −500 each |
| Unused gadget | +100 each |

**Rank:** S ≥ 4500 · A ≥ 3500 · B ≥ 2500 · C otherwise. Seed is shown so friends can replay the same night.

## 8. Difficulty
| | Easy | Normal | Hard |
|---|---|---|---|
| Guard speed | ×0.85 | ×1 | ×1.15 |
| Heat cooldown | 30 s | 45 s | 70 s |
| Coins / EMPs | 5 / 3 | 3 / 2 | 2 / 1 |
| LLM radio | on | on | on |

Implemented by swapping `GuardConfig` assets (`GuardConfig_Easy/Normal/Hard`).

## 9. Game feel checklist
- Meter arc fills smoothly, pulses at 0.4 and 1.0.
- Hit-stop 0.1 s + camera shake when caught.
- Heartbeat audio when any meter > 0.6.
- Footstep decals in dust room show the player's own noise radius for 1 s (teaches the rule).
- Vignette darkens when the player is in shadow (player sees they are hidden).

## 10. Demo script (final video, 3 min)
1. Calm patrol, readable icons. 2. Coin distraction → Investigate. 3. Camera EMP. 4. Fuse outage cross. 5. Steal relic → delayed check. 6. Mistake → Chase → heat Alarmed. 7. Hide, Search fails. 8. Escape, S/A rank screen with seed.
