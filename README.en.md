# MyPaceWB

[简体中文](README.md) · **English**　|　`0.0.1 test build` · Windows x64 · BepInEx 5

Automatic white balance for **Side by Side** in *Chill with You: Lo-Fi Story*. Fine-tune temperature, tint, and exposure, then press **F9** to compare with the original picture. Leaving Side by Side restores the game's original colors.

| Original | Auto white balance at 70% · −0.35 EV |
| :---: | :---: |
| [![Satone reading on the bed, with a cool green cast on her face and bright highlights on her shirt](assets/before-preview.png)](assets/before.png) | [![The same scene with a softer highlight on the white shirt and less green in the skin tones](assets/after-preview.png)](assets/after.png) |

Click either image for the full resolution. These in-game screenshots were taken about three seconds apart in an earlier build, so Satone's pose shifts slightly. The right image includes both white balance and exposure compensation. Manual temperature and tint were set to zero.

## Getting started

You'll need the [Steam game](https://store.steampowered.com/app/3548580/), the [Room & Cozy Activities Expansion](https://store.steampowered.com/app/3718890/) for Side by Side, and [BepInEx 5.4.23.6 for Windows x64](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6).

1. Close the game. If you're new to BepInEx, extract it next to `Chill With You.exe`, launch the game once, then exit.
2. Back up older `MyPaceWB*.dll` files outside `BepInEx/plugins`. Keep only one copy. Early builds numbered `1.x` take priority over this test build if left in place.
3. Copy `MyPaceWB-0.0.1.dll` from the test package into `BepInEx/plugins/` in the game folder. If you have the repository source, follow the [build instructions](BUILD.md) first.
4. Enter **Side by Side** and press **F8** to jump to **Settings → Graphics → White balance**. Give the image a few seconds to settle, then press **F9** to compare.

## Tuning the picture

| What you see | What to adjust | Default |
| --- | --- | --- |
| A sunset or night scene loses its atmosphere | Reduce auto strength | 70% |
| The picture looks yellow or blue | Move temperature left for cooler tones or right for warmer tones | 0 |
| Skin tones look green or purple | Move tint left toward green or right toward magenta | 0 |
| Whites look too bright or the room looks too dark | Lower or raise exposure | −0.35 EV |

To compare white balance alone, set exposure to **0 EV** first. Manual mode pauses automatic correction and keeps all three manual controls available.

The panel follows the game's language. It supports Simplified Chinese, Traditional Chinese, English, Japanese, Korean, Brazilian Portuguese, and Russian. Preferences are stored in `BepInEx/config/local.chill.mypacewb.cfg`. To uninstall, close the game and remove the plugin DLL. Keep the config file to reuse your settings later.

## Test status for 0.0.1

This build routes the mod's two rendering passes through a compatibility path and adds a multilingual settings panel. Offline tests used the game assemblies from Steam build `27492737` to check render pass selection and language switching. **In-game checks are still pending for rendering warnings, text layout, frame rate, and power use.**

<details>
<summary>How it works and known limitations</summary>

About every 0.85 seconds, the mod samples a 96 × 54 image from the room camera. It estimates the color cast from near-neutral areas and applies the adjustment gradually. Samples stay in local memory. The mod never saves or uploads them.

- A dark, very bright, or strongly colored scene can leave too few useful samples. The mod keeps the last valid estimate from the current session, and the panel may still say “Auto correction active.”
- Dragging a slider writes the config file frequently. Extreme temperature and tint combinations can reach the game's channel limits.
- When reporting a problem, include the game build, mod version, language, and steps to reproduce it. Share only the relevant lines from `BepInEx/LogOutput.log` or `Player.log` containing `My Pace White Balance` or `My Pace WB sample`. Redact personal information first.

</details>

This unofficial fan mod is independent of Nestopi Inc. Screenshots are from the game. All game assets belong to their respective owners.
