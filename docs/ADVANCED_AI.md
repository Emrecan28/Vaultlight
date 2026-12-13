# Vaultlight: Advanced AI Systems

| | |
|---|---|
| **Author** | Emrecan Garip (AI Programmer) |
| **Date** | 13 December 2026 |
| **Code** | `Scripts/AI/NoiseResponseUtility.cs`, `GuardMemory.cs`, `AdaptiveDifficulty.cs`, `Scripts/Presentation/AIDebugOverlay.cs` |
| **Tests** | `Tests/EditMode/AdvancedAITests.cs` (10 tests) · full suite 217 EditMode + 8 PlayMode, all passing |

The base guard AI is a finite state machine (see [TECHNICAL.md](TECHNICAL.md)). FSMs are predictable, which is right for stealth, but on their own they make every guard react the same way to every stimulus. This document describes three layers added on top of the FSM, and the tool that makes them visible.

![AI debug overlay](img/ai_debug_overlay.jpg)
<sub>F2 overlay: NavMesh paths (green), guard labels with state and memory, DDA value top-right.</sub>

---

## 1. Hybrid Architecture: FSM + Utility AI

```mermaid
flowchart TB
  N[Noise heard] --> U{Utility layer<br/>NoiseResponseUtility}
  U -- Investigate --> I[FSM: Investigate state]
  U -- RadioIt --> R[Closest calm colleague investigates]
  U -- Ignore --> B[Bark only, keep patrolling]
  S[Sight / meter] --> F[FSM transitions<br/>Suspicious → Chase]
  M[(GuardMemory)] -. false alarms .-> U
  M -. hotspots .-> P[Patrol: hunch detour]
  D[AdaptiveDifficulty] -. speed × detection .-> F
```

**Why hybrid:** the FSM still owns *what the guard is doing* (states, movement, transitions), so behaviour stays readable and testable. The utility layer only answers *how to react to an ambiguous stimulus*, which is exactly where an FSM is too rigid.

## 2. Utility AI for Noise Responses

When a guard hears a noise, three actions are scored and the highest wins.

| Consideration | Investigate | Ignore | RadioIt |
|---|---|---|---|
| Base | +0.25 | — | — |
| Proximity (smoothstep of 1 − d/r) | +0.40 | +0.25 × (1 − p) | +0.35 × (1 − p) × loudness |
| Loudness (run 0.9, coin 0.7, pickup 1.0, step 0.5) | +0.40 | +0.20 × (1 − l) | (see above) |
| Museum heat (0–1) | +0.30 | +0.05 × (1 − h) | +0.15 |
| Fatigue = 1 − e^(−0.6 · false alarms in 60 s) | −0.70 | +0.80 | — |
| A calm colleague is closer | — | — | +0.45 |
| Personality weight (multiplies the score) | curiosity | laziness | teamwork |
| Hard rule | — | never for relic pickup noise | — |

**Personalities** (set by the scene builder, editable in the inspector):

| Guard | Curiosity | Laziness | Teamwork | Behaviour that emerges |
|---|---|---|---|---|
| Ilse | 1.3 | 0.7 | 0.8 | Checks almost everything; hard to fool, easy to lure |
| Tomas | 1.0 | 0.8 | 1.4 | Delegates far noises to whoever is closer |
| Brann | 0.8 | 1.4 | 1.0 | Shrugs off faint sounds; needs a loud distraction |

**Gameplay effect:** the first coin always works (≈ 0.61 vs 0.29). After two or three wasted trips, the same guard ignores coins (fatigue ≈ 0.7–0.83). Coin spam loses its power and the three guards now need three different plans.

## 3. Guard Memory

| Feature | Rule |
|---|---|
| Hotspots | Every frame the player is seen adds strength at that position (merged within 3 m, at most 6 hotspots). A catch adds full strength. |
| Forgetting | Strength decays at 0.012 per second (a full sighting is forgotten in about 80 s). |
| Hunch | At each patrol waypoint, the strongest hotspot not checked in 45 s may trigger a detour (chance = strength × 0.6). The guard says "Let me check over there again." |
| False alarms | Every investigation that ends without contact is logged. The count in the last 60 s feeds the utility fatigue term. |

**Gameplay effect:** guards return to where they almost caught you, so you cannot reuse the same route right away. It also gives a visible reason to vary the plan.

## 4. Dynamic Difficulty Adjustment (DDA)

A single scalar (default 1.0, clamped to 0.85–1.15) multiplies guard movement speed and detection fill rate.

| Signal | Change to target |
|---|---|
| Player caught | −0.07 |
| Alert raised | −0.02 |
| 90 s without an alert | +0.03 |

The live value eases toward the target at 0.05 per second, so the change is never felt as a jump. The clamp keeps the rules fair: a skilled player meets slightly sharper guards, a struggling player gets slightly more slack, and the core rules (light, sound, walls) never change.

## 5. AI Debug Overlay (F2)

| Visual | Meaning |
|---|---|
| Green polyline | The guard's current NavMesh path |
| Red line | Line to the last known player position (last 20 s) |
| Magenta rings | Memory hotspots; radius = strength |
| Label | Name · state · meter, last utility decision with all three scores, memory count, recent false alarms |
| Top-right | Current DDA value and museum heat |

The overlay exists to answer "why did the guard do that?" during play-tests and the presentation.

## 6. Verification

| Test | What it proves |
|---|---|
| `Utility_FirstCoin_IsInvestigated` | A fresh distraction works |
| `Utility_CoinSpam_IsIgnored` | Fatigue defeats spam |
| `Utility_FarNoise_ColleagueCloser_IsRadioed` | Delegation when a colleague is nearer |
| `Utility_RelicPickup_IsNeverIgnored` | The hard rule holds, even for the laziest guard |
| `Utility_LazyGuard_IgnoresMoreThanCurious` | Personality changes the decision for the same input |
| `Memory_MergesNearbySightings_AndFades` | Merging and forgetting |
| `Memory_HunchRespectsCooldown` | No repeated detours within 45 s |
| `Memory_FalseAlarmsExpire` | The fatigue window is 60 s |
| `DDA_EasesTowardTarget_NeverJumps` | Smooth adjustment |
| `DDA_IsClamped` | Fairness bounds |

The utility and memory logic are plain C# with no scene dependencies, so they are tested as pure functions. All 8 existing PlayMode tests still pass with the utility layer active, which confirms the FSM contract is unchanged.

## 7. Limits and Next Steps

- Utility weights were tuned by hand and play-test. A next step is to log decisions to CSV and tune against real sessions.
- DDA signals are simple; time spent hidden or relics stolen could also feed it.
- Behaviour Trees were considered. For six states with clear transitions the FSM is easier to read and test; the utility layer covers the part that needed flexibility.
