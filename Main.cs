using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kingmaker;
using Kingmaker.DLC;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
using UMM = UnityModManagerNet.UnityModManager;

namespace BridgeCustomizer {
 public class Settings : UMM.ModSettings {
    public bool OriginalScripts=true, EnvironmentSounds=true;
    public bool HideBridgeInteractions=false;
    public bool PalaceCollision=false;
    public int Theme = 0, CabinTheme = 0, CeilingFlags = 0, PalaceTheme = 0, Throne = 0;
    public bool Lighting = true, Crowd = true, Music = false, Animate = true;
    public override void Save(UMM.ModEntry mod) { Save(this,mod); }
 }
 internal struct Spot {
    internal readonly string Id, Routine;
    internal readonly Vector3 Point;
    internal readonly float Yaw;
    internal Spot(string id,float x,float y,float z,float yaw,string routine) {
        Routine=routine;
        Id=id; Point=new Vector3(x,y,z); Yaw=yaw;
    }
 }
 public static class Main {
    const string Bridge = "255859109cec4a042ade1613d80b25a4";
    // Keep saved values 0..4 stable. Both Heretical stages share mechanics.
    internal const int Early=5;
    internal static readonly string[] Titles = {"Automatic","Default","Dogmatic","Heretical (Full)","Iconoclast","Heretical (Early)"};
    static readonly int[] ShipOrder={0,1,2,Early,3,4};
    static readonly string[] ShipLabels=Array.ConvertAll(ShipOrder,i=>Titles[i]);
    static readonly string[] PalaceLabels={"Automatic","Default","Dogmatic","Heretical","Iconoclast"};
    internal static int Conviction(int style){return style==Early?3:style;}
    static readonly string[] Thrones = {"Automatic","Original","Voidfarer"};
    static readonly string[] Keys = {"","","Faith","Chaos","Hope"};
    static readonly string[] Tracks = {"","Hub","FaithHubSoulmark","ChaosSoulmark","HopeHubSoulmark","LightChaosHubSoulmark"};
    internal static readonly string[] Native = {"","","VoidshipBridge_SoulMarkFate_Mechanics","VoidshipBridge_SoulMarkChaos_Mechanics","VoidshipBridge_SoulMarkHope_Mechanics"};
    static FieldInfo Overrides;
    static Settings prefs;
    static readonly NativePlayback bridgePlayback=new NativePlayback("Bridge");
    static int theme,flags,throne,cabin,palaceTheme;
    static bool sounds,soundsReady;
    internal static bool MatchSounds {get{return sounds && soundsReady;}}
    static bool regularBridge,artReady,interactionsReady;
    static string throneStatus="";
    static bool lighting,crowd,music,animate,hideInteractions;
    internal static int InteractionOverride {get{return regularBridge && artReady && interactionsReady && hideInteractions ? Conviction(theme) : 0;}}
    static string saveError="";
    static UMM.ModEntry entry;
    static SceneEntitiesState temporary;
    static SceneWatch crowdWatch;
    static int temporaryArt;
    static IDisposable subscription;
    sealed class BridgeEvents : IAreaHandler, IAudioSceneHandler {
        public void OnAudioReloaded() { EnvironmentAudio.Refresh(); }
        public void OnAreaBeginUnloading() { EnvironmentAudio.Clear(); Clear(); }
        public void OnAreaDidLoad() {
            if(MatchSounds)EnvironmentAudio.Start(theme,cabin,palaceTheme);
            Palace.Apply(palaceTheme,cabin,prefs.PalaceCollision);
            Populate();
        }
    }
    static string status="Waiting for bridge";
    internal static void Log(string text) {entry.Logger.Log(text);}
    public static bool Load(UMM.ModEntry mod) {
        entry=mod; prefs=UMM.ModSettings.Load<Settings>(mod) ?? new Settings();
        if(prefs.CabinTheme<0 || prefs.CabinTheme>=Titles.Length)prefs.CabinTheme=0;
        if(prefs.Theme<0 || prefs.Theme>=Titles.Length) prefs.Theme=0;
        if(prefs.CeilingFlags<0 || prefs.CeilingFlags>=Flags.Titles.Length)prefs.CeilingFlags=0;
        if(prefs.Throne<0 || prefs.Throne>=Thrones.Length)prefs.Throne=0;
        if(prefs.PalaceTheme<0 || prefs.PalaceTheme>=PalaceLabels.Length)prefs.PalaceTheme=0;
        // Only area selection and cleanup are shared by all features.
        if(!InstallGroup("area",h=>{
            var load=AccessTools.Method(typeof(Game),"LoadArea",new Type[]{
                typeof(BlueprintArea),typeof(BlueprintAreaEnterPoint),typeof(AutoSaveMode),typeof(SaveInfo),typeof(Action)});
            if(load==null)throw new MissingMethodException("Game.LoadArea");
            h.Patch(load,prefix:Patch("BeforeLoad"));
            subscription=EventBus.Subscribe((object)new BridgeEvents());
        }))return false;
        artReady=InstallGroup("scenery",h=>{
            Overrides=AccessTools.Field(typeof(BlueprintAreaPart),"m_SceneOverrides");
            if(Overrides==null)throw new MissingFieldException("m_SceneOverrides");
            h.Patch(AccessTools.PropertyGetter(typeof(BlueprintAreaPart),"StaticScene"),postfix:Patch("Art"));
        });
        soundsReady=InstallGroup("ambience",EnvironmentAudio.Install);
        if(artReady) {
            InstallGroup("lighting",h=>h.Patch(AccessTools.PropertyGetter(typeof(BlueprintAreaPart),"LightScene"),postfix:Patch("Light")));
            InstallGroup("music",h=>h.Patch(AccessTools.Method(AccessTools.TypeByName("Kingmaker.Visual.Sound.MusicStateHandler"),
                "HandleUpdateArea",Type.EmptyTypes),transpiler:Patch("MusicIL")));
            interactionsReady=InstallGroup("interactions",BridgeInteractions.Install);
        }
        InstallGroup("throne",h=>h.Patch(AccessTools.Method(typeof(DlcVisualSwitch),"Start",Type.EmptyTypes),postfix:Patch("SelectThrone")));
        if(InstallGroup("crowd",NativeCrowd.Install)) {
            InstallGroup("belt",NativeCrowd.InstallBelt);
            InstallGroup("censer",NativeCrowd.InstallCenser);
        }
        ApplySelection();
        mod.OnGUI=Draw;
        Log("Loaded "+Titles[theme]+". Registered patch groups: "+string.Join(", ",activeGroups.ToArray()));
        return true;
    }
    static readonly List<string> activeGroups=new List<string>();
    static readonly List<string> warnings=new List<string>();
    internal static void WarnOnce(string warning) {
        if(warnings.Contains(warning))return;
        warnings.Add(warning);
        Log(warning);
    }
    static bool InstallGroup(string name,Action<Harmony> install) {
        var h=new Harmony("local.rogue.trader.bridgecustomizer."+name);
        try {
            install(h);
            activeGroups.Add(name);
            return true;
        } catch(Exception error) {
            if(name=="area" && subscription!=null){subscription.Dispose();subscription=null;}
            try {h.UnpatchAll(h.Id);}
            catch(Exception cleanup){Log("Could not roll back "+name+": "+cleanup);}
            WarnOnce("Unavailable patch group: "+name+". See the UMM log.");
            Log(error.ToString());
            return false;
        }
    }
    static HarmonyMethod Patch(string name) {return new HarmonyMethod(AccessTools.Method(typeof(Main),name));}
    // The full area load is shared by save loads and ordinary travel.
    // Keep the previous values until the destination bridge starts loading.
    static void BeforeLoad(BlueprintArea __0) {
        lastMusicState=null;
        regularBridge=IsBridge(__0);
        throneStatus="";
        ApplySelection();
        if(!regularBridge)return;
        Log("Bridge load: "+Titles[theme]+" throne="+Thrones[throne]+" lighting="+lighting+" crowd="+crowd+" animations="+animate+" music="+music);
    }
    // Start has already checked the pack. Keep Owlcat's choice for Voidfarer
    // and only reverse the native model switch when Original is requested.
    static void SelectThrone(DlcVisualSwitch __instance, GameObject ___m_defaultVisual, GameObject ___m_dlcVisual) {
        if(!regularBridge || throne==0)return;
        try {
            var pivot=__instance.transform;
            if(!string.Equals(__instance.gameObject.scene.name,"VoidshipBridge_Default_Mechanics",StringComparison.OrdinalIgnoreCase) ||
               pivot.name!="Pivot" || pivot.parent==null || pivot.parent.name!="CaprtainThrone")return;
            var original=___m_defaultVisual;
            var pack=___m_dlcVisual;
            if(original==null || pack==null || original.transform.parent!=pivot || pack.transform.parent!=pivot ||
               original.name!="imperial_voidship_capitan_armchair_01" || pack.name!="imperial_voidship_capitan_armchair_03")return;
            if(throne==1 && pack.activeSelf) {
                original.SetActive(true);
                pack.SetActive(false);
            }
            if(throne==2 && !pack.activeSelf)
                throneStatus="Voidfarer Pack inactive. Using the original throne.";
            Log("Bridge throne: "+(pack.activeSelf?"Voidfarer":"Original"));
        } catch(Exception e) {Log("Could not select bridge throne: "+e);}
    }
    static void ApplySelection() {
        palaceTheme=prefs.PalaceTheme; sounds=prefs.EnvironmentSounds;
        cabin=prefs.CabinTheme; throne=prefs.Throne;
        flags=prefs.CeilingFlags; theme=artReady?prefs.Theme:0; lighting=prefs.Lighting; crowd=prefs.Crowd;
        music=prefs.Music; animate=prefs.Animate; hideInteractions=prefs.HideBridgeInteractions;
        bridgePlayback.Enabled=prefs.OriginalScripts;
    }
    static bool Pending() {
        return cabin!=prefs.CabinTheme || throne!=prefs.Throne || flags!=prefs.CeilingFlags || (artReady && theme!=prefs.Theme) || lighting!=prefs.Lighting || crowd!=prefs.Crowd ||
            sounds!=prefs.EnvironmentSounds || music!=prefs.Music || animate!=prefs.Animate || hideInteractions!=prefs.HideBridgeInteractions || bridgePlayback.Enabled!=prefs.OriginalScripts;
    }
    // The bridge and quarters can start and stop independently, including
    // when a late scene event replaces the quarters after the bridge loads.
    static bool updatingPlayback;
    internal static void SyncPlaybackUpdates() {
        bool needed=bridgePlayback.NeedsUpdate || Palace.NeedsAnimationUpdate;
        if(needed==updatingPlayback)return;
        if(needed)entry.OnUpdate+=Update;
        else entry.OnUpdate-=Update;
        updatingPlayback=needed;
    }
    static void Update(UMM.ModEntry mod,float dt) {
        try {
            if(Palace.NeedsAnimationUpdate)Palace.UpdateAnimations(dt);
            if(bridgePlayback.NeedsUpdate)bridgePlayback.Update(dt);
        } finally {SyncPlaybackUpdates();}
    }
    static int ShipSelector(int current) {
        int index=GUILayout.SelectionGrid(Array.IndexOf(ShipOrder,current),ShipLabels,3);
        return index>=0 && index<ShipOrder.Length?ShipOrder[index]:current;
    }
    static void Draw(UMM.ModEntry mod) {
        GUILayout.Label("Bridge theme");
        int selected=ShipSelector(prefs.Theme);
        bool hide=GUILayout.Toggle(prefs.HideBridgeInteractions,"Hide replaced bridge interactions and their collision (experimental)");
        if(hide)GUILayout.Label("Warning: This can hide the altar skill check and inspection prompts. Turn off and reload if needed.");
        GUILayout.Label("Captain's quarters theme (experimental)");
        int quarters=ShipSelector(prefs.CabinTheme);
        GUILayout.Label("Large ceiling flags (experimental) - Automatic follows the bridge theme");
        int banners=GUILayout.SelectionGrid(prefs.CeilingFlags,Flags.Titles,6);
        GUILayout.Label("Throne appearance (Voidfarer requires the active Voidfarer Pack)");
        int seat=GUILayout.SelectionGrid(prefs.Throne,Thrones,3);
        bool lights=GUILayout.Toggle(prefs.Lighting,"Match lighting");
        bool extras=GUILayout.Toggle(prefs.Crowd,"Match ambient characters (experimental)");
        bool motion=GUILayout.Toggle(prefs.Animate,"Animate added characters");
        bool scripts=GUILayout.Toggle(prefs.OriginalScripts,"Use original ambient scripts where available (experimental)");
        bool audio=GUILayout.Toggle(prefs.Music,"Match background music (bridge and palace)");
        bool environment=GUILayout.Toggle(prefs.EnvironmentSounds,"Match environmental sounds (bridge, quarters and palace)");
        GUILayout.Space(10);
        GUILayout.Label("Dargonus palace theme (experimental) - interior and exterior");
        int palace=GUILayout.SelectionGrid(prefs.PalaceTheme,PalaceLabels,5);
        bool collision=GUILayout.Toggle(prefs.PalaceCollision,"Match palace collision to theme (experimental)");
        if(collision)GUILayout.Label("New obstacles may block party or quest movement. Turn off and reload if a route is blocked.");
        if(palace>=0 && palace<PalaceLabels.Length && selected>=0 && selected<Titles.Length && banners>=0 && banners<Flags.Titles.Length &&
           quarters>=0 && quarters<Titles.Length && seat>=0 && seat<Thrones.Length &&
           (quarters!=prefs.CabinTheme || seat!=prefs.Throne || palace!=prefs.PalaceTheme || banners!=prefs.CeilingFlags || selected!=prefs.Theme || lights!=prefs.Lighting ||
           collision!=prefs.PalaceCollision || hide!=prefs.HideBridgeInteractions || extras!=prefs.Crowd || motion!=prefs.Animate || scripts!=prefs.OriginalScripts || audio!=prefs.Music || environment!=prefs.EnvironmentSounds)) {
            prefs.PalaceCollision=collision;
            prefs.HideBridgeInteractions=hide;
            prefs.CabinTheme=quarters; prefs.Throne=seat; prefs.PalaceTheme=palace; prefs.CeilingFlags=banners; prefs.Theme=selected; prefs.Lighting=lights; prefs.Crowd=extras;
            prefs.Animate=motion; prefs.OriginalScripts=scripts; prefs.Music=audio; prefs.EnvironmentSounds=environment;
            try {prefs.Save(mod); saveError="";}
            catch(Exception e) {saveError="Unable to save settings. See UMM log.";Log(e.ToString());}
        }
        GUILayout.Label("Changes save automatically. Reload a save or re-enter the relevant area to apply.");
        if(Palace.Status.Length>0)GUILayout.Label(Palace.Status);
        if(Palace.PrisonerStatus.Length>0)GUILayout.Label(Palace.PrisonerStatus);
        foreach(var warning in warnings)GUILayout.Label(warning);
        if(saveError.Length!=0)GUILayout.Label(saveError);
        if(Pending())GUILayout.Label("Next bridge load: "+Titles[prefs.Theme]+" / quarters "+Titles[prefs.CabinTheme]+" / flags "+Flags.Titles[prefs.CeilingFlags]+" / throne "+Thrones[prefs.Throne]+
            "\nCurrent settings: "+Titles[theme]+" / quarters "+Titles[cabin]+" / flags "+Flags.Titles[flags]+" / throne "+Thrones[throne]);
        else if(theme==0)GUILayout.Label("Automatic follows the game.");
        if(throneStatus.Length>0)GUILayout.Label(throneStatus);
        if(Flags.Status.Length>0)GUILayout.Label(Flags.Status);
        if(theme!=0 && status.Length>0)GUILayout.Label(status);
        if(bridgePlayback.Count>0) GUILayout.Label(bridgePlayback.Status);
        if(bridgePlayback.Clips.Count>0) GUILayout.Label(bridgePlayback.Clips.Status);
    }
    internal static bool IsBridge(BlueprintAreaPart area) {return area!=null && area.AssetGuid==Bridge;}
    static void Art(BlueprintAreaPart __instance,ref SceneReference __result) { Pick(__instance,false,ref __result); }
    static void Light(BlueprintAreaPart __instance,ref SceneReference __result) { Pick(__instance,true,ref __result); }
    static void Pick(BlueprintAreaPart area,bool light,ref SceneReference result) {
        if(theme==0 || (light && !lighting) || !IsBridge(area)) return;
        try {
            var chosen=light ? area.MainLightScene : area.MainStaticScene;
            if(theme>=2 && theme!=Early) {
                string expected="VoidshipBridge_"+Keys[theme]+(light?"_Light":"_StaticForArt");
                var items=(BlueprintAreaPart.SceneOverride[])Overrides.GetValue(area);
                if(items==null)return;
                foreach(var row in items) {
                    var candidate=light?row.GetLightScene(false):row.GetStaticScene(false);
                    if(candidate!=null && candidate.SceneName==expected) {result=candidate;return;}
                }
            } else if(chosen!=null && chosen.IsDefined) result=chosen;
        } catch(Exception ex) {Log(ex.Message);}
    }
    // Only substitute the value going to Wwise inside the area music handler.
    static IEnumerable<CodeInstruction> MusicIL(IEnumerable<CodeInstruction> code) {
        var ops=new List<CodeInstruction>(code);
        var sites=new List<int>();
        int calls=0;
        for(int i=0;i<ops.Count;i++) {
            var method=ops[i].operand as MethodInfo;
            if(ops[i].opcode!=OpCodes.Call || method==null || !method.IsStatic || method.Name!="SetState" ||
               method.DeclaringType==null || method.DeclaringType.FullName!="AkSoundEngine")continue;
            var parameters=method.GetParameters();
            if(parameters.Length!=2 || parameters[0].ParameterType!=typeof(string) ||
               parameters[1].ParameterType!=typeof(string))continue;
            calls++;
            if(IsMusicSetting(ops,i,sites.Count))sites.Add(i);
        }
        // Three MusicSettingType branches, plus four combat/story calls that
        // must never be redirected. Validate the entire input before editing.
        if(calls!=7 || sites.Count!=3) {
            WarnOnce("Music handler changed. Leaving the game's music selection intact.");
            return ops;
        }
        var filter=AccessTools.Method(typeof(Main),"Track");
        for(int i=sites.Count-1;i>=0;i--)ops.Insert(sites[i],new CodeInstruction(OpCodes.Call,filter));
        return ops;
    }
    static bool IsMusicSetting(List<CodeInstruction> ops,int i,int branch) {
        if(i<5 || i+1>=ops.Count || branch>2 || ops[i+1].opcode!=OpCodes.Pop)return false;
        var guard=ops[i-5].opcode;
        if(guard!=OpCodes.Brfalse && guard!=OpCodes.Brfalse_S)return false;
        if(ops[i-4].opcode!=OpCodes.Ldstr || !Equals(ops[i-4].operand,"MusicSettingType"))return false;
        var source=ops[i-2].operand as FieldInfo;
        var value=ops[i-1].operand as FieldInfo;
        var load=branch==0?OpCodes.Ldarg_0:branch==1?OpCodes.Ldloc_1:OpCodes.Ldloc_0;
        if(ops[i-3].opcode!=load || ops[i-2].opcode!=OpCodes.Ldfld || source==null ||
           source.Name!=(branch==0?"m_OverrideMusicSetting":"MusicSetting") ||
           ops[i-1].opcode!=OpCodes.Ldfld || value==null || value.Name!="Value" ||
           value.FieldType!=typeof(string) || !value.DeclaringType.IsAssignableFrom(source.FieldType))return false;
        // Refuse to split a branch target or an exception region.
        for(int j=i-3;j<=i;j++)if(ops[j].labels.Count!=0 || ops[j].blocks.Count!=0)return false;
        return true;
    }
    static string lastMusicState;
    static string Track(string original) {
        if(Game.Instance==null)return original;
        var area=Game.Instance.CurrentlyLoadedArea;
        bool ship=IsBridge(area);
        if(!ship && (!Palace.IsPeaceful(area) || Palace.CeremonyActive))return original;
        int choice=ship?theme:palaceTheme;
        string[] tracks=ship?Tracks:Palace.Tracks;
        bool match=choice!=0 && music && Array.IndexOf(tracks,original)>0;
        string selected=match?tracks[choice]:original;
        // This runs immediately before Wwise SetState, not after audio playback.
        if(lastMusicState==null || lastMusicState!=original) {
            lastMusicState=original??"";
            Log((ship?"Bridge":"Palace")+" BGM: "+Titles[choice]+" | MusicSettingType "+(original??"<null>")+
                " -> "+(selected??"<null>")+(match?" (matched)":" (unchanged)"));
        }
        return selected;
    }
    // Track only the native group we activated. Leave an already active group alone.
    static GameObject restoredDecals;
    static void ClearDecals() {
        var root=restoredDecals;
        restoredDecals=null;
        if(root!=null)root.SetActive(false);
    }
    static void RestoreDecals() {
        if(restoredDecals!=null)return;
        try {
            var scene=SceneManager.GetSceneByName("VoidshipBridge_Chaos_StaticForArt");
            if(!scene.isLoaded)return;
            foreach(var root in scene.GetRootGameObjects()) {
                if(root.name!="DECALS" || root.activeSelf)continue;
                // This scene's DECALS hierarchy contains only transform groups and decal meshes.
                // Keep the game's individual renderer and child activation states.
                var meshes=root.GetComponentsInChildren<MeshRenderer>(true);
                if(!Array.Exists(meshes,r=>r.name.StartsWith("chaos_sign_decal_",StringComparison.Ordinal)))continue;
                restoredDecals=root;
                root.SetActive(true);
                Log("Enabled Heretical bridge decal group ("+meshes.Length+" meshes)");
                return;
            }
        } catch(Exception e) {ClearDecals();Log("Could not restore Heretical decals: "+e);}
    }
    // Both bridge layouts place the same cage at the same transform. Its top
    // plate spans X -1.6056..1.5770 and Z -26.5866..-23.3861. Stay inside it.
    static class CageFloor {
        static GameObject floor;
        internal static void Apply(Scene scenery) {
            if(floor!=null && floor.scene.handle==scenery.handle)return;
            Clear();
            try {
                const float surface=0.138626f,thickness=0.04f;
                floor=new GameObject("BridgeCustomizer cage floor");
                floor.SetActive(false);
                SceneManager.MoveGameObjectToScene(floor,scenery);
                floor.layer=(int)Owlcat.Runtime.Core.Utility.Layers.GroundNoCamera;
                floor.transform.position=new Vector3(-0.014323f,surface-thickness/2f,-24.986343f);
                floor.AddComponent<BoxCollider>().size=new Vector3(3f,thickness,3f);
                floor.SetActive(true);
                Log("Cage floor active in "+scenery.name+" at Y="+surface);
            } catch(Exception e) {Clear();Log("Could not place cage floor: "+e);}
        }
        internal static void Clear() {
            if(floor!=null){floor.SetActive(false);UnityEngine.Object.Destroy(floor);}
            floor=null;
        }
    }
    // Both Chaos stages and the other convictions use identical central cover.
    // Keep this separate from the ground collider, which must remain walkable
    // for the prisoners' ground checks and must not enter the modifier bounds.
    static class CageObstacle {
        static GameObject obstacle;
        static bool HasCover(Scene scene) {
            if(!scene.isLoaded)return false;
            foreach(var root in scene.GetRootGameObjects()) {
                Transform cover;
                switch(root.name) {
                case "FullChaosCollisions":
                    cover=root.transform.Find("LD_Dynamic_Cover");
                    break;
                case "Light_Chaos_Decorations_Bridge":
                case "FaithPalaceIndoorElements":
                case "HopePalaceIndoorElements":
                    cover=root.transform.Find("Collisions/LD_Dynamic_Cover");
                    break;
                default:continue;
                }
                if(cover==null)continue;
                var modifier=cover.GetComponent<Pathfinding.GridNavmeshModifier>();
                var box=cover.GetComponent<BoxCollider>();
                if(modifier!=null && modifier.isActiveAndEnabled && box!=null && box.enabled)return true;
            }
            return false;
        }
        internal static void Apply(Scene scenery) {
            try {
                for(int i=2;i<Native.Length;i++) {
                    if(!HasCover(SceneManager.GetSceneByName(Native[i])))continue;
                    Clear();
                    Log("Cage obstacle: using native cover in "+Native[i]);
                    return;
                }
                if(obstacle!=null && obstacle.scene.handle==scenery.handle)return;
                Clear();
                obstacle=new GameObject("BridgeCustomizer cage obstacle");
                obstacle.SetActive(false);
                SceneManager.MoveGameObjectToScene(obstacle,scenery);
                obstacle.layer=(int)Owlcat.Runtime.Core.Utility.Layers.NavMeshObstacleDynamic;
                obstacle.transform.position=new Vector3(0f,1.51875f,-24.975002f);
                obstacle.AddComponent<BoxCollider>().size=new Vector3(2.7f,4.05f,4.05f);
                // Awake captures the layer and colliders at activation.
                obstacle.AddComponent<Pathfinding.GridNavmeshModifier>();
                obstacle.SetActive(true);
                Log("Cage obstacle: added temporary grid cover in "+scenery.name);
            } catch(Exception e) {Clear();Log("Could not place cage obstacle: "+e);}
        }
        internal static void Clear() {
            if(obstacle!=null){obstacle.SetActive(false);UnityEngine.Object.Destroy(obstacle);}
            obstacle=null;
        }
    }
    // The rank III decorations live in mechanics, independently of the art scene.
    // Replace native early visuals even for Early so the selection also works
    // before rank III and after the game has hidden the original group.
    static class EarlyChaos {
        static SceneWatch watch;
        static readonly List<Renderer> hidden=new List<Renderer>();
        static readonly List<UnityEngine.Rendering.Volume> volumes=new List<UnityEngine.Rendering.Volume>();
        internal static void Apply() {
            if(watch!=null)return;
            try {
                var names=Conviction(theme)==3?new[]{ExpectedArt,Native[2],Native[3],Native[4]}:new[]{ExpectedArt,Native[3]};
                watch=new SceneWatch(names,Refresh,Clear);
                watch.Start();
            } catch(Exception e) {Clear();Log("Early Heretical decoration override failed: "+e);}
        }
        static void Refresh() {
            Restore();
            var game=Game.Instance;
            if(game==null || !IsBridge(game.CurrentlyLoadedArea) || theme==0){Clear();return;}
            var scene=SceneManager.GetSceneByName(Native[3]);
            var scenery=SceneManager.GetSceneByName(ExpectedArt);
            var art=game.CurrentlyLoadedArea.StaticScene;
            if(!scenery.isLoaded || art==null || art.SceneName!=ExpectedArt){
                CageObstacle.Clear();
                CageFloor.Clear();
                Palace.ReleaseEarlyBridge();
                return;
            }
            if(theme==Early)Palace.BuildEarlyBridge(scenery,lighting);
            if(Conviction(theme)==3) {
                CageFloor.Apply(scenery);
                CageObstacle.Apply(scenery);
            }
            if(!scene.isLoaded)return;
            foreach(var root in scene.GetRootGameObjects()) {
                if(root.name!="Light_Chaos_Decorations_Bridge")continue;
                // Include inactive children in case the etude unhides them later.
                // Keep the map object, surface colliders and navigation intact.
                foreach(Transform group in root.transform) {
                    switch(group.name) {
                    case "props": case "cages": case "banner": case "emblem":
                        foreach(var r in group.GetComponentsInChildren<Renderer>(true)) {
                            if(r.forceRenderingOff)continue;
                            hidden.Add(r);
                            r.forceRenderingOff=true;
                        }
                        break;
                    case "PostProcessingVolumes (stage_1)":
                        foreach(var v in group.GetComponentsInChildren<UnityEngine.Rendering.Volume>(true)) {
                            if(!v.enabled)continue;
                            volumes.Add(v);
                            v.enabled=false;
                        }
                        break;
                    }
                }
                Log("Suppressed early Heretical bridge decorations: "+hidden.Count+" renderers, "+volumes.Count+" volumes");
            }
        }
        static void Restore() {
            foreach(var r in hidden)if(r!=null)r.forceRenderingOff=false;
            foreach(var v in volumes)if(v!=null)v.enabled=true;
            hidden.Clear();
            volumes.Clear();
        }
        internal static void Clear() {
            if(watch!=null){watch.Stop();watch=null;}
            CageObstacle.Clear();
            CageFloor.Clear();
            Palace.ReleaseEarlyBridge();
            Restore();
        }
    }
    static void Clear() {
        status="Waiting for bridge";
        EarlyChaos.Clear();
        BridgeInteractions.Clear();
        Palace.Clear();
        ClearDecals();
        Flags.Clear();
        StopCrowd();
        NativeCrowd.Clear();
    }
    static void ReleaseTemporary() {
        bridgePlayback.Clear();
        var old=temporary; temporary=null; temporaryArt=0;
        if(old!=null) try {old.Dispose();}catch(Exception e){Log(e.ToString());}
    }
    static void StopCrowd() {
        if(crowdWatch!=null){crowdWatch.Stop();crowdWatch=null;}
        ReleaseTemporary();
        NativeCrowd.ClearBridge();
    }
    static string ExpectedArt {get{return theme==1 || theme==Early?"VoidshipBridge_Static":"VoidshipBridge_"+Keys[theme]+"_StaticForArt";}}
    static void Populate() {
        if(theme==0 && flags==0)return;
        try {
            var game=Game.Instance;
            if(game==null || !IsBridge(game.CurrentlyLoadedArea) || crowdWatch!=null)return;
            if(flags!=0)Flags.Apply(flags);
            if(theme==3)RestoreDecals();
            if(theme==0)return;
            status="Active bridge: "+Titles[theme];
            if(InteractionOverride!=0)BridgeInteractions.Apply();
            EarlyChaos.Apply();
            if(!crowd || !NativeCrowd.Ready)return;
            crowdWatch=new SceneWatch(new[]{ExpectedArt,Native[2],Native[3],Native[4]},RefreshCrowd,StopCrowd);
            crowdWatch.Start();
        } catch(Exception e) {StopCrowd();status="Crowd interrupted. See UMM log.";Log(e.ToString());}
    }
    // A native conviction scene can arrive, disappear or be replaced without
    // an area transition. Keep the existing temporary actors when still valid.
    static void RefreshCrowd() {
        NativeCrowd.ClearBridge();
        var game=Game.Instance;
        if(game==null || !IsBridge(game.CurrentlyLoadedArea)){StopCrowd();return;}
        var scene=game.CurrentlyLoadedArea.StaticScene;
        var art=SceneManager.GetSceneByName(ExpectedArt);
        if(scene==null || scene.SceneName!=ExpectedArt || !art.isLoaded) {
            ReleaseTemporary();status="Waiting for bridge scenery";return;
        }
        int style=Conviction(theme);
        bool matching=style>=2 && SceneManager.GetSceneByName(Native[style]).isLoaded;
        if(temporary!=null && (matching || temporaryArt!=art.handle))ReleaseTemporary();
        for(int i=2;i<Native.Length;i++) {
            var native=SceneManager.GetSceneByName(Native[i]);
            if(i!=style && native.isLoaded)NativeCrowd.Track(native);
        }
        if(matching){status="Using native crowd";Log(status);return;}
        if(theme==1){status="Active bridge: "+Titles[theme];return;}
        if(temporary!=null)return;
        temporaryArt=art.handle;
        var spots=style==2?Crowds.fate:style==3?Crowds.chaos:Crowds.hope;
        // Deliberately detached from AreaPersistentState and Player.CrossSceneState.
        temporary=new SceneEntitiesState(scene.SceneName) { SkipSerialize=true };
        int count=0;
        foreach(var spot in spots) {
            try {
                var bp=ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(spot.Id);
                if(bp==null)continue;
                var unit=game.EntitySpawner.SpawnLightweightUnit(bp,spot.Point,Quaternion.Euler(0,spot.Yaw,0),temporary,null);
                if(unit!=null) {
                    count++;
                    if(animate) bridgePlayback.Add(unit,spot.Routine,temporary);
                }
            } catch(Exception error) {Log("Skipped "+spot.Id+"  "+error.Message);}
        }
        status="Ambient characters requested: "+count+" / "+spots.Length; Log(status);
    }
 }
}
