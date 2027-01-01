# Bridge Customizer maintenance guide

## Behaviour to preserve

Keep the player's story and save intact. Select presentation at area load without writing conviction points, flags, etudes or blueprint files. Automatic follows the game. Changed settings take effect on reload or reentry. Prefer native actors and routines when they can run without changing gameplay.

- Limit bridge overrides to the regular bridge (`255859109cec4a042ade1613d80b25a4`). Keep banners, DLC-aware throne selection and quarters independent. Shared bridge mechanics do not authorize changing quarters interactions.
- Apply one palace theme to both peaceful Dargonus locations. Keep siege and coronation scenes outside the override.
- Preserve access to native bridge interactions by default. Hiding them can prevent prayer or inspection. Palace collision matching is separately opt-in because changed walkable space can affect scripted paths. Keep quarters decoration collision where supported.
- Track only known ambient spawners. Leave quest actors alone. Temporary actors must stay out of saves. Dispose their playback before releasing them.

## Event ownership

`Main.cs` snapshots options before area selection. The area handler sets up overrides and clears them on exit. `SceneWatch.cs` coalesces relevant Unity events until the next frame, then compares scene handles. An unloaded scene can lose its name. A replacement can reuse its name. Stop the old watcher before cleanup so pending callbacks cannot rebuild a previous area.

The bridge watches the requested art and all three native conviction mechanics scenes while crowd matching is active. Wait for the correct art. Hide differing native groups even when a matching group is also present. Release temporary actors when matching natives arrive or the art handle changes. Keep them through unrelated changes to avoid restarting animations. Default scenery needs no temporary crowd. Clear bridge tracking separately from quarters and palace captives.

`NativeCrowd.cs` tracks spawn, view attachment, rebuilds and equipment changes. Restore state on detach before a view is reused. Skipping the hidden censer decorator prevents a moving light that disabling renderers alone left on the floor. Keep renderer suppression for rebuilt props. Pointer selection, name labels and visuals are separate paths. Similarly, hiding the altar prompt and collision alone left the prayer click active. See [the patch inventory](COMPATIBILITY.md) for all targets.

`NativePlayback.cs` starts queued scripts in small batches. Owlcat drives running scripts. Register the update callback only for pending startup or active fallback clips. One Heretical routine changes combat mode and must use clips. Avoid general scene or actor polling.

## Early Heretical bridge

In 1.7.2.2639, `SoulMark_Chaos_Bridge_AreaMechanics` unhides `Light_Chaos_Decorations_Bridge` at rank III and hides it for the later layout. The mechanics and full art scenes contain the same central cage mesh at (0, 0, -25). Suppress the early group even for forced Heretical. Its props, cages, banner and emblem contain 139 renderers, plus one separate stage-one post-processing volume. Include inactive descendants for later activation. Disabling the root would also affect gameplay and collision.

Ship selectors retain saved value 3 for Full and use 5 for Early. Map both to mechanics index 3 for crowds, interactions and captives. Early uses the base art and base light scene. B5 references 139 mesh placements in EarlyBridgeLayout.txt and the 47 active settings of the original stage-one volume on layer 2. Keep the bridge bundle cache separate from cabin refreshes. The early music state is LightChaosHubSoulmark. Full uses ChaosSoulmark.

CB rows are the quarters base (121 visuals, four surfaces and four cuts). CH rows add 22 visuals, 12 surfaces, 12 cuts, 34 lights and 264 particle systems. C3 reads both. When native Chaos mechanics are present keep the base and captives, suppress the native late group and only reconstruct CH for Full.

Test both stages with a native early or late save and with no Chaos mechanics. Mix opposite bridge and cabin choices. Check the original ceiling flags on Early, independent banner overrides, exactly one visible central cage layout, and music changes both from and to Early. Test late scene changes, disabled lighting, crowds and interactions, then return to Automatic. Verify native colours and props return.

### Cage floor

The early and full scenes use mesh 4881342740307607741 with identical transforms. Vertical intersections at all three prisoner positions give a floor top of Y 0.138626. Both ground casts in AbstractUnitEntityView use mask 2359553 including GroundNoCamera (layer 21). PointerController also accepts this layer as ground. Keep one inset collider per forced Heretical art scene and clear it before replacing that scene. Verify feet during all three routines, ground clicks and movement at the edge, a late mechanics reload, and removal on Automatic. Recheck the plate height if Owlcat changes the model.

The two Chaos groups and the Faith and Hope mechanics scenes all contain central LD_Dynamic_Cover with the same bounds. Reuse active cover after interaction suppression. Otherwise recreate the layer 19 box and GridNavmeshModifier as a separate root, since the modifier collects child colliders on Awake. Never include the layer 21 floor in its bounds. Check both forced Chaos stages with no native theme, with native cover, and with interaction hiding enabled. Verify routing past the cage, then return to Automatic and check for stale obstacles.

The Bridge BGM line records the input and selected MusicSettingType just before Wwise SetState. Expect LightChaosHubSoulmark for Early and ChaosSoulmark for Full when matching recognised bridge states. Repeated inputs are suppressed until a state change or another area load. Verify audible playback separately.

## Palace profiles and courtyard body

In 1.7.2.2639 each peaceful conviction scene has a separate global volume under `PostProcessingVolumes (1)` on layer 2, priority 0, weight 1. Follow its shared profile reference into the scene bundle's sharedAssets. Compare active components and enabled parameter overrides with `PalaceProfiles.cs` after game updates. The indoor Faith, Chaos and Hope profiles have 49, 49 and 50 overrides. Outdoors they have 48, 45 and 48. Only outdoor Chaos omits the master curve. Leave base lighting, local volumes and the indoor timeline volume alone.

