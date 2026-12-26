using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Kingmaker;
using Kingmaker.DLC;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.View.Spawners;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
using UMM = UnityModManagerNet.UnityModManager;

namespace BridgeCustomizer {
 public class Settings : UMM.ModSettings {
    public bool OriginalScripts=true;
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
    static readonly string[] Titles = {"Automatic","Default","Dogmatic","Heretical","Iconoclast"};
    static readonly string[] Thrones = {"Automatic","Original","Voidfarer"};
    static readonly string[] Keys = {"","","Faith","Chaos","Hope"};
    static readonly string[] Tracks = {"","Hub","FaithHubSoulmark","ChaosSoulmark","HopeHubSoulmark"};
    internal static readonly string[] Native = {"","","VoidshipBridge_SoulMarkFate_Mechanics","VoidshipBridge_SoulMarkChaos_Mechanics","VoidshipBridge_SoulMarkHope_Mechanics"};
    static readonly FieldInfo Overrides=AccessTools.Field(typeof(BlueprintAreaPart),"m_SceneOverrides");
    static Settings prefs;
    static int theme,flags,throne,cabin;
    static bool regularBridge;
    static string throneStatus="";
    static bool lighting,crowd,music,animate;
    static string saveError="";
    static UMM.ModEntry entry;
    static SceneEntitiesState temporary;
    static IDisposable subscription;
    sealed class BridgeEvents : IAreaHandler {
        public void OnAreaBeginUnloading() { Clear(); }
        public void OnAreaDidLoad() { Palace.Apply(prefs.PalaceTheme,cabin); Populate(); }
    }
    static readonly List<Renderer> hidden=new List<Renderer>();
    static string status="Waiting for bridge";
    internal static void Log(string text) {entry.Logger.Log(text);}
    public static bool Load(UMM.ModEntry mod) {
        entry=mod; prefs=UMM.ModSettings.Load<Settings>(mod) ?? new Settings();
        if(prefs.CabinTheme<0 || prefs.CabinTheme>=Titles.Length)prefs.CabinTheme=0;
        if(prefs.Theme<0 || prefs.Theme>=Titles.Length) prefs.Theme=0;
        if(prefs.CeilingFlags<0 || prefs.CeilingFlags>=Flags.Titles.Length)prefs.CeilingFlags=0;
        if(prefs.Throne<0 || prefs.Throne>=Thrones.Length)prefs.Throne=0;
        if(prefs.PalaceTheme<0 || prefs.PalaceTheme>=Titles.Length)prefs.PalaceTheme=0;
        ApplySelection();
        mod.OnGUI=Draw;
        var h=new Harmony("local.rogue.trader.bridgecustomizer");
        try {
            if(Overrides==null) throw new MissingFieldException("m_SceneOverrides");
            h.Patch(AccessTools.PropertyGetter(typeof(BlueprintAreaPart),"StaticScene"),postfix:Patch("Art"));
            h.Patch(AccessTools.PropertyGetter(typeof(BlueprintAreaPart),"LightScene"),postfix:Patch("Light"));
            var load=AccessTools.Method(typeof(Game),"LoadArea",new Type[]{
                typeof(BlueprintArea),typeof(BlueprintAreaEnterPoint),typeof(AutoSaveMode),typeof(SaveInfo),typeof(Action)});
            if(load==null) throw new MissingMethodException("Game.LoadArea");
            h.Patch(load,prefix:Patch("BeforeLoad"));
            h.Patch(AccessTools.Method(typeof(DlcVisualSwitch),"Start"),postfix:Patch("SelectThrone"));
            h.Patch(AccessTools.Method(AccessTools.TypeByName("Kingmaker.Visual.Sound.MusicStateHandler"),"HandleUpdateArea"),transpiler:Patch("MusicIL"));
            subscription=EventBus.Subscribe((object)new BridgeEvents());
            mod.OnUpdate=Update;
            Log("Loaded "+Titles[theme]); return true;
        } catch(Exception e) { if(subscription!=null)subscription.Dispose(); h.UnpatchAll(h.Id); Log(e.ToString()); return false; }
    }
    static HarmonyMethod Patch(string name) {return new HarmonyMethod(AccessTools.Method(typeof(Main),name));}
    // The full area load is shared by save loads and ordinary travel.
    // Keep the previous values until the destination bridge starts loading.
    static void BeforeLoad(BlueprintArea __0) {
        regularBridge=IsBridge(__0);
        throneStatus="";
        if(!regularBridge)return;
        ApplySelection();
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
        cabin=prefs.CabinTheme; throne=prefs.Throne;
        flags=prefs.CeilingFlags; theme=prefs.Theme; lighting=prefs.Lighting; crowd=prefs.Crowd;
        music=prefs.Music; animate=prefs.Animate;
        NativePlayback.Enabled=prefs.OriginalScripts;
    }
    static bool Pending() {
        return cabin!=prefs.CabinTheme || throne!=prefs.Throne || flags!=prefs.CeilingFlags || theme!=prefs.Theme || lighting!=prefs.Lighting || crowd!=prefs.Crowd ||
            music!=prefs.Music || animate!=prefs.Animate || NativePlayback.Enabled!=prefs.OriginalScripts;
    }
    static void Update(UMM.ModEntry mod,float dt) {
        Palace.Update(dt);
        if(!Palace.HasPrisoners && (theme<2 || !crowd || !animate))return;
        NativePlayback.Update(dt);
        Ambient.Update(mod,dt);
    }
    static void Draw(UMM.ModEntry mod) {
        GUILayout.Label("Bridge theme");
        int selected=GUILayout.SelectionGrid(prefs.Theme,Titles,5);
        GUILayout.Label("Captain's quarters theme (experimental)");
        int quarters=GUILayout.SelectionGrid(prefs.CabinTheme,Titles,5);
        GUILayout.Label("Large ceiling flags (experimental) - Automatic follows the bridge theme");
        int banners=GUILayout.SelectionGrid(prefs.CeilingFlags,Flags.Titles,6);
        GUILayout.Label("Throne appearance (Voidfarer requires the active Voidfarer Pack)");
        int seat=GUILayout.SelectionGrid(prefs.Throne,Thrones,3);
        bool lights=GUILayout.Toggle(prefs.Lighting,"Match lighting");
        bool extras=GUILayout.Toggle(prefs.Crowd,"Match ambient characters (experimental)");
        bool motion=GUILayout.Toggle(prefs.Animate,"Animate added characters");
        bool scripts=GUILayout.Toggle(prefs.OriginalScripts,"Use original ambient scripts where available (experimental)");
        bool audio=GUILayout.Toggle(prefs.Music,"Match background music");
        GUILayout.Space(10);
        GUILayout.Label("Dargonus palace theme (experimental) - interior and exterior");
        int palace=GUILayout.SelectionGrid(prefs.PalaceTheme,Titles,5);
        if(palace>=0 && palace<Titles.Length && selected>=0 && selected<Titles.Length && banners>=0 && banners<Flags.Titles.Length &&
           quarters>=0 && quarters<Titles.Length && seat>=0 && seat<Thrones.Length &&
           (quarters!=prefs.CabinTheme || seat!=prefs.Throne || palace!=prefs.PalaceTheme || banners!=prefs.CeilingFlags || selected!=prefs.Theme || lights!=prefs.Lighting ||
           extras!=prefs.Crowd || motion!=prefs.Animate || scripts!=prefs.OriginalScripts || audio!=prefs.Music)) {
            prefs.CabinTheme=quarters; prefs.Throne=seat; prefs.PalaceTheme=palace; prefs.CeilingFlags=banners; prefs.Theme=selected; prefs.Lighting=lights; prefs.Crowd=extras;
            prefs.Animate=motion; prefs.OriginalScripts=scripts; prefs.Music=audio;
            try {prefs.Save(mod); saveError="";}
            catch(Exception e) {saveError="Unable to save settings. See UMM log.";Log(e.ToString());}
        }
        GUILayout.Label("Changes save automatically. Reload a save or re-enter the relevant area to apply.");
        if(Palace.Status.Length>0)GUILayout.Label(Palace.Status);
        if(saveError.Length!=0)GUILayout.Label(saveError);
        if(Pending())GUILayout.Label("Next bridge load: "+Titles[prefs.Theme]+" / quarters "+Titles[prefs.CabinTheme]+" / flags "+Flags.Titles[prefs.CeilingFlags]+" / throne "+Thrones[prefs.Throne]+
            "\nCurrent settings: "+Titles[theme]+" / quarters "+Titles[cabin]+" / flags "+Flags.Titles[flags]+" / throne "+Thrones[throne]);
        else if(theme==0)GUILayout.Label("Automatic follows the game.");
        if(throneStatus.Length>0)GUILayout.Label(throneStatus);
        if(Flags.Status.Length>0)GUILayout.Label(Flags.Status);
        if(theme!=0 && status.Length>0)GUILayout.Label(status);
        if(NativePlayback.Count>0) GUILayout.Label(NativePlayback.Status);
        if(Ambient.Count>0) GUILayout.Label(Ambient.Status);
    }
    internal static bool IsBridge(BlueprintAreaPart area) {return area!=null && area.AssetGuid==Bridge;}
    static void Art(BlueprintAreaPart __instance,ref SceneReference __result) { Pick(__instance,false,ref __result); }
    static void Light(BlueprintAreaPart __instance,ref SceneReference __result) { Pick(__instance,true,ref __result); }
    static void Pick(BlueprintAreaPart area,bool light,ref SceneReference result) {
        if(theme==0 || (light && !lighting) || !IsBridge(area)) return;
        try {
            var chosen=light ? area.MainLightScene : area.MainStaticScene;
            if(theme>=2) {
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
        foreach(var op in code) {
            var target=op.operand as MethodInfo;
            if(op.opcode==OpCodes.Call && target!=null && target.Name=="SetState" &&
               target.DeclaringType.Name=="AkSoundEngine" && target.GetParameters().Length==2 &&
               target.GetParameters()[1].ParameterType==typeof(string))
                yield return new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Main),"Track"));
            yield return op;
        }
    }
    static string Track(string original) {
        if(theme==0 || !music)return original;
        if(original!="Hub" && original!="FaithHubSoulmark" && original!="HopeHubSoulmark" && original!="ChaosSoulmark") return original;
        return Game.Instance!=null && IsBridge(Game.Instance.CurrentlyLoadedArea) ? Tracks[theme] : original;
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
    static void Clear() {
        status="Waiting for bridge";
        Palace.Clear();
        ClearDecals();
        Flags.Clear();
        NativePlayback.Clear();
        Ambient.Clear();
        foreach(var renderer in hidden) if(renderer!=null) renderer.forceRenderingOff=false;
        hidden.Clear();
        var old=temporary; temporary=null;
        if(old!=null) try {old.Dispose();}catch(Exception e){Log(e.ToString());}
    }
    static void Populate() {
        if(theme==0 && flags==0)return;
        try {
            var game=Game.Instance;
            if(game==null || !IsBridge(game.CurrentlyLoadedArea) || temporary!=null)return;
            if(flags!=0)Flags.Apply(flags);
            if(theme==3)RestoreDecals();
            if(theme==0)return;
            status="Active bridge: "+Titles[theme];
            if(!crowd)return;
            if(theme>=2 && SceneManager.GetSceneByName(Native[theme]).isLoaded) {
                status="Using native crowd"; Log(status); return;
            }
            var scene=game.CurrentlyLoadedArea.StaticScene;
            if(scene==null || !SceneManager.GetSceneByName(scene.SceneName).isLoaded)return;
            if(theme==1 && scene.SceneName!="VoidshipBridge_Static")return;
            if(theme>=2 && scene.SceneName!="VoidshipBridge_"+Keys[theme]+"_StaticForArt")return;
            for(int i=2;i<Native.Length;i++) {
                var native=SceneManager.GetSceneByName(Native[i]);
                if(i==theme || !native.isLoaded)continue;
                foreach(var root in native.GetRootGameObjects())
                foreach(var spawn in root.GetComponentsInChildren<UnitSpawner>(false)) {
                    string n=spawn.name;
                    if(!(n.StartsWith("Back_NPC_") || n.StartsWith("Chaos_NPC_") || n.StartsWith("Hope_CrewMemberNavy")))continue;
                    if(spawn.Data==null || !spawn.HasSpawned)continue;
                    var actor=spawn.SpawnedUnit;
                    if(actor==null || actor.View==null)continue;
                    foreach(var renderer in actor.View.GetComponentsInChildren<Renderer>(true)) {
                        if(renderer.forceRenderingOff)continue;
                        hidden.Add(renderer); renderer.forceRenderingOff=true;
                    }
                }
            }
            if(theme==1)return;

            var spots=theme==2?Crowds.fate:theme==3?Crowds.chaos:Crowds.hope;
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
                    if(animate) NativePlayback.Add(unit,spot.Routine,temporary);
                }
                } catch(Exception error) {Log("Skipped "+spot.Id+"  "+error.Message);}
            }
            status="Ambient characters requested: "+count+" / "+spots.Length; Log(status);
        } catch(Exception e) {status="Crowd interrupted. See UMM log.";Log(e.ToString());}
    }
 }
}
