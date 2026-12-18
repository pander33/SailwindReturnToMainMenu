<p align="center">
  <img src="icon.png" alt="Sailwind Return to Main Menu" width="112" />
</p>

<h1 align="center">Sailwind Return to Main Menu</h1>

<p align="center"><strong>Finish a voyage without closing Sailwind.</strong></p>

<p align="center">
  <a href="https://github.com/pander33/SailwindReturnToMainMenu/releases"><img src="https://img.shields.io/badge/version-v0.1.0-blue" alt="Version 0.1.0" /></a>
  <a href="https://store.steampowered.com/app/1764530/"><img src="https://img.shields.io/badge/game-Sailwind%201.0.4-1b2838?logo=steam&amp;logoColor=white" alt="Sailwind 1.0.4" /></a>
  <a href="https://github.com/BepInEx/BepInEx/releases"><img src="https://img.shields.io/badge/BepInEx-5.x-orange" alt="BepInEx 5.x" /></a>
  <a href="https://github.com/pander33/SailwindCoop"><img src="https://img.shields.io/badge/play-solo%20%2F%20co--op-2ea44f" alt="Solo and Co-op" /></a>
</p>

[Русская инструкция](README.ru.md)

**Press Esc → Main Menu → Save & return?** Your voyage saves to the current slot. From the title screen, choose **Continue** to load a save or **New Game** to start fresh. **Quit Game** still closes Sailwind.

## How to return

- **Playing solo without SailwindCoop?** Click **Main Menu** just above **Quit Game**. The same button changes to **Save & return?** Click it again within six seconds. To cancel, press **Esc** or let the prompt expire.
- **Have SailwindCoop installed?** Choose **Return to Main Menu** and confirm on the next page. Choose **Cancel** to stay. You’ll see this menu even when playing alone.

<p align="center">
  <img src="screens/pause-menu.png" width="48%" alt="SailwindCoop pause menu with Return to Main Menu above Quit Game" />
  <img src="screens/confirm-exit.png" width="48%" alt="Solo confirmation with Save and Return and Cancel" />
</p>

## Install

Built for **Sailwind 1.0.4** on Steam. Requires **BepInEx 5**. SailwindCoop is optional. Choose one installation method.

**Mod manager** — Install **SailwindReturnToMainMenu** in your Sailwind profile. Let the manager install BepInEx, then launch **Modded**.

**Manual install**

1. Close the game. In your Steam library, right-click **Sailwind** and choose **Manage → Browse local files**.
2. Install BepInEx 5 if needed. Open the [manual ZIP](https://github.com/pander33/SailwindReturnToMainMenu/releases/download/v0.1.0/SailwindReturnToMainMenu-0.1.0.zip) and copy its `BepInEx` folder next to `Sailwind.exe`. Merge the folders when prompted.
3. Launch Sailwind, load a voyage and press **Esc**.

## Playing with friends

Install the add-on on your own PC. The dedicated server needs no copy.

| Your role | Confirm with | What happens |
| --- | --- | --- |
| Solo with SailwindCoop installed | **Save and Return** | The game saves your current slot. |
| Host | **Save and End Session** | The world saves and everyone disconnects. |
| Guest in a friend’s world | **Leave Session** | Your character saves. The others can keep playing. |
| Dedicated server player | **Leave Server** | The server stays online. Your solo world stays separate. |

## If something goes wrong

- **No button?** Load a voyage first. For manual installs, check for `BepInEx/plugins/SailwindReturnToMainMenu/SailwindReturnToMainMenu.dll`. If you have SailwindCoop, use a build that supports returning to the main menu. Older builds can hide the button even in solo play.
- **Busy. Try later** — Leave the bed or shipyard and wait for loading or saving to finish.
- **Save failed** — You’re still in the voyage. Check free disk space and try again before closing the game.
- **Saved. Backup failed** — Your current slot was saved. The mod checks it again after four seconds before returning. Press **Esc** during the warning to stay. Look in `BepInEx/LogOutput.log` for the previous save’s location.

To uninstall, close Sailwind and disable the mod in your manager or remove only `BepInEx/plugins/SailwindReturnToMainMenu`. This leaves your saves in place.

<details>
<summary>Build from source</summary>

Run this in PowerShell from the repository folder with the .NET SDK installed. Adjust the game folder if needed.

```powershell
pwsh -File tools/pack.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\Sailwind'
```

The manual ZIP goes into `dist/`. The mod checks the menu and save routine without locking the game version. Co-op controls saving and world cleanup when installed. Multiplayer exit still needs a live test.

</details>
