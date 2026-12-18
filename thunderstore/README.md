# Sailwind Return to Main Menu

Finish a voyage without closing Sailwind. Open the in-game pause menu with **Esc**. Select **Main Menu**, just above **Quit Game**, and confirm. In a solo voyage, the mod saves to the current slot before returning to the title. If saving fails, the game stays open so you can retry.

## Install

1. Install the package in your Sailwind profile through a Thunderstore-compatible mod manager. It installs **BepInEx 5** as a dependency.
2. Launch **Modded** and load a voyage. The new button is in the pause menu, not on the title screen.
3. To remove the mod, close the game and disable or uninstall it from that profile.

For manual installation, install BepInEx first, then copy the DLL from the package's plugins folder into BepInEx/plugins/SailwindReturnToMainMenu/. Do not copy the Thunderstore ZIP itself into the plugins folder.

## Supported versions

- **Standalone:** Steam Sailwind **1.0.3**.
- **SailwindCoop:** optional; requires a develop build containing the return-to-title bridge introduced in 9ae3714e. The public SailwindCoop 0.14.0 release does not have the bridge. On 1.0.4, saving and returning with the bridge was checked in a solo voyage; standalone 1.0.4 and live multiplayer exit have not been verified.
- With compatible Co-op, the button reads **Return to Main Menu**. The host can save and end a hosted session. A player leaving a dedicated server does not shut it down. Do not install this add-on on a VPS.
- If an older Co-op DLL is installed without the bridge, the add-on stays inactive rather than writing to the wrong save.

**Quit Game** still exits Sailwind as before.