The inactive outdoor `Deafaul` scene model under `SoulMarks_PalaceElements/ChaosPalaceElemetnts/Corpses` matches the Heretical decoration's mesh, material and 162 world transforms. Bake the skin once into a temporary mesh while the source stays inactive. Do not instantiate the character. The default scene can arrive late. Its handle is already watched. Release the baked mesh and temporary profile components on refresh and restore only volumes the mod disabled.

Compare each forced theme indoors and outdoors with a matching native save. Check the Heretical body near (-21.29, 69.19, -48.90) for correct pose and material. Reload Default, then Automatic. Check for duplicate grading, persistent bodies or changes to the coronation sequence.

## Audio ownership (1.7.2.2639)

Only Full enables the ship Chaos groups. Keep bridge and quarters choices separate even though the game activates both from SoulMark_Chaos_Full_AudioEtude. The ship shares one music state. Filter palace music separately using ImperialWorld, FaithDargonusSoulmark, ChaosSoulmark and HopeDargonusSoulmark. Exclude the coronation.

Bind EtudeConnectedAudio by audio scene and group name. The DLC bridge and Footfall reuse the bridge name. All four groups start with inactive children and no bank reference. Toggle controls those children, including the bridge Chaos state zone. Save the last native request through the ambience prefix, ignore our own writes, and restore on release. Reconcile on scene replacement and IAudioSceneHandler.OnAudioReloaded. Avoid global Wwise changes.

DecorationSounds.txt records layout key, event stem and world XYZ for active SoundFx and SoundEventsEmitter objects from native mechanics scenes. Check the original gain 100, pitch 50 and delay 0 when regenerating. C2 has 18 sources, CH has 44 and CB has none. I2/I3/I4 have 26/36/1 and O2/O3/O4 have 2/32/1. Exclude eight inactive indoor fires and the inactive legacy courtyard. Bridge art already includes its own emitters. SoundFx queues playback to frame end, so block queued starts when disabling it. Do not copy entire effect roots.

Test opposite ship stages in each direction and reload Automatic. Listen around the central cage and cabin captives. Visit both palace areas, verify a single astrolabe on Iconoclast and check muted props after replacing native themes. Repeat with environmental matching off and music on, then reverse both settings. Check the UMM log for Ambience, Decoration audio and BGM entries.

## Patch boundaries and version checks

`Main.InstallGroup` gives each group its own Harmony owner under `local.rogue.trader.bridgecustomizer.`. Roll back by that full ID only. The required `area` group handles load and lifecycle registration. Bridge `scenery` gates `lighting`, `music` and `interactions`. The `throne` and `ambience` groups are independent. The `crowd` group gates actor management across locations and enables the separate `belt` and `censer` optimizations. Keep saved preferences intact when a dependency fails.

For game build 1.7.2.2639 the following checks use the installed managed assemblies as evidence. Reinspect the incoming Harmony instructions after updates or conflicts. Validate the entire pattern before emitting edits. On mismatch return the input intact and warn once per feature.

- In `MusicStateHandler.HandleUpdateArea`, seven string-based Wwise calls include three area selections. Check the surrounding branches and insert exactly three filters. Preserve the other four calls. Never redirect every SetState call.
- In `UnitViewHandsEquipment.UpdateBeltPrefabs`, require a single forbid-field read in the peaceful, forbidden and cutscene checks. The three true branches converge on the same cleanup instruction. Harmony can give that instruction three different labels. Resolve destinations before comparing. Insert one filter and leave Owlcat's cleanup intact.

## Build and regression checklist

Run `./Build.ps1 -GameDir '<game root>'` in Windows PowerShell with the current game and Unity Mod Manager installed. Supply `-UMM` if needed. The script embeds the layout resources and stages the DLL, Info.json, README and compatibility notes under `build/BridgeCustomizer`. Keep this guide in source control. Back up the installed folder with the game closed and preserve Settings.xml.

| Exercise | Expected result |
|---|---|
| Inspect both transpilers with Harmony's original instructions. Remove or duplicate the target, redirect a branch or alter the surrounding checks. Run each mismatch twice. | Original inputs get three music filters and one belt filter. Altered inputs retain their original instructions and log one warning per feature. |
| In an isolated harness patch two methods under different owners. Throw after installing the second group's first patch. | The first patch still runs. The failed group's patch disappears. In game check the panel and UMM log for degraded features. |
| Enter with forced art delayed. Load differing and matching native scenes together, unload the match, then replace art under the same name. Exit with a refresh pending. | No duplicates, missing replacements or callbacks after exit. Quarters captives survive bridge-only refresh. Automatic and disabled crowd matching skip the watcher. Idle frames perform no scene lookups. |
| Override a native Dogmatic bridge. Highlight and click through missionaries, then test the altar with hiding off and on. Reload Automatic. | No hidden props, moving light, names or NPC clicks. Only the enabled interaction override removes altar collision, pointer and prayer. Native behaviour returns on reload. |
| Visit quarters and both peaceful palace areas. Toggle collision across reloads, check prisoners and effects, then enter a story variant. | Decorations and routes match the options. No stale obstacles or extra actors persist. Story scenes remain untouched. |
| Pause during actor startup, resume, leave and reload. Check the UMM callback after startup and on exit. | Native routines continue without an idle update callback. Fallback clips retain updates while needed. No temporary actors accumulate in the save. |

Offline checks establish patch structure and simulated lifecycle behaviour. Verify rendering, music, navigation and scene timing in a running game before release.
