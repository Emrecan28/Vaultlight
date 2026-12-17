# Vaultlight: UI & Audio

| | |
|---|---|
| **Owner** | Muhammed Nebil Arslan (UI, Audio & QA) |
| **Assemblies** | `Vaultlight.UI` (`Scripts/UI`) · `Vaultlight.Audio` (`Scripts/Audio`) · `Vaultlight.UI.Editor` |
| **Tasks** | N1 HUD · N2 guard widget · N3 subtitles/toasts · N4 adaptive music · N5 SFX · N6 menus + rank screen |

The UI and audio only **read** game state: `RunInfo.Current`, `AlertDirector`, `GuardBrain.StateId/Meter` and the AI events. They never write to gameplay, so they can be added to any scene and removed again.

## 1. Setup

One component brings in everything: **`VaultlightUI`**.

- Test scene: **Vaultlight → Build Guard Test Scene** adds it automatically.
- Museum.unity or your own test scene: **Vaultlight → Add UI + Audio to Open Scene**.

On Awake it builds the canvas (1920×1080 reference, scales with the screen), an EventSystem with the Input System UI module (mouse, keyboard and gamepad), and the `MusicDirector` + `SfxDirector` if the scene has none.
Everything is built in code with uGUI and the built-in font, so there are no prefabs to merge and no TextMeshPro resources to import.

## 2. What is on screen

| Element | Where | Source | GDD |
|---|---|---|---|
| Relics 1/3 + diamonds + objective | top left | `IRunInfo.RelicsCollected/Total` | §9 |
| Dawn timer (or elapsed time) | top centre | `IRunInfo.TimeLeft` / `Elapsed`; amber under 2:00, red pulse under 0:30 | §4, §9 |
| Museum heat bar + cool-down line | under the timer | `AlertDirector.Level`, `.CooldownProgress` | N1 |
| Coins / EMP | top right | `IRunInfo.Coins/Emps` (-1 hides) | §9 |
| Catches left (3 dots) | under coins | `IRunInfo.MaxCatches - Catches` | §9 |
| Hidden / Visible tag | bottom centre | `StealthFeedback.IsHidden` | §9 |
| Guard widget: meter ring, notch at 0.4, ? / !, name | above each guard | `GuardBrain.Meter`, `StateId`, `GuardEvents.StateChanged` | §5, N2 |
| Subtitles (max 2 lines, 3 s) | bottom centre | `GuardEvents.Bark` (radio lines tagged RADIO) | N3 |
| Toasts (night events, relic taken, spotted, caught) | under the heat bar | `GuardDirector.NightEvent`, `RelicVisual.Collected`, `GuardEvents` | N3 |

Guard widget colours follow the flashlight rule: white Patrol, yellow Suspicious / Investigate / Search, red Chase. It pulses when the meter crosses 0.4 and when the guard starts chasing. The old `GuardStateIndicator` is switched off automatically.

## 3. Screens

```
Main menu (Play · Difficulty · Options · Controls · Credits · Quit)
   └─ Game ── Esc / Start ──> Pause (Resume · Restart · Options · Controls · Main Menu)
        └─ run ends ──> Rank screen (rank S/A/B/C, score lines, time, relics, alerts, seed · Retry · Main Menu)
```

- Any open menu pauses the game (`Time.timeScale = 0`). Esc / gamepad B goes back.
- **Difficulty** is stored in `GameSettings.Difficulty` (PlayerPrefs). The menu does **not** change gameplay: Kartal's K8 reads it (or listens to `GameSettings.DifficultyChanged`) and swaps the `GuardConfig` asset.
- **Options** has Master, Music, Effects and Voices volume (`VolumeSettings`, saved in PlayerPrefs).
- Retry and Restart reload the scene and skip the main menu; Main Menu reloads and shows it.

## 4. Contract for the GameManager (Kartal)

The HUD and rank screen read an `IRunInfo`. Implement it on the GameManager and register it:

