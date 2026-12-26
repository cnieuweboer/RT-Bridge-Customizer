using System;
using System.Collections.Generic;
using Pathfinding;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BridgeCustomizer {
 // The quarters are an area part of the bridge. They can reuse the palace
 // decoration lifetime and asset cache because those areas never coexist.
 internal static partial class Palace {
    static bool inCabin;
    static readonly List<NavmeshCut> hiddenCuts=new List<NavmeshCut>();
    static readonly List<MeshCollider> hiddenSurfaces=new List<MeshCollider>();
    static readonly int[] cabinScenes=new int[5];

    static void RestoreCabinCollision() {
        foreach(var c in hiddenCuts)if(c!=null)c.enabled=true;
        foreach(var c in hiddenSurfaces)if(c!=null)c.enabled=true;
        hiddenCuts.Clear();
        hiddenSurfaces.Clear();
    }

    // Only the active rectangular cuts authored for these decorations.
    // Configure them before the parent is activated and registered with A*.
    static void AddCabinCut(string[] r) {
        var t=Child("Cabin obstacle",group.transform);
        Pose(t,r,2);
        var cut=t.gameObject.AddComponent<NavmeshCut>();
        cut.type=NavmeshCut.MeshType.Rectangle;
        cut.rectangleSize=new Vector2(Number(r,12),Number(r,13));
        cut.height=Number(r,14);
        cut.center=Vec(r,15);
        cut.useRotationAndScale=r[18]=="1";
        cut.cutsAddedGeom=true;
        cut.isDual=false;
    }

    // The Iconoclast root also includes bridge cover. Cabin decorations
    // are at world X 107..148, well separated from the bridge at -23..21.
    static bool CabinProp(Component c) {
        float x=c.transform.position.x;
        return x>=100 && x<=155;
    }
    static void HideCabinProps(GameObject root) {
        foreach(var r in root.GetComponentsInChildren<Renderer>(true)) {
            if(!CabinProp(r) || r.forceRenderingOff)continue;
            hidden.Add(r); r.forceRenderingOff=true;
        }
        foreach(var light in root.GetComponentsInChildren<Light>(true)) {
            if(!CabinProp(light) || !light.enabled)continue;
            hiddenLights.Add(light); light.enabled=false;
        }
        foreach(var c in root.GetComponentsInChildren<MeshCollider>(true)) {
            if(!CabinProp(c) || !c.enabled || c.isTrigger || c.gameObject.layer!=27)continue;
            hiddenSurfaces.Add(c); c.enabled=false;
        }
        foreach(var c in root.GetComponentsInChildren<NavmeshCut>(true)) {
            if(!CabinProp(c) || !c.enabled)continue;
            hiddenCuts.Add(c); c.enabled=false;
        }
    }
    static void HideCabin(Scene scene,int style) {
        foreach(var root in scene.GetRootGameObjects()) {
            string n=root.name;
            if(style==2) {
                if(n=="SoukMark_reactivity") {
                    var child=root.transform.Find("FaithPalaceIndoorElements");
                    if(child!=null)HideCabinProps(child.gameObject);
                }
                // All 121 wick targets belong to the quarters.
                if(n=="CandleComposite00 (1)")Hide(root);
            } else if(style==3) {
                if(n=="Spawners")NativeCrowd.TrackCaptives(root,true);
                else if(n=="Base_Chaos_Decorations_Cabin" || n=="Hard_Chaos_Decorations_Cabin")HideCabinProps(root);
            } else if(style==4 && (n=="HopePalaceIndoorElements" ||
                n.StartsWith("Carpet_group_",StringComparison.Ordinal) ||
                n.StartsWith("reactivity_hope_plate_decal",StringComparison.Ordinal)))HideCabinProps(root);
        }
    }

    static void RefreshCabin() {
        try {
            var art=SceneManager.GetSceneByName("VoidshipBridge_RTCabin_StaticForArt");
            if(!art.isLoaded) {
                if(lastMask!=-1){Release();lastMask=-1;Status="";}
                return;
            }
            int mask=0;
            bool changed=cabinScenes[0]!=art.handle;
            cabinScenes[0]=art.handle;
            for(int i=2;i<=4;i++) {
                var scene=SceneManager.GetSceneByName(Main.Native[i]);
                int handle=scene.isLoaded?scene.handle:0;
                if(scene.isLoaded)mask|=1<<i;
                if(cabinScenes[i]!=handle)changed=true;
                cabinScenes[i]=handle;
            }
            if(!changed && mask==lastMask)return;
            Release();
            lastMask=mask;
            Status="Captain's quarters: "+Titles[choice];
            bool native=choice==1?mask==0:(mask & (1<<choice))!=0;
            if(native)Status+=" (native)";
            if(!native && choice>=2) {
                group=new GameObject("BridgeCustomizer quarters");
                group.SetActive(false);
                SceneManager.MoveGameObjectToScene(group,art);
                string key="C"+choice;
                Build(key);
                BuildEffects(key);
            }
            for(int i=2;i<=4;i++)if(i!=choice && (mask & (1<<i))!=0)
                HideCabin(SceneManager.GetSceneByName(Main.Native[i]),i);
            if(group!=null)group.SetActive(true);
            if(choice==3 && !native)SpawnPrisoners(art.name);
            Main.Log(Status+" hidden="+hidden.Count+" replaced obstacles="+hiddenCuts.Count);
        } catch(Exception e) {
            Clear();
            Status="Captain's quarters unchanged. See UMM log.";
            Main.Log(Status+" "+e);
        }
    }
 }
}
