using System;
using System.Collections.Generic;
using HarmonyLib;
using Kingmaker.Code.UI.MVVM.VM.Overtips.MapObject;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View.MapObjects;
using Kingmaker.View.MapObjects.InteractionComponentBase;
using Pathfinding;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BridgeCustomizer {
 internal static class BridgeInteractions {
    static readonly List<Behaviour> obstacles=new List<Behaviour>();
    static readonly List<Collider> colliders=new List<Collider>();
    static readonly List<Renderer> meshes=new List<Renderer>();

    internal static void Install(Harmony h) {
        h.Patch(AccessTools.Method(typeof(OvertipMapObjectVM),"CheckNeedOvertip",new[]{typeof(MapObjectEntity)}),
            postfix:new HarmonyMethod(typeof(BridgeInteractions),"Overtip"));
        h.Patch(AccessTools.PropertyGetter(typeof(MapObjectView),"HighlightOnHover"),
            postfix:new HarmonyMethod(typeof(BridgeInteractions),"FilterView"));
        // The pointer scores direct interactions independently of overtip visibility.
        h.Patch(AccessTools.Method(typeof(ClickMapObjectHandler),"CheckMapObject",new[]{typeof(MapObjectView)}),
            postfix:new HarmonyMethod(typeof(BridgeInteractions),"FilterClick"));
        h.Patch(AccessTools.Method(typeof(ClickMapObjectHandler),"TryInteract",new[]{typeof(InteractionPart),
            typeof(List<BaseUnitEntity>),typeof(bool),typeof(Kingmaker.Interaction.IInteractionVariantActor)}),
            prefix:new HarmonyMethod(typeof(BridgeInteractions),"AllowInteraction"));
    }

    // The UI can request markers before OnAreaDidLoad. Use the same scene
    // and direct-child whitelist as the collision pass, never InteractionPart.Enabled
    // (its backing field is serialized into the save).
    static int Replaced(Scene scene) {
        int selected=Main.InteractionOverride;
        if(selected==0)return 0;
        string name=scene.name;
        for(int i=2;i<Main.Native.Length;i++)
            if(i!=selected && string.Equals(name,Main.Native[i],StringComparison.OrdinalIgnoreCase))return i;
        return 0;
    }
    static bool Marker(int style,string name) {
        switch(style) {
            case 2:return name=="Altar" || name=="Faith_Bark_Altar" || name=="Faith_Bark_book" ||
                name=="Faith_Bark_book (1)" || name=="Faith_Bark_book (2)";
            // Bark_Chaos (4) and ChaosAltart_Worship belong to the quarters.
            case 3:return name=="Bark_Chaos" || name=="Bark_Chaos (1)" ||
                name=="Bark_Chaos (2)" || name=="Bark_Chaos (3)";
            case 4:return name=="HopeBark" || name=="HopeBark (1)" || name=="HopeBark (2)" ||
                name=="HopeBark (3)" || name=="HopeBark (4)" || name=="HopeBark (5)" || name=="HopeBark (6)";
            default:return false;
        }
    }
    static bool Hidden(MapObjectView view) {
        if(view==null)return false;
        // The prayer target is separate from the inspection marker. Its scene
        // ID also identifies it if the game reparents the view after loading.
        if(view.UniqueId=="17da9888-d3d9-4dfd-9f63-8dff641511fe")
            return Main.InteractionOverride!=0 && Main.InteractionOverride!=2;
        int style=Replaced(view.gameObject.scene);
        if(style==0)return false;
        var parent=view.transform.parent;
        return parent!=null && parent.parent==null && parent.name=="Interactions" && Marker(style,view.name);
    }
    static void Overtip(MapObjectEntity __0,ref bool __result) {
        if(__result && Main.InteractionOverride!=0 && __0!=null && Hidden(__0.View))__result=false;
    }
    static void FilterView(MapObjectView __instance,ref bool __result) {
        if(__result && Main.InteractionOverride!=0 && Hidden(__instance))__result=false;
    }
    static void FilterClick(MapObjectView __0,ref bool __result) {
        FilterView(__0,ref __result);
    }
    static bool AllowInteraction(InteractionPart __0,ref bool __result) {
        if(Main.InteractionOverride==0 || __0==null || !Hidden(__0.View))return true;
        __result=false;
        return false;
    }

    internal static void Apply() {
        SceneManager.sceneLoaded-=Loaded;
        SceneManager.sceneLoaded+=Loaded;
        for(int i=2;i<Main.Native.Length;i++) {
            var scene=SceneManager.GetSceneByName(Main.Native[i]);
            if(scene.isLoaded)Loaded(scene,LoadSceneMode.Additive);
        }
    }
    static void Loaded(Scene scene,LoadSceneMode mode) {
        int style=Replaced(scene);
        if(style==0)return;
        try {
            int count=0,previous=obstacles.Count;
            foreach(var root in scene.GetRootGameObjects()) {
                var t=root.transform;
                if(root.name=="Interactions") {
                    foreach(Transform child in t) {
                        if(Marker(style,child.name)){Hide(child);count++;}
                        else if(style==2 && child.name=="AltarV1")Hide(child);
                    }
                } else if(style==2 && root.name=="AltarV2")Hide(t);
                else if(style==3 && root.name=="FullChaosCollisions")Hide(t.Find("LD_Dynamic_Cover"));
                else if((style==2 && root.name=="FaithPalaceIndoorElements") ||
                        (style==3 && root.name=="Light_Chaos_Decorations_Bridge") ||
                        (style==4 && root.name=="HopePalaceIndoorElements"))
                    Hide(t.Find("Collisions/LD_Dynamic_Cover"));
            }
            Main.Log("Hidden bridge interactions in "+scene.name+": "+count+" markers, "+(obstacles.Count-previous)+" navigation obstacles");
        } catch(Exception e) {Clear();Main.Log("Bridge interaction override failed: "+e);}
    }
    static void Hide(Transform target) {
        if(target==null)return;
        // Unregister the grid modifiers while the collider bounds are intact.
        foreach(var c in target.GetComponentsInChildren<GridNavmeshModifier>(true))Disable(c);
        foreach(var c in target.GetComponentsInChildren<NavmeshCut>(true))Disable(c);
        foreach(var c in target.GetComponentsInChildren<Collider>(true))
            if(c.enabled){colliders.Add(c);c.enabled=false;}
        foreach(var r in target.GetComponentsInChildren<Renderer>(true))
            if(!r.forceRenderingOff){meshes.Add(r);r.forceRenderingOff=true;}
    }
    static void Disable(Behaviour c) {
        if(c.enabled){obstacles.Add(c);c.enabled=false;}
    }
    internal static void Clear() {
        SceneManager.sceneLoaded-=Loaded;
        foreach(var r in meshes)if(r!=null)r.forceRenderingOff=false;
        foreach(var c in colliders)if(c!=null)c.enabled=true;
        foreach(var c in obstacles)if(c!=null)c.enabled=true;
        meshes.Clear();colliders.Clear();obstacles.Clear();
    }
 }
}
