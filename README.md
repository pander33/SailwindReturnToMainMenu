# Sailwind Return to Main Menu

<img src="icon.png" alt="Sailwind Return to Main Menu icon" width="128">

**Finish a voyage without closing Sailwind.** Press **Esc**, choose **Main Menu** just above **Quit Game**, and confirm. In a solo game, the mod saves your voyage before returning to the title screen. From there, you can load another save or start a new voyage.

## Install

1. Close Sailwind. This release targets **Sailwind 1.0.3** on Steam and requires **BepInEx 5**.
2. Get the ZIP from [Releases](https://github.com/pander33/SailwindReturnToMainMenu/releases) when a build is available. If no ZIP is listed, see [Build from source](#build-from-source).
3. Extract the ZIP into the Sailwind folder, next to `Sailwind.exe`. The file should end up at `BepInEx/plugins/SailwindReturnToMainMenu/SailwindReturnToMainMenu.dll`.
4. Launch Sailwind, load a voyage and open the pause menu. The button appears **in game**, not on the title screen.

## In the game

![The in-game pause menu with Return to Main Menu immediately above Quit Game](screens/pause-menu.png)

![The in-game Main Menu prompt with Save and Return and Cancel](screens/confirm-exit.png)

These are in-game screenshots from Sailwind 1.0.4 with SailwindCoop installed. With the bridge active the button reads **Return to Main Menu**; without SailwindCoop it reads **Main Menu** on the supported 1.0.3 build.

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

Replace the example path with your installation folder. The script uses your local Sailwind and BepInEx references and writes the ZIP to `dist/` without installing anything. The standalone solo path targets Steam 1.0.3. On 1.0.4, opening the menu and saving a solo voyage through the SailwindCoop bridge were verified in an isolated game copy. This does not certify the standalone path or a multiplayer session on 1.0.4.
