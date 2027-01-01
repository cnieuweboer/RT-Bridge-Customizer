# Bridge Customizer 0.13.0

Single-player preview for Rogue Trader 1.7.2.2639 on Windows with Unity Mod Manager. No game assets are bundled. See [compatibility notes](COMPATIBILITY.md).

## What's new in 0.13.0

- **Match environmental sounds** is on by default. Full Heretical adds prisoner screams and cultist murmurs on the ship, and screams at the palace. Early Heretical keeps the normal room ambience. The quarters follow their own theme.
- Censers, braziers and astrolabes now have positional sounds where the game uses them. Sounds built into the bridge scenery still follow its visual scene even if you disable the option.
- **Match background music** now covers the peaceful palace interior and exterior. The bridge selection still controls the ship's music, including the quarters.

## Changes in 0.12.2

Both Heretical bridge overrides now add the original movement obstacle around the central cage if the game hasn't already supplied it. The raised floor remains in place. The Unity Mod Manager log now shows the original and selected bridge music states.

## Changes in 0.12.1

Both Heretical bridge overrides add a thin invisible floor inside the central cage to keep prisoners' feet above the deck. It also acts as ground for other characters and ground clicks inside the cage. Automatic leaves the original floor alone.

## Changes in 0.12.0

Choose **Heretical (Early)** or **Heretical (Full)** independently for the bridge and captain's quarters. Existing Heretical selections use Full. Automatic follows the story.

- **Early** adds cages, bodies and Chaos decorations to the original bridge. Match lighting uses the original lighting with the early Heretical post-processing. Automatic ceiling flags follow the original bridge.
- **Full** uses the transformed bridge with its statues, braziers, floor markings and dedicated lighting.
- **Match background music** now recognises the early Heretical music and selects the correct track for either stage.

Reload a save or return from another area after changing settings.

## Changes in 0.11.0

The Dargonus palace theme now matches colour grading, bloom, fog and other post-processing effects indoors and outdoors. Default removes conviction-specific effects. Automatic follows the game. The Heretical courtyard also includes the missing body when its original pose is available. These changes follow the existing palace selector, independently of collision.

## Changes in 0.10.2

Forcing a bridge theme now hides the early Heretical decorations and their post-processing effect, including the large cage that could remain on deck. Selecting Heretical uses the full layout's own cages. Automatic keeps the game's progression. No new setting is needed.

## Changes in 0.10.1

The bridge now adjusts its crowd when the game's own conviction NPCs load or unload after you enter. A matching native crowd takes priority over temporary actors.

If a game update or another mod prevents an optional feature from loading, unrelated features can keep working. Check the Unity Mod Manager panel for warnings. The music and belt filters now check the game's code before applying changes.

## Changes in 0.10.0

**Match palace collision to theme** is a new optional checkbox below the Dargonus palace theme. It applies to both the peaceful interior and exterior. Reload a save or reenter the palace after changing it.

## Changes in 0.9.2

The pointer now skips hidden native NPCs on the bridge, in the captain's quarters and at the palace. Clicking through one can select the ground or a visible target behind it. This follows NPC visibility independently of the bridge interaction option.

## Changes in 0.9.1

The bridge interaction option now excludes hidden markers from pointer selection and direct clicks. This addresses the hand cursor and prayer action left behind by the hidden Dogmatic altar.

## Changes in 0.9.0

**Hide replaced bridge interactions and their collision** is an experimental option under Bridge theme. It defaults to off. Enable it and reload the bridge to hide inspection prompts from the original conviction, including their click targets and the center obstacle. On a Dogmatic bridge this also hides the altar skill check. The setting works independently of ambient characters. Automatic and a matching native theme keep their interactions.

**Warning** — You may miss a skill check or an interaction needed during an event. Turn the option off and reload to restore access. The override does not unlock the selected theme's interactions. It leaves the captain's quarters, palace, unrelated cover and quest objects outside the targeted groups alone.

## Changes in 0.8.8

Hidden background NPCs now skip belt models such as grenades when the game refreshes their equipment. The mod still hides models that appeared before it identified the NPC. Inventory and usable items are unchanged.

## Changes in 0.8.7

When an override hides a native Dogmatic priest, the mod now prevents the priest's animation from bringing back the swinging censer and its pool of light. Visible priests keep their censers.

## Changes in 0.8.6

When a theme override hides native background characters, the mod also hides their overhead labels during Highlight Objects and disables lights attached to their models and equipment. This applies to the bridge, captain's quarters and Dargonus palace.

## Changes in 0.8.5

Bridge Customizer registers its per-frame callback only while starting NPC scripts or playing animation clips itself. Once the game takes over all active scripts, the callback is removed. New arrivals can restart it as needed.

## Changes in 0.8.4

The palace and captain's quarters now refresh their decorations when relevant scenes load or unload. This removes the once-per-second scene checks. Animation playback and script timing are unchanged.

## Changes in 0.8.3

The captain's quarters theme now controls all three Heretical captives independently of the bridge crowd. Hiding them or the three Dargonus palace prisoners also suppresses outlines and equipment attached after loading. Both locations use the same event-driven visibility handling as the bridge.

## Captain's quarters theme (experimental)

