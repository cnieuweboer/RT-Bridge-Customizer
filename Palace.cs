using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Kingmaker;
using Kingmaker.BundlesLoading;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace BridgeCustomizer {
 internal static partial class Palace {
    const string Interior="02e31edd59054fd79a12ea0293f30660";
    const string Exterior="be6db75d9f6e4498bfa4531f58dcfb4a";
    // The indoor blueprint and scene really do use "Roguer".
    const string Indoor="RoguerTraderPalaceIndoorPeaceful";
    const string Outdoor="RogueTraderPalacePeaceful";
    static readonly string[] Styles={"","Default","Faith","Chaos","Hope"};
    static readonly string[] Titles={"Automatic","Default","Dogmatic","Heretical","Iconoclast"};
    static readonly HashSet<string> ArtRoots=new HashSet<string>{
        "ChaosPalaceIndoorElemetnts","FaithPalaceIndoorElements","HopePalaceIndoorElements",
        "OutdoorChaosPalaceElemetnts","OutdoorFaithPalaceElements","OutdoorHopePalaceElements","Globe"
    };
    static readonly Dictionary<string,AssetBundle> bundles=new Dictionary<string,AssetBundle>();
    static readonly List<Renderer> hidden=new List<Renderer>();
    static GameObject group;
    static bool inside;
    static bool matchCollision;
    static int choice;
    static SceneWatch watch;
    const string CabinArt="VoidshipBridge_RTCabin_StaticForArt";
    const string Legacy=Outdoor+"_Deafaul_Mechanics";
    internal const string Ceremony=Outdoor+"_CoronationCeremony_Mechanics";
    internal static readonly string[] Tracks={"","ImperialWorld","FaithDargonusSoulmark","ChaosSoulmark","HopeDargonusSoulmark"};
    internal static bool IsPeaceful(Kingmaker.Blueprints.Area.BlueprintAreaPart area) {
        return area!=null && (area.AssetGuid==Interior || area.AssetGuid==Exterior);
    }
    internal static bool IsInside(Kingmaker.Blueprints.Area.BlueprintAreaPart area) {return area.AssetGuid==Interior;}
    internal static bool CeremonyActive {get{return SceneManager.GetSceneByName(Ceremony).isLoaded;}}
    internal static string Status="";

    static string AreaName {get{return inside?Indoor:Outdoor;}}
    static string DecorationName(int style) {
        return AreaName+"_"+Styles[style]+(inside?"Decoration_Mechanics":"Decorations_Mechanics");
    }
    static string[] WatchedScenes() {
        if(inCabin)return new[]{CabinArt,Main.Native[2],Main.Native[3],Main.Native[4]};
        return new[]{AreaName+"_Static_ForArt",inside?Indoor+"_Mechanics":Legacy,Ceremony,
            DecorationName(2),DecorationName(3),DecorationName(4)};
    }

    static void Release() {
        ReleaseSounds();
        ClearExtras();
        foreach(var r in hidden)if(r!=null)r.forceRenderingOff=false;
        hidden.Clear();
        if(group!=null){group.SetActive(false); Object.Destroy(group);}
        group=null;
        ClearPalaceVisuals();
        RestoreDecorationCollision();
        ReleaseBundles(bundles);
    }
    static void ReleaseBundles(Dictionary<string,AssetBundle> cache) {
        foreach(var name in cache.Keys) {
            try {BundlesLoadService.Instance.UnloadBundle(name);}
            catch(Exception e){Main.Log("Palace bundle release: "+e.Message);}
        }
        cache.Clear();
    }
    internal static void Clear() {
        if(watch!=null){watch.Stop();watch=null;}
        inCabin=false; choice=0; Status="";
        Release();
    }
    internal static void Apply(int desired,int quarters,bool collision) {
        if(choice!=0)Clear();
        if(Game.Instance==null)return;
        var area=Game.Instance.CurrentlyLoadedArea;
        inCabin=Main.IsBridge(area);
        if(inCabin)desired=quarters;
        else if(!IsPeaceful(area))return;
        if(desired==0)return;
        inside=area.AssetGuid==Interior;
        matchCollision=!inCabin && collision;
        choice=desired;
        watch=new SceneWatch(WatchedScenes(),inCabin?(Action)RefreshCabin:Refresh,Clear);
        watch.Start();
    }
    internal static bool NeedsAnimationUpdate {get{return prisoners!=null && captivePlayback.NeedsUpdate;}}
    internal static void UpdateAnimations(float dt) {
        if(prisoners!=null)captivePlayback.Update(dt);
    }
    static void Hide(GameObject root) {
        HideSounds(root);
        if(matchCollision && root.name!="CandleComposite00")HidePalaceCollision(root);
        foreach(var light in root.GetComponentsInChildren<Light>(true)) {
            if(!light.enabled)continue;
            hiddenLights.Add(light);
            light.enabled=false;
        }
        foreach(var r in root.GetComponentsInChildren<Renderer>(true)) {
            if(r.forceRenderingOff)continue;
            hidden.Add(r);
            r.forceRenderingOff=true;
        }
    }
    static void Refresh() {
        try {
            var art=SceneManager.GetSceneByName(AreaName+"_Static_ForArt");
            if(!art.isLoaded){Release();Status="";return;}
            var defaults=SceneManager.GetSceneByName(inside?Indoor+"_Mechanics":Legacy);
            int mask=0;
            for(int i=2;i<=4;i++)if(SceneManager.GetSceneByName(DecorationName(i)).isLoaded)mask|=1<<i;
            bool ceremony=SceneManager.GetSceneByName(Ceremony).isLoaded;
            Release();
            if(ceremony){Status="Palace follows the coronation ceremony.";return;}
            Status="Palace "+(inside?"interior":"exterior")+": "+Titles[choice];
            if(mask==(1<<choice) || (choice==1 && mask==0)){
                Status+=" (native)";Main.Log(Status);return;
            }
            // Prepare the complete replacement before suppressing any native art.
            int meshCount=0;
            int collisionCount=0;
            if(inside || choice!=1) {
                group=new GameObject("BridgeCustomizer palace decor");
                group.SetActive(false);
                SceneManager.MoveGameObjectToScene(group,art);
                string key=(inside?"I":"O")+choice;
                Build(key);
                meshCount=group.transform.childCount;
                if(choice>=2){BuildEffects(key);BuildSounds(key);}
                if(key=="O3" && defaults.isLoaded)AddCourtyardBody(defaults);
                if(matchCollision && choice>=2)collisionCount=BuildPalaceCollision(key);
            }
            MatchPalaceProfile(mask);
            for(int i=2;i<=4;i++)if((mask&(1<<i))!=0) {
                foreach(var root in SceneManager.GetSceneByName(DecorationName(i)).GetRootGameObjects())
                    if(ArtRoots.Contains(root.name) || root.name=="CandleComposite00")Hide(root);
                    else if(inside && i==3 && choice!=3 && root.name=="Spawners")NativeCrowd.TrackCaptives(root,false);
            }
            if(inside && defaults.isLoaded) {
                foreach(var root in defaults.GetRootGameObjects())
                    if(root.name.Trim()=="NoSoulmarkDecor")Hide(root);
            }
            if(!inside && defaults.isLoaded) {
                foreach(var root in defaults.GetRootGameObjects())
                    if(root.name=="SoulMarks_PalaceElements")Hide(root);
            }
            if(group!=null)group.SetActive(true);
            if(inside && choice==3 && (mask&(1<<3))==0) {
                try {SpawnPrisoners(art.name);}
                catch(Exception e){Main.Log("Palace prisoner setup failed: "+e);}
            }
            if(matchCollision)Status+=" (matching collision)";
            Main.Log(Status+" meshes="+meshCount+" hidden="+hidden.Count+
                (matchCollision?" collision added="+collisionCount+" removed="+(hiddenCuts.Count+hiddenSurfaces.Count):""));
        } catch(Exception e) {
            Clear();
            Status="Palace unchanged. See UMM log.";
            Main.Log(Status+" "+e);
        }
    }

    static AssetBundle Bundle(string file) {return Bundle(file,bundles);}
    static AssetBundle Bundle(string file,Dictionary<string,AssetBundle> cache) {
        AssetBundle value;
        if(!cache.TryGetValue(file,out value)){
            value=BundlesLoadService.Instance.RequestBundle(file);
            if(value==null)throw new IOException("Missing palace bundle "+file);
            cache.Add(file,value);
        }
        return value;
    }
    // Embedded layout contains references and transforms only. Never load a mechanics
    // scene or copy scripts or spawners.
    sealed class Assets {
        readonly Dictionary<string,AssetBundle> cache;
        internal Assets(Dictionary<string,AssetBundle> owner=null){cache=owner??bundles;}
        internal readonly List<string[]> catalog=new List<string[]>();
        readonly Dictionary<int,Object> loaded=new Dictionary<int,Object>();
        readonly Dictionary<string,Mesh[]> models=new Dictionary<string,Mesh[]>();
        internal T Get<T>(string index) where T:Object {
            int id=int.Parse(index,CultureInfo.InvariantCulture);
            Object result;
            if(loaded.TryGetValue(id,out result))return (T)result;
            var item=catalog[id];
            if(item[0]=="builtin")result=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            else if(typeof(T)==typeof(Material)) {
                var mat=Bundle(item[0],cache).LoadAsset<Material>(item[1]);
                if(mat!=null && mat.shader!=null)result=mat;
            } else {
                Mesh[] meshes;
                if(!models.TryGetValue(item[1],out meshes)){
                    meshes=Bundle(item[0],cache).LoadAssetWithSubAssets<Mesh>(item[1]);
                    models.Add(item[1],meshes);
                }
                // Several parts of the Iconoclast globe share both a GUID and a name.
                int vertices=int.Parse(item[3],CultureInfo.InvariantCulture);
                foreach(var mesh in meshes) {
                    if(mesh==null || mesh.name!=item[2])continue;
                    if(vertices!=0 && mesh.GetSubMesh(0).vertexCount!=vertices)continue;
                    result=mesh;
                    break;
                }
            }
            if(result==null)throw new IOException("Missing palace asset "+item[2]+" in "+item[0]);
            loaded.Add(id,result);
            return (T)result;
        }
    }
    // Each placement stores layout key, mesh index, material indices, layer,
    // world position, quaternion and scale in invariant decimal notation.
    static void Build(string key) {
        BuildLayout(key,inCabin?"CabinLayout.txt":"PalaceLayout.txt",group,bundles);
    }
    static void BuildLayout(string key,string resource,GameObject parent,Dictionary<string,AssetBundle> cache) {
        var assets=new Assets(cache);
        using(var reader=new StreamReader(typeof(Palace).Assembly.GetManifestResourceStream(resource))) {
            string line;
            while((line=reader.ReadLine())!=null && line!="---")assets.catalog.Add(line.Split('|'));
            while((line=reader.ReadLine())!=null) {
                if(!MatchesLayout(key,line))continue;
                var row=line.Split('|');
                var mesh=assets.Get<Mesh>(row[1]);
                bool surface=resource=="CabinLayout.txt" && row[2].Length==0;
                var mats=surface?null:Array.ConvertAll(row[2].Split(','),assets.Get<Material>);
                if(!surface && mesh.subMeshCount!=mats.Length)throw new IOException("Unexpected submesh count for "+mesh.name);
                var v=new float[10];
                for(int j=0;j<v.Length;j++)v[j]=float.Parse(row[j+4],CultureInfo.InvariantCulture);
                var go=new GameObject(mesh.name);
                var t=go.transform;
                t.SetParent(parent.transform,false);
                go.layer=int.Parse(row[3],CultureInfo.InvariantCulture);
                t.localPosition=new Vector3(v[0],v[1],v[2]);
                t.localRotation=new Quaternion(v[3],v[4],v[5],v[6]);
                t.localScale=new Vector3(v[7],v[8],v[9]);
                if(surface) {
                    if(go.layer!=27)throw new IOException("Unexpected cabin collision layer");
                    go.AddComponent<MeshCollider>().sharedMesh=mesh;
                    continue;
                }
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials=mats;
            }
        }
        if(parent.transform.childCount==0)throw new IOException("No placements for "+key);
    }
 }
}
