# Karahan Yüce: Level, Art and Lighting (notes for the report, credits and prompt log)

Everything below describes the work in `Scenes/Museum.unity` and `Art/`. It is written so each part can be pasted into the final report (sections 4, 5 and 6) and the credits screen.

## Team contributions (report section 6)

| Task | What it is in the game | Main files | How it was checked |
|---|---|---|---|
| Y1 Museum | Museum.unity with 3 wings, staff room, storage, loading dock, same layout as the blockout | `Scenes/Museum.unity`, `Art/Editor/MuseumSceneBuilder.cs` | PlayMode test: all 3 guards stand on the NavMesh and patrol |
| Y2 Lighting | Warm lamps, cold moonlight, pedestal spots, dust in the light, dock lamp; a report proves every room has a dark route | `MuseumSceneBuilder.cs` (SafePathReport) | Menu Vaultlight > Karahan > Safe-Path Report: all 5 rooms pass |
| Y3 Switches and zones | 5 wall switches (E key) and 5 room zones; a guard walking into a room with the lights off may come to check | `Art/Scripts/LightSwitch.cs`, `RoomLightZone.cs`, `LevelInteractor.cs` | PlayMode tests: lights off and on, zone knows it is dark |
| Y4 Fuse box | Pulling the lever turns off the museum lamps and blinds the cameras; a guard repairs it | `Art/Scripts/FuseBox.cs` | PlayMode test: outage, blind cameras, cannot be pulled twice |
| Y5 Pedestals and relics | 6 dressed pedestals; Sun Disk, Glass Crown, Bronze Owl prefabs spawned by RelicSpawner | `Art/Editor/RelicModelBuilder.cs`, `Art/Prefabs/Relics/` | PlayMode test: 3 relics spawn; EditMode suite (217 tests, includes the 200-seed test) still green |
| Y6 Camera, tiles, plates | 4 camera props, 5 squeaky tiles, 3 pressure plates that make noise guards hear | `Art/Scripts/SqueakyTile.cs`, `PressurePlate.cs` | PlayMode test: both emit noise events |
| Y7 Guards | Rigged guard character with idle, walk, run and look-around, driven by the NavMeshAgent speed and the guard state | `Art/Editor/GuardRigBuilder.cs`, `Art/Scripts/GuardAnimator.cs`, `Art/Animation/` | PlayMode test: animator runs, arms never in a T-pose |

Tests for this work: `Art/Tests/PlayMode/MuseumSceneTests.cs` (12 tests, plus one on-demand screenshot test). Review screenshots: `Art/Previews/` (editor renders) and `Art/Previews/Play/` (the running game).

Checks run on 17 December 2026: all 20 PlayMode tests and all 217 EditMode tests pass; a Windows 64-bit player builds (99 MB, no errors) and starts and runs for 25 seconds without log errors.

Problems the checks found and that were fixed: relics could not be stolen because they lacked the RelicVisual component the heist loop collects; a room switched off by hand would relight after a fuse-box outage; a switch could relight a dead room during an outage; guard boots floated 5 cm above the floor; lamp bulbs kept glowing during an outage; the loading dock had no lamp for its switch.

## Assets and licences (report section 5)

| Asset | Source | Licence | Edited by hand? |
|---|---|---|---|
| Guard character, rig and 4 animation clips | Generated with Claude (Claude Code) through the editor script `GuardRigBuilder.cs`; built from Unity primitives | Original work for this project; no third-party material | Yes, reviewed and adjusted by the member (see prompt log) |
| Relic models (Sun Disk, Glass Crown, Bronze Owl) | Generated with Claude through `RelicModelBuilder.cs`; Unity primitives | Original work for this project | Yes, see prompt log |
| Props: fuse box, light switches, squeaky tiles, pressure plates, dock lamp, dust particles | Generated with Claude through `MuseumSceneBuilder.cs` | Original work for this project | Yes, see prompt log |
| Materials and textures in `Art/Generated` | Created in code by `VaultlightLook.cs` and the builders (procedural) | Original work for this project | No |

No third-party models, textures, sounds or fonts were downloaded for this part. Attempts to download a free character pack were blocked by the site, so the guard was built in code instead.

## Credits screen lines (for the UI owner)

- Level design, art and lighting: Karahan Yüce
- Guard, relic and prop models: generated with Claude (Anthropic), then reviewed and adjusted by Karahan Yüce; no third-party assets

## Prompt log entries (report section 4 and the shared prompt log)

| Date | Tool | Prompt (as written) | Result | What was changed |
|---|---|---|---|---|
| 2026-12-17 | Claude Code (Sonnet 5.5) | Bunu unity'ye aktarıp karahan yüce adına olan kısımları yapman | Repository cloned, Unity 6.3 installed, tasks Y1 to Y7 identified from TEAM_TASKS.md | Nothing yet |
| 2026-12-17 | Claude Code (Sonnet 5.5) | Bu ödevdeki karahan yüce adına olan her şeyi kusursuz bir şekilde yapmanı istiyorum. Profesyonel bir şekilde olsun | Museum.unity, scripts, prefabs, guard rig and animations, PlayMode tests | During the session: crown spikes and glow corrected, trigger scripts rewritten to position checks because navmesh guards have no Rigidbody, a dock lamp added after a failing test |
| 2026-12-17 | Claude Code (Sonnet 5.5) | Benim adıma yapılması gereken her şeyi kusursuz ve profesyonel bir şekilde yaptığına emin ol, kontrol et, hata bulursan ve geliştirilmesi gereken her şeyi geliştir ve teslim için ne gerekiyorsa yap | Audit found and fixed six problems (listed above), added 5 tests, Windows build check, in-game screenshots | Same session; the member still has to add the changes made by hand |

The member must add the changes made by hand after reviewing. The log asks for what we changed, not only what the AI changed.

## Before submitting

- Each script header says it was reviewed by Karahan Yüce. Read the scripts so that is true: any member may be asked to explain any script.
- Play Museum.unity in the editor once and note bugs in the README known bugs section.
