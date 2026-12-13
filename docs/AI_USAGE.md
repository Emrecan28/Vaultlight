# Vaultlight: AI Usage Report

This course is about **AI in game development**, so we use AI in two places and document both:

1. **AI inside the game:** the systems the player meets (guards, directors, procedural content, LLM dialogue).
2. **AI in the workflow:** the tools that helped us build the game, and how we verified their output.

---

## 1. AI Inside the Game

| System | Technique | Why it fits |
|---|---|---|
| Guard behaviour | Finite state machine (6 states) | Predictable and debuggable. Stealth players must learn the rules. |
| Perception | View cone + raycast + light-weighted suspicion meter | Gradual detection gives the player time to react. |
| Hearing | Event bus with radius-based noise | Decoupled; every sound has an explicit, visible range. |
| Team coordination | Radio broadcast within a radius | Emergent pressure without central scripting. |
| Difficulty pacing | Alert Director (global heat) | Escalates the night based on player mistakes. |
| Variety | Guard Director (coffee breaks, outages, delayed checks) | Breaks memorisation; creates timed windows. |
| Procedural content | Seeded constraint-based relic placement + NavMesh reachability | Replayable, always solvable, with a fixed fallback layout. |
| Reaction to stimuli | Utility AI (scored actions, response curves, personality weights) on top of the FSM | Different guards react differently; distractions wear out |
| Short-term memory | Decaying sighting hotspots, false-alarm log | Guards revisit near-misses; the player must vary routes |
| Adaptive challenge | Dynamic difficulty adjustment, eased and clamped | Keeps tension for strong and weak players without changing the rules |
| Generative dialogue | LLM radio lines (Claude Haiku) | Adds flavour. Guarded by a timeout, word cap, filter, call budget and written fallback lines. |

**Design principle:** generative AI is used only where failure is harmless. Every gameplay-critical decision is deterministic and tested.

## 2. AI in the Workflow

| Tool | Used for | Owner |
|---|---|---|
| Claude (Anthropic) | Architecture, C# implementation, tests, editor tooling, scene builder, documentation drafts, design research | Emrecan |
| Claude (computer use) | Opening the project in Unity, running Test Runner, play-testing, screenshots | Emrecan |
| *(teammates add their tools here)* | | |

### Verification Process

AI output is treated like code from a new team member: it is never merged unchecked.

| Step | What we do |
|---|---|
| 1. Review | Every AI-assisted file carries `// AI-assisted: <tool>, <date>; reviewed by <name>`. The reviewer reads every state class line by line. |
| 2. Compile | Zero errors and warnings in Unity 6.3 LTS before merge. |
| 3. Test | Automated EditMode and PlayMode tests (225 at the last run). |
| 4. Break-check | Each test is run against a deliberately broken implementation to prove that it catches the bug. |
| 5. Play-test | A real play session in the editor; issues found there are fixed and logged. |
| 6. Log | Every significant prompt, its output and the corrections go into [PROMPT_LOG.md](PROMPT_LOG.md). |

### Issues Found and Fixed During Verification

| Issue | Found by | Fix |
|---|---|---|
| Ambiguous `Range` attribute (NUnit vs. Unity) | First compile | Fully qualified attribute |
| Guard config reference lost when the scene was built | Inspector check at play time | Load the asset after `NewScene` (which unloads unused assets) |
| Fresh clone opened an empty scene | Teammate feedback | Auto-build / open the test scene on first load |
| Player spotted instantly at spawn | Play-test | Start in a dark corner; patrol route moved; staff room lamp dimmed |
| Shadow atlas overflow warning | Console | Shadows only on lamps and flashlights, lower per-light resolution |
| Binary scene serialization (merge conflicts) | Repository review | Force Text serialization set automatically |
| First utility curves ignored a coin 5 m away | Unit test written first | Added an investigate baseline; fatigue now does the "ignore" work |
| Debug overlay never reappeared after first toggle | Play-test | Toggle checked the wrong object's active flag |

## 3. Limits and Ethics

- No API keys in the repository: the LLM key is read from an environment variable or a git-ignored `secrets.json`.
- The LLM is optional; the game is fully playable offline.
- All art is procedural or made by the team; no generated images of real people or copyrighted characters.
- AI suggestions were accepted only when the team understood them. Anything the reviewer could not explain was rewritten.
