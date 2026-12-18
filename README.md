<p align="center">
  <img src="icon.png" alt="Sailwind Return to Main Menu" width="112" />
</p>

<h1 align="center">Sailwind Return to Main Menu</h1>

<p align="center"><strong>Finish a voyage without closing Sailwind.</strong></p>

<p align="center">
  <a href="https://github.com/pander33/SailwindReturnToMainMenu/releases"><img src="https://img.shields.io/badge/version-v0.1.0-blue" alt="Version 0.1.0" /></a>
  <a href="https://store.steampowered.com/app/1764530/"><img src="https://img.shields.io/badge/game-Sailwind%201.0.4-1b2838?logo=steam&amp;logoColor=white" alt="Sailwind 1.0.4" /></a>
  <a href="https://github.com/BepInEx/BepInEx/releases"><img src="https://img.shields.io/badge/BepInEx-5.x-orange" alt="BepInEx 5.x" /></a>
</p>

[Русская инструкция](README.ru.md)

**Switch saves without restarting Sailwind.** Return to the title screen, then choose **Continue** to load a save or **New Game** to start a new voyage.

## How to return

1. During a voyage, press **Esc**.
2. Select **Main Menu** or **Return to Main Menu** just above **Quit Game**.
3. Confirm when prompted. If the button changes to **Save & return?**, click it again within six seconds.

In single-player, the game saves your current slot before returning. To stay in the voyage, press **Esc** before confirming. **Quit Game** still closes Sailwind.

<p align="center">
  <img src="screens/pause-menu.png" width="48%" alt="Pause menu with Return to Main Menu above Quit Game" />
  <img src="screens/confirm-exit.png" width="48%" alt="Solo confirmation with Save and Return and Cancel" />
</p>

## Install

Built for **Sailwind 1.0.4** on Steam. Requires **BepInEx 5**. Choose one installation method.

**Mod manager** — Install **SailwindReturnToMainMenu** in your Sailwind profile. Let the manager install BepInEx, then launch **Modded**.

**Manual install**

1. Close the game. In your Steam library, right-click **Sailwind** and choose **Manage → Browse local files**.
2. Install BepInEx 5 if needed. Open the [manual ZIP](https://github.com/pander33/SailwindReturnToMainMenu/releases/download/v0.1.0/SailwindReturnToMainMenu-0.1.0.zip) and copy its `BepInEx` folder next to `Sailwind.exe`. Merge the folders when prompted.
3. Launch Sailwind, load a voyage and press **Esc**.

## If something goes wrong

- **No button?** Load a voyage first. For manual installs, check for `BepInEx/plugins/SailwindReturnToMainMenu/SailwindReturnToMainMenu.dll`. If you use SailwindCoop, an older version can hide the button. Try updating it.
- **Busy. Try later** — Leave the bed or shipyard and wait for loading or saving to finish.
- **Save failed** — You’re still in the voyage. Check free disk space and try again before closing the game.
- **Saved. Backup failed** — Your current slot was saved. The mod checks it again after four seconds before returning. Press **Esc** during the warning to stay. Look in `BepInEx/LogOutput.log` for the previous save’s location.

To uninstall, close Sailwind and disable the mod in your manager or remove only `BepInEx/plugins/SailwindReturnToMainMenu`. This leaves your saves in place.