The selector below **Bridge theme** changes the private quarters independently. **Automatic** follows the game. **Default** hides conviction decorations. **Heretical (Early)** includes the altar and cages. **Heretical (Full)** adds the later braziers and censers. Both choices work even if the game has already changed the quarters.

Reload a save or return to the bridge from another area after changing the setting. Walking between the bridge and the quarters within the same area may not reload it.

Both Heretical stages keep native captives when present. When reconstructing the quarters without the native scene, the mod adds three temporary captives. Two use the game's fear script and one uses its crying script. If a script cannot start, the mod falls back to its animation clips. As with the palace prisoners, the bridge crowd and animation settings do not control these captives. Automatic leaves the native captives alone.

The override includes the original decorations' surface meshes and pathfinding obstacles. It leaves doors, dialogue, worship, other NPCs and story triggers under game control. Existing interactions may remain available even if their decoration is hidden. Use a separate test save and check party movement around furniture and doorways. If a route is blocked, select **Automatic** and reload.

## Throne appearance

Choose the throne independently of the bridge theme and ceiling flags. The selection saves automatically and applies when you reload a save or return to the regular bridge.

- **Automatic** leaves the choice to the game. This is the default for new and existing installations.
- **Original** uses the base game throne even with the Voidfarer Pack active.
- **Voidfarer** uses the pack's throne when the pack is active. Otherwise the original throne remains in place.

The two models share the game's rotating pivot and interaction controls. The setting does not change DLC activation or story progress.

## Dargonus palace (experimental)

The Dogmatic exterior override now keeps the six affected flagpoles rigid and applies wind animation to their banners.

One independent setting controls the peaceful palace interior and exterior. Select Automatic to follow the game, Default for the plain palace, or Dogmatic, Heretical or Iconoclast to preview that style even before Act 4. Reload a save or enter the area again. The siege and coronation ceremony are excluded.

The palace override includes lights, candles, particle effects and animated props from the installed game. The Heretical interior also adds three temporary prisoners in two cages. They use the original fear routines and fall back to animation playback if a routine cannot start. These actors are independent of the bridge crowd settings. The mod skips replacement when the matching palace is already present.

**Match palace collision to theme** defaults to off. With it off, movement follows the original palace layout. You may walk through added decorations or encounter invisible obstacles. With it on, the mod removes collision and pathfinding obstacles from replaced decorations and adds those of the selected theme. Default clears the replaced conviction obstacles. Automatic and a matching native theme keep the game's collision. Dialogue and quest triggers remain under game control.

**Warning** — New obstacles can block scripted movement or leave a party member standing inside a prop. Turn the option off and reload if a route is blocked.

## Heretical bridge

Selecting **Heretical (Full)** restores the full decal group from the original Heretical bridge scene, including Chaos runes, blood, ash and grime. This works with any ceiling flag choice and with ambient characters turned off. Automatic bridge mode leaves the game's decals unchanged.

## Ceiling flags

Choose **Large ceiling flags** independently of **Bridge theme**. For example, select **Dogmatic** for the bridge and **Default** for the original Rogue Trader banners. To change only the flags, leave the bridge on **Automatic**.

- **Automatic** follows the loaded bridge. Existing installations use this setting after updating.
- **Default**, **Dogmatic**, **Heretical** and **Iconoclast** use the corresponding flag layout.
- **None** hides the flags at all six central positions.

The override leaves wall banners and smaller decorations in place. Default and Iconoclast share the Rogue Trader design with different sizes and placements. The feature is experimental. If the mod cannot find the expected layout or assets, it keeps the original flags and reports the issue in Unity Mod Manager.

## Updating

Close Rogue Trader and replace BridgeCustomizer.dll, Info.json, README.md and COMPATIBILITY.md in the existing mod folder. Keep Settings.xml. Start the game once after updating. Existing settings are preserved.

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

Automatic follows the game. The mod keeps its hooks available for later selections. Default selects the original bridge. Dogmatic, Heretical (Full) and Iconoclast use the game's Faith, Chaos and Hope scenery. Selections are global across characters. Bridge settings apply on the next bridge load. The prologue, boarding encounters and separate bridge variants have their own area IDs and are outside the override.

Ambient characters are experimental. The mod requests 26 Dogmatic, 13 Heretical or 14 Iconoclast lightweight characters at selected background positions. It skips spawning if the matching native mechanics scene is loaded. When replacing a native crowd, the mod hides its background characters, including their outlines and equipment attached after loading. Native scripts, sound and collision can remain. Processions, dialogue, extra interactive props and crowd effects from the original mechanics scenes are not recreated. Clipping or overlaps are possible, especially during events.

The mod does not set conviction points, flags or etudes. It gives the added characters a separate temporary state marked to skip serialization and disposes it on area unload. Avoid co-op. The music option substitutes known ship and palace music settings only. Other music and event audio may take priority.

## Revert

Choose Automatic for all five selectors and reload the area. To remove the mod, close the game and remove only the BridgeCustomizer folder from UnityModManager. If a loading problem occurs, remove the mod and use the original save.

## Build from source

Run the build script from PowerShell with the path to your Rogue Trader installation.

```powershell
.\Build.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\Warhammer 40,000 Rogue Trader'
```

The script uses the Windows .NET Framework compiler and writes to `build\BridgeCustomizer`. If Unity Mod Manager is installed in a different location, pass `-UMM` with the directory containing `UnityModManager.dll`.