```csharp
public class GameManager : MonoBehaviour, IRunInfo
{
    void OnEnable()  => RunInfo.Register(this);
    void OnDisable() => RunInfo.Unregister(this);

    public RunPhase Phase => _escaped ? RunPhase.Escaped : _over ? RunPhase.Failed : RunPhase.Playing;
    public int Score => ScoreRules.Compute(relics, alerts, catches, elapsed, unusedGadgets, _lines);
    public string Rank => ScoreRules.Rank(Score);
    // ... RelicsCollected, TimeLeft (8:00 dawn timer), MaxCatches = 3, Seed = RelicSpawner.LastSeed, etc.
}
```

- Setting `Phase` to `Escaped` or `Failed` opens the rank screen by itself.
- `ScoreRules` holds the final design §7 table, so every screen shows the same numbers.
- Without a registered `IRunInfo` the UI falls back to `RunTracker`, which counts relics, alerts, catches and time from events (it never ends the run).
- The temporary `DemoHeistLoop` already implements `IRunInfo`; its old OnGUI HUD is skipped when `VaultlightUI` is in the scene.
- Gameplay input should ignore clicks while `Time.timeScale == 0` (menus open). `DebugPlayerMover` does this already.

## 5. Audio

| Layer | Trigger | Placeholder |
|---|---|---|
| Music layer 1 pad | always | A minor pad, 120 BPM, 8 s loop |
| Music layer 2 bass | heat ≥ Wary | bass pulse on each beat |
| Music layer 3 ticks | heat ≥ Alarmed, or any guard chasing | hats + clock tick |
| Music layer 4 ostinato | Lockdown | 16th ostinato + low tom |
| Chase stinger | `GuardEvents.AlertRaised` (5 s cooldown) | dissonant hit, ducks the music |
| Footsteps | `NoiseSystem` Footstep / Run | 4 surfaces: marble, wood (parquet), carpet, concrete; picked from the floor material name |
| Coin, switch, relic pick-up | `NoiseSystem` Coin / Switch / Pickup | |
| Camera alarm | `SecurityCamera.Triggered` | |
| EMP zap | a camera enters Disabled | |
| Power down / up | `GuardDirector.PowerOut` changes | |
| Radio squelch | `AlertManager.RadioCalled` (voice bus, ducks music) | |
| Heartbeat | any guard meter > 0.6, faster as it fills | |
| Caught | `GuardEvents.PlayerCaught` (ducks music) | |

- All four music layers start on the same DSP tick and stay sample-aligned; heat only changes their volumes (equal-power crossfade, 1.5 s).
- **Placeholder sounds are synthesised in code** (`ProceduralAudio`), as the AI Tool Plan says: no generative AI for music, placeholders until recorded / CC0 sounds replace them. Every clip has an Inspector slot on `MusicDirector` / `SfxDirector`; filling a slot replaces the placeholder with no code change. Real clips go in `Assets/_Project/Audio/` with the `SFX_` / `MUS_` prefix and a line in CREDITS.md.
- Buses: Music, Effects, Voices, each × Master. Optional `AudioMixerGroup` slots exist if the team adds a mixer later.
- Sounds are 2D with stereo pan from the screen position and a soft distance fall-off from the player, because the iso camera is far from the action.

## 6. Tests

`Tests/EditModeUI/UIAudioTests.cs` (assembly `Vaultlight.UI.Tests.EditMode`): scoring table and rank thresholds, timer format, subtitle queue (2 lines, 3 s, no repeats), widget pulse rule and icons, music layer stacking and chase rule, layer lengths (sync), heartbeat threshold, footstep surface mapping, difficulty cycle.

## 7. Manual QA checklist (1080p)

- [ ] Main menu opens, mouse and gamepad can reach every button; Play starts the run.
- [ ] HUD readable at 1920×1080 and 1280×720; nothing overlaps the F1 debug panel during normal play.
- [ ] Relic pick-up: diamond fills, toast shows, chime plays.
- [ ] Guard meter ring fills in light, pulses at 0.4, turns red with "!" in Chase.
- [ ] Heat bar steps up on an alert, the cool-down line fills, music adds a layer per level.
- [ ] Subtitles never show more than 2 lines; radio lines are tagged.
- [ ] Esc pauses and resumes; clicking Resume does not throw a coin.
- [ ] Escape with a relic → rank screen with seed; Retry starts immediately, Main Menu shows the menu.
- [ ] Options volumes change the mix and are kept after a restart.
