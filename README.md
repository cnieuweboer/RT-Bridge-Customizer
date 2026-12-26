# Bridge Customizer 0.8.3

Single-player preview for Rogue Trader 1.7.2.2549 on Windows with Unity Mod Manager. No game assets are bundled.

## What's new in 0.8.3

The captain's quarters theme now controls all three Heretical captives independently of the bridge crowd. Hiding them or the three Dargonus palace prisoners also suppresses outlines and equipment attached after loading. Both locations use the same event-driven visibility handling as the bridge.

## Captain's quarters theme (experimental)

The selector below **Bridge theme** changes the private quarters independently. **Automatic** follows the game. **Default** hides conviction decorations. **Dogmatic**, **Heretical** and **Iconoclast** use the game's quarters layouts. When the matching conviction scene is already loaded, the game controls its progression. The reconstructed Heretical layout includes both the altar and the later braziers and censers.

Reload a save or return to the bridge from another area after changing the setting. Walking between the bridge and the quarters within the same area may not reload it.

When adding the Heretical layout, the mod places three temporary captives in the cages. Two use the game's fear script and one uses its crying script. If a script cannot start, the mod falls back to its animation clips. As with the palace prisoners, the bridge crowd and animation settings do not control these captives. Automatic leaves the native captives alone.

The override includes the original decorations' surface meshes and pathfinding obstacles. It leaves doors, dialogue, worship, other NPCs and story triggers under game control. Existing interactions may remain available even if their decoration is hidden. Use a separate test save and check party movement around furniture and doorways. If a route is blocked, select **Automatic** and reload.

## Throne appearance

Choose the throne independently of the bridge theme and ceiling flags. The selection saves automatically and applies when you reload a save or return to the regular bridge.

- **Automatic** leaves the choice to the game. This is the default for new and existing installations.
- **Original** uses the base game throne even with the Voidfarer Pack active.
- **Voidfarer** uses the pack's throne when the pack is active. Otherwise the original throne remains in place.

The two models share the game's rotating pivot and interaction controls. The setting does not change DLC activation or story progress.

## Dargonus palace (experimental in 0.6.2)

The Dogmatic exterior override now keeps the six affected flagpoles rigid and applies wind animation to their banners.

One independent setting controls the peaceful palace interior and exterior. Select Automatic to follow the game, Default for the plain palace, or Dogmatic, Heretical or Iconoclast to preview that style even before Act 4. Reload a save or enter the area again. The siege and coronation ceremony are excluded.

The palace override includes lights, candles, particle effects and animated props from the installed game. The Heretical interior also adds three temporary prisoners in two cages. They use the original fear routines and fall back to animation playback if a routine cannot start. These actors are independent of the bridge crowd settings. The mod skips replacement when the matching palace is already present.

The override leaves dialogue, music, collision and navigation alone. Lighting and animated effects may differ from a naturally unlocked palace. Characters may walk through decorative objects or encounter invisible obstacles.

## Heretical bridge

Selecting the Heretical bridge now restores the full decal group from the original Heretical bridge scene, including Chaos runes, blood, ash and grime. This works with any ceiling flag choice and with ambient characters turned off. Automatic bridge mode leaves the game's decals unchanged.

## Ceiling flags

Choose **Large ceiling flags** independently of **Bridge theme**. For example, select **Dogmatic** for the bridge and **Default** for the original Rogue Trader banners. To change only the flags, leave the bridge on **Automatic**.

- **Automatic** follows the loaded bridge. Existing installations use this setting after updating.
- **Default**, **Dogmatic**, **Heretical** and **Iconoclast** use the corresponding flag layout.
- **None** hides the flags at all six central positions.

The override leaves wall banners and smaller decorations in place. Default and Iconoclast share the Rogue Trader design with different sizes and placements. The feature is experimental. If the mod cannot find the expected layout or assets, it keeps the original flags and reports the issue in Unity Mod Manager.

## Updating

Close Rogue Trader and replace BridgeCustomizer.dll, Info.json and README.md in the existing mod folder. Keep Settings.xml. Start the game once after updating. Existing settings are preserved.

## Change themes

Select a theme or toggle an option in Unity Mod Manager. The mod saves the choice immediately. The current bridge stays unchanged until you reload a save on the bridge or return to the bridge from another area. You can load an existing save without making a new one. Walking around within the same loaded area does not apply changes.

## Ambient characters

The mod adds 26 Dogmatic, 13 Heretical or 14 Iconoclast characters. These counts exclude disabled placements and the Iconoclast ceremony crowds. They have not yet been compared with saves where the game changed the bridge naturally.

With original scripts enabled, 26 Dogmatic, 12 Heretical and 14 Iconoclast characters use the original game routines. One Heretical routine changes combat mode, so that actor uses animation-only playback. The UMM panel reports launches and fallbacks.

Turn off **Use original ambient scripts where available** and reload the bridge to use animation-only playback for the whole crowd. If a checked routine is missing, contains an unsupported command or throws at launch, the mod attempts animation-only playback for that character. An already launched script can finish or be interrupted normally.

The mod supplies a separate temporary scene state marked to skip serialization for the original script players. It disposes this state before the temporary characters on area unload. The game still runs its normal cutscene controller. Use a separate test save until you have checked that saving, leaving the bridge and reloading work in your game.

## Install

1. Close Rogue Trader.
2. Drag the downloaded ZIP onto the RT Mod Finder window. For manual installation, extract the BridgeCustomizer folder into the game's Unity Mod Manager mod directory.

   %USERPROFILE%\AppData\LocalLow\Owlcat Games\Warhammer 40000 Rogue Trader\UnityModManager

3. Launch the game, open Bridge Customizer in Unity Mod Manager and choose a theme. Reload a save on the bridge or return to the bridge to apply your selection.

## Credits

The mod code was generated with OpenAI Codex under the player's direction and tested in-game by the player. The scenery, lighting, characters, animations and music come from the installed game.

## Options and limits

Automatic follows the game. The mod keeps its hooks available for later selections. Default selects the original bridge. Dogmatic, Heretical and Iconoclast use the game's Faith, Chaos and Hope scenery. Selections are global across characters. Bridge settings apply on the next bridge load. The prologue, boarding encounters and separate bridge variants have their own area IDs and are outside the override.

Ambient characters are experimental. The mod requests 26 Dogmatic, 13 Heretical or 14 Iconoclast lightweight characters at selected background positions. It skips spawning if the matching native mechanics scene is loaded. When replacing a native crowd, the mod hides its background characters, including their outlines and equipment attached after loading. Native scripts, sound and collision can remain. Processions, dialogue, extra interactive props and crowd effects from the original mechanics scenes are not recreated. Clipping or overlaps are possible, especially during events.

The mod does not set conviction points, flags or etudes. It gives the added characters a separate temporary state marked to skip serialization and disposes it on area unload. Avoid co-op. The music option substitutes known hub music settings only. Other music and event audio may take priority.

## Revert

Choose Automatic for all five selectors and reload the area. To remove the mod, close the game and remove only the BridgeCustomizer folder from UnityModManager. If a loading problem occurs, remove the mod and use the original save.

## Build from source

Run the build script from PowerShell with the path to your Rogue Trader installation.

```powershell
.\Build.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\Warhammer 40,000 Rogue Trader'
```

The script uses the Windows .NET Framework compiler and writes to `build\BridgeCustomizer`. If Unity Mod Manager is installed in a different location, pass `-UMM` with the directory containing `UnityModManager.dll`.
