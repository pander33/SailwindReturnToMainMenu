<p align="center">
  <img src="icon.png" alt="Sailwind Return to Main Menu" width="112" />
</p>

<h1 align="center">Sailwind Return to Main Menu</h1>

<p align="center"><strong>Finish a voyage without closing Sailwind.</strong></p>

<p align="center">
  <a href="https://github.com/pander33/SailwindReturnToMainMenu/releases"><img src="https://img.shields.io/badge/version-v0.1.0-blue" alt="Version 0.1.0" /></a>
  <a href="https://store.steampowered.com/app/1764530/"><img src="https://img.shields.io/badge/game-Sailwind-1b2838?logo=steam&amp;logoColor=white" alt="Sailwind" /></a>
  <a href="https://github.com/BepInEx/BepInEx/releases"><img src="https://img.shields.io/badge/BepInEx-5.x-orange" alt="BepInEx 5.x" /></a>
  <a href="https://github.com/pander33/SailwindCoop"><img src="https://img.shields.io/badge/play-solo%20%2F%20co--op-2ea44f" alt="Solo and Co-op" /></a>
</p>

Press **Esc**, choose **Main Menu** just above **Quit Game**, and confirm. In a solo game, the mod saves your voyage before returning to the title screen. From there, you can load another save or start a new voyage.

## Install

1. Close Sailwind. Current source and the prepared Thunderstore package target **Sailwind 1.0.3 and 1.0.4** on Steam and requires **BepInEx 5**.
2. Get the ZIP for your game version. The original [GitHub v0.1.0 release](https://github.com/pander33/SailwindReturnToMainMenu/releases/tag/v0.1.0) targets standalone Sailwind 1.0.3. For standalone 1.0.4, use the Thunderstore build when published or [build from source](#build-from-source).
3. Extract the ZIP into the Sailwind folder, next to `Sailwind.exe`. The file should end up at `BepInEx/plugins/SailwindReturnToMainMenu/SailwindReturnToMainMenu.dll`.
4. Launch Sailwind, load a voyage and open the pause menu. The button appears **in game**, not on the title screen.

## In the game

![The in-game pause menu with Return to Main Menu immediately above Quit Game](screens/pause-menu.png)

![The in-game Main Menu prompt with Save and Return and Cancel](screens/confirm-exit.png)

These are in-game screenshots from Sailwind 1.0.4 with SailwindCoop installed. With the bridge active the button reads **Return to Main Menu**; without SailwindCoop it reads **Main Menu** on supported standalone builds.

## What happens when I leave?

| How you play | What the button does |
| --- | --- |
| **Single-player** | Saves to the current slot, then opens the title screen. If saving fails, you stay in the voyage. |
| **Hosting a Co-op world** | SailwindCoop handles saving and ending the hosted session. Your guests disconnect when the session ends. |
| **Joining a Co-op world or dedicated server** | SailwindCoop handles your exit. Leaving a dedicated server does **not** shut it down or overwrite a solo voyage. |

For Co-op, you need a [SailwindCoop](https://github.com/pander33/SailwindCoop) build that includes the return-to-title bridge (develop commit `9ae3714e` or later containing that change). Public SailwindCoop **0.14.0** does not include it. This add-on goes in your **client’s** game folder; do not install it on a VPS.

## Don't see the button?

- Make sure you're **in a loaded voyage**, not at the title screen.
- Check the DLL path above and make sure BepInEx is loading. Do not copy the whole ZIP into the plugins folder.
- If an older SailwindCoop DLL is installed, this add-on stays inactive even during solo play. Use a compatible Co-op build, or remove Co-op if you want to use the standalone button.
- If the game is busy saving, loading or using a shipyard or bed, finish that action and try again. **Quit Game** still behaves normally.

To uninstall, close Sailwind and remove only the `BepInEx/plugins/SailwindReturnToMainMenu` folder. Your saves are not in that folder.

## Build from source

From the repository folder in PowerShell, with the .NET SDK installed:

```powershell
pwsh -File tools/pack.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\Sailwind'
```

Replace the example path with your installation folder. The script uses your local Sailwind and BepInEx references and writes the ZIP to `dist/` without installing anything. The standalone path recognizes the exact Steam 1.0.3 and 1.0.4 game assemblies. The SailwindCoop bridge was tested in an isolated solo voyage on 1.0.4; multiplayer exit was not live-tested.
