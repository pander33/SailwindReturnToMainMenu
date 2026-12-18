# Sailwind Return to Main Menu

Done sailing for now, but want to load another voyage without restarting Sailwind? Open the in-game pause menu and select **Main Menu**, immediately above **Quit Game**. In single-player, select **Save & return?** to confirm. Your voyage is saved to its current slot, then the game opens its normal title screen. **Quit Game** still exits the application as usual.

## Install

1. Close Sailwind. Use the original Steam **Sailwind 1.0.3** build with **BepInEx 5** installed.
2. Extract the ZIP into the Sailwind installation directory (the folder containing `Sailwind.exe`). The plugin belongs at `BepInEx/plugins/SailwindReturnToMainMenu/SailwindReturnToMainMenu.dll`.
3. Start the game and load a voyage. The new button is in the **in-game** pause menu, not the title menu. To uninstall, close Sailwind and remove that plugin folder. No server update is required for this client UI.

## Single-player

The mod asks the game to save normally and waits for that exact slot's new save to finish. It verifies the written contents before changing scenes and keeps the game's rolling backups. If saving is busy, unavailable or fails, you stay in the current world. For example, finish using the shipyard or leave your bed before trying again. A title screen is not saved over a voyage. Ordinary autosaves and the original Quit Game button keep their native behavior.

## Playing with SailwindCoop

One copy of this add-on works with or without SailwindCoop. With it present, only SailwindCoop handles leaving: the add-on never tries to save a guest's copy of the world or shows a second button. A P2P host ending their session also disconnects its guests; a player leaving a dedicated server does not shut it down.

A **SailwindCoop develop build with the return-to-title bridge** is required for the multiplayer button. The first implementation is develop-line commit 9ae3714e (or a later build containing it). Use feature availability, not the displayed Co-op version number, to identify compatible builds. The public 0.14.0 release and older builds without that bridge do not support it. If you have an older Co-op DLL installed, the add-on stays inactive even when playing alone. Update Co-op to a compatible build or remove Co-op to use the standalone single-player button. No files need to be installed on a VPS for this add-on.

## Build from source

Build `SailwindReturnToMainMenu.csproj` in Release, optionally passing `-p:GameDir="C:\path\to\Sailwind"`; the default game directory is the project's parent. References come from your own copy of the game and BepInEx. Run `tools/pack.ps1` to produce the manual-install ZIP. Building never installs a DLL into the game.
