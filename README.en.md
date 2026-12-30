# MyPaceWB · Automatic white balance

[简体中文](README.md) · **English**　|　Windows x64 · 0.0.2 test build

MyPaceWB adjusts white balance for the room camera in *Chill with You: Lo-Fi Story*. It defaults to [Side by Side](https://store.steampowered.com/app/3718890/). Choose **White balance → Apply to → All modes** to keep the correction in other room modes. You can also adjust temperature, tint, and exposure.

| Original | Auto strength 70% · Exposure −0.35 EV |
| :---: | :---: |
| [![Satone reading on the bed before correction](assets/before-preview.png)](assets/before.png) | [![After correction, with less green on Satone’s face and softer highlights on her shirt](assets/after-preview.png)](assets/after.png) |

## Installation

| Your setup | Package |
| --- | --- |
| BepInEx isn’t installed | `Full` includes the BepInEx 5 mod loader |
| BepInEx 5 installed or updating MyPaceWB | `Plugin` adds only MyPaceWB |

1. Close the game. In your Steam library, right-click the game and select **Manage → Browse local files**.
2. If updating, move any old `MyPaceWB*.dll` files outside `BepInEx/plugins`.
3. Extract the contents of the ZIP next to `Chill With You.exe`. Merge folders with the same name.

## In game

- **F8**　Open Settings → Graphics → White balance
- **F9**　Toggle between the original and corrected view

---

This unofficial mod was built with OpenAI Codex. Bug reports and suggestions are welcome on [GitHub Issues](https://github.com/niujiao1121/MyPaceWB/issues).
