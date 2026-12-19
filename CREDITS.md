# Vaultlight: Credits & Asset Licences

**Team Pixel Forge**: Emrecan Garip (Producer, AI Programmer) · Kartal Yavuz (Gameplay Programmer) · Karahan Yüce (Level & Art) · Muhammed Nebil Arslan (UI, Audio & QA)

## AI used in the game (runtime)

| Model | Provider | Use | Licence / terms |
|---|---|---|---|
| Gemini Flash (`gemini-3.8-flash`) | Google AI Studio API (cloud, free tier) | Same two uses; picked automatically when the key file holds a Google key | Google Gemini API terms; free tier, rate-limited; key not shipped in the repository |
| Claude Haiku (`claude-haiku-5-5`) | Anthropic API (cloud) | Night dispatcher (orders a guard to a room after the player is spotted) and morning-newspaper headline on the end screen | Anthropic commercial terms; paid per token; key not shipped in the repository |

## AI tools used during development

| Tool | Used for |
|---|---|
| Claude (Anthropic) | Code, tests, editor tooling, procedural art and audio code, documentation drafts (see `docs/PROMPT_LOG.md`) |

## Assets

| Asset | Source | Licence | Edited |
|---|---|---|---|
| Textures (marble, parquet, plaster, carpet, paintings) | Generated in code (`VaultlightLook.cs`) | Team-made | — |
| Characters, props, relics | Built from Unity primitives in code and by Karahan | Team-made | — |
| Music and sound effects | Synthesised in code (`Scripts/Audio`) | Team-made | — |
| Font | Unity built-in `LegacyRuntime.ttf` | Unity Companion License | No |
| Unity packages: URP, AI Navigation, Input System, uGUI, Test Framework | Unity Registry | Unity Companion License | No |

No third-party art, music, voices or likenesses of real people are used.
