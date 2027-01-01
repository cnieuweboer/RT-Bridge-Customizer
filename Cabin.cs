using System;
using Pathfinding;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BridgeCustomizer {
 // The quarters are an area part of the bridge. They can reuse the palace
 // decoration lifetime and asset cache because those areas never coexist.
 internal static partial class Palace {
    static bool inCabin;
    // Both stages use CB (base). Only Full adds CH (later braziers and censers).
    static bool MatchesLayout(string key,string line) {
        if(key=="C3")return line.StartsWith("CB|",StringComparison.Ordinal) || line.StartsWith("CH|",StringComparison.Ordinal);
        return line.StartsWith(key+"|",StringComparison.Ordinal);
    }
    // The Iconoclast root also includes bridge cover. Cabin decorations
    // are at world X 107..148, well separated from the bridge at -23..21.
    static bool CabinProp(Component c) {
        float x=c.transform.position.x;
        return x>=100 && x<=155;
    }
    static void HideCabinProps(GameObject root) {
        HideSounds(root);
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
            var art=SceneManager.GetSceneByName(CabinArt);
            if(!art.isLoaded){Release();Status="";return;}
            int mask=0;
            for(int i=2;i<=4;i++)if(SceneManager.GetSceneByName(Main.Native[i]).isLoaded)mask|=1<<i;
            Release();
            Status="Captain's quarters: "+Main.Titles[choice];
            int style=Main.Conviction(choice);
            bool native=style==1?mask==0:(mask & (1<<style))!=0;
            bool nativeChaos=native && style==3;
            if(native && !nativeChaos)Status+=" (native)";
            // Preserve native base props and prisoners. The mechanics scene can
            // be present at either stage, so control the late group separately.
            if((!native && style>=2) || (nativeChaos && choice==3)) {
                group=new GameObject("BridgeCustomizer quarters");
                group.SetActive(false);
                SceneManager.MoveGameObjectToScene(group,art);
                string key=nativeChaos?"CH":choice==Main.Early?"CB":"C"+choice;
                Build(key);
                BuildEffects(key);
                BuildSounds(key);
            }
            if(nativeChaos) {
                foreach(var root in SceneManager.GetSceneByName(Main.Native[3]).GetRootGameObjects())
                    if(root.name=="Hard_Chaos_Decorations_Cabin")HideCabinProps(root);
            }
            for(int i=2;i<=4;i++)if(i!=style && (mask & (1<<i))!=0)
                HideCabin(SceneManager.GetSceneByName(Main.Native[i]),i);
            if(group!=null)group.SetActive(true);
            if(style==3 && !native)SpawnPrisoners(art.name);
            Main.Log(Status+" hidden="+hidden.Count+" replaced obstacles="+hiddenCuts.Count);
        } catch(Exception e) {
            Clear();
            Status="Captain's quarters unchanged. See UMM log.";
            Main.Log(Status+" "+e);
        }
    }
 }
}
