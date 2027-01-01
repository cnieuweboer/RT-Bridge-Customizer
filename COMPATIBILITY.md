# Bridge Customizer compatibility

If another mod also selects bridge scenes, changes the throne or replaces the conviction crowd, use Automatic for the overlapping feature where possible. Shared targets can affect the result depending on patch order. No specific conflict is confirmed here.

Unity Mod Manager registers these Harmony patches at startup. Settings control their effects. Reload a save or reenter the area after changing settings.

Area loading is required. If a patch group fails to install, Bridge Customizer attempts to remove only that group's patches and reports the failure in Unity Mod Manager. Without bridge scenery selection, the bridge follows the game and matching lighting, music, interactions and crowd replacement stay inactive. Independent options such as the throne remain available. If actor tracking fails, crowd replacement and extra prisoners stay off. The belt and censer filters can fail independently while renderer hiding continues.

| Target | What changes and when |
|---|---|
| `Game.LoadArea(BlueprintArea, BlueprintAreaEnterPoint, AutoSaveMode, SaveInfo, Action)` | A prefix captures area settings before scene selection. |
| `BlueprintAreaPart.StaticScene` and `LightScene` getters | Postfixes select bridge scenery and optional matching lighting for a forced theme. |
| `DlcVisualSwitch.Start` | A postfix applies the requested throne to the regular bridge, respecting the DLC check. |
| `EtudeConnectedAudio.Toggle(bool)` | A prefix adjusts the requested state only for the selected room’s Heretical ambience group. Disable **Match environmental sounds** if another mod controls those groups. |
| `MusicStateHandler.HandleUpdateArea` | A transpiler filters only three area music selections passed to Wwise SetState. Only known regular bridge and peaceful palace music states are replaced. Combat and story calls pass through. |
| `UnitSpawnerBase.Spawn()`, `EntityViewBase.AttachToData` and `DetachFromData` | Spawn and attach postfixes track hidden native actors. A detach prefix restores the view before reuse. |
| `AbstractUnitEntityView.MarkRenderersAndCollidersAreUpdated` and `UnitViewHandsEquipment.RaiseModelSpawned` | Postfixes hide rebuilt visuals and newly attached equipment on tracked actors. |
| `UnitViewHandsEquipment.UpdateBeltPrefabs()` | A transpiler extends the `Character.ForbidBeltItemVisualization` check to hidden NPC views. Owlcat still handles belt cleanup. Mods that replace this check may bypass the optimization. Renderer suppression remains active. |
| `UnitAnimationDecoratorManager.ShowDecorator(UnitAnimationDecoratorObject, AbstractUnitEntityView)` | A prefix skips the original only for the Ambient Censer prop event on a hidden view. Other props and visible actors pass through. |
| `OvertipUnitView.CheckVisibility` and `LightweightUnitOvertipView.CheckVisibility` getters | Postfixes suppress overhead labels for hidden actors. |
| `PointerController.GetClickableObject(RaycastHit)` | A postfix removes hidden NPCs from hover and click selection before the game ranks hits. It leaves physical collision and scripted interactions unchanged. |
| `OvertipMapObjectVM.CheckNeedOvertip(MapObjectEntity)` and `MapObjectView.HighlightOnHover` getter | Postfixes suppress prompts and highlights only for replaced conviction markers when the bridge interaction option is enabled. |
| `ClickMapObjectHandler.CheckMapObject` and `TryInteract` | With the same option enabled, a postfix excludes hidden markers from pointer selection. A prefix skips direct interaction attempts on those markers before the game selects an actor. |

The optional interaction override also listens for scene loads while on the regular bridge. In the replaced SoulMark mechanics scenes it hides the bridge inspection markers, Dogmatic altar objects and central dynamic cover. It temporarily disables their colliders, grid modifiers and navigation cuts. Mods moving or reusing these objects may overlap. The mod leaves the serialized interaction state alone.

All forced bridge themes suppress the native early Heretical props and post-processing volume through scene events. Early rebuilds the decorations on the original bridge and applies the stage-one profile when Match lighting is enabled. Both Heretical quarters choices manage the later decoration group independently of the bridge. Mods reusing those visual groups may overlap. This applies independently of ambient characters, lighting and interaction settings. It adds no Harmony patches.

Early and Full add a temporary GroundNoCamera box collider inside the central bridge cage. Ground checks and clicks within its footprint can hit the raised surface. A separate GridNavmeshModifier blocks movement through the cage if the native central cover is inactive or absent. Mods that change bridge pathfinding or move the cage may overlap. No interaction target is added.

The optional palace collision setting uses the existing scene events. It disables decoration mesh colliders, box colliders and rectangular navigation cuts on replaced palace scenery and recreates the selected layout under a temporary parent. Mods that change these decoration roots or scripted walking routes may overlap. The option defaults to off and adds no Harmony patches.

If the music or belt code differs from the expected pattern, the affected filter leaves the incoming code unchanged and reports a warning once.

Palace themes temporarily disable the global post-processing volumes in replaced conviction decoration scenes. A temporary profile reproduces the chosen layout's effects. Other grading or fog mods may affect the result. The Heretical courtyard uses a static mesh baked from the game's inactive posed model. These changes use existing scene events and add no Harmony patches.

Area lifecycle events handle setup and cleanup. Audio reloads and scene events refresh room ambience. Matching decoration audio uses temporary SoundFx and SoundEventsEmitter components and disables matching sources on replaced quarters and palace props. Unity scene events refresh palace and quarters decorations and reconcile late bridge crowds. A matching native crowd replaces temporary actors. A temporary update callback supports animation playback and script startup. Changes affect loaded scenes and temporary actors. The mod does not edit conviction scores, story flags, etudes or blueprint files.
