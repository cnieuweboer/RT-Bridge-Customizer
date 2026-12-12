using System;
using System.Collections.Generic;
using Kingmaker.BundlesLoading;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BridgeCustomizer {
 internal static class Flags {
    internal static readonly string[] Titles={"Automatic","Default","Dogmatic","Heretical","Iconoclast","None"};
    static readonly string[] Scenes={"","VoidshipBridge_Static","VoidshipBridge_Faith_StaticForArt",
        "VoidshipBridge_Chaos_StaticForArt","VoidshipBridge_Hope_StaticForArt"};
    static readonly Dictionary<string,AssetBundle> bundles=new Dictionary<string,AssetBundle>();
    static readonly List<MeshRenderer> hidden=new List<MeshRenderer>();
    static GameObject group;
    internal static string Status="";

    internal static void Clear() {
        Status="";
        foreach(var r in hidden) if(r!=null)r.forceRenderingOff=false;
        hidden.Clear();
        if(group!=null){group.SetActive(false);UnityEngine.Object.Destroy(group);}
        group=null;
        foreach(var key in bundles.Keys) {
            try {BundlesLoadService.Instance.UnloadBundle(key);}
            catch(Exception e){Main.Log("Flag bundle release: "+e.Message);}
        }
        bundles.Clear();
    }

    // Only the central aisle. Other banners share these materials and meshes.
    static bool Target(int style,MeshRenderer renderer) {
        string n=renderer.name;
        var t=renderer.transform;
        var p=t.position;
        if(style==1 || style==4) {
            if(style==4 && n=="rogue_trader_banner_!Visual" && t.parent!=null && t.parent.name=="BigFlagsRoot")return true;
            if(n!="rogue_trader_banner_cutout_ooh_d_cloth_CombineMesh" &&
               n!="generic_sign_eagle_01_opaque_d_cloth_CombineMesh" &&
               n!="generic_sign_eagle_01_opaque_d_ooh_cloth_CombineMesh" &&
               n!="imperial_voidship_atlas_05_cutout_d_ooh_CombineMesh" &&
               n!="imperial_voidship_atlas_05_cutout_d_CombineMesh")return false;
            var filter=renderer.GetComponent<MeshFilter>();
            if(filter==null || filter.sharedMesh==null)return false;
            var b=filter.sharedMesh.bounds;
            return Mathf.Abs(b.center.x)+b.extents.x<8 && b.center.y>6 && b.center.y<15;
        }
        if(Mathf.Abs(Mathf.Abs(p.x)-4.5f)>0.6f || p.y<12 || p.y>17)return false;
        if(Mathf.Abs(p.z+39.8f)>1 && Mathf.Abs(p.z+14.5f)>1 && Mathf.Abs(p.z-11)>1)return false;
        return style==2 ? n=="flag_banner_02_!Visual" || n=="flag_banner_07_!Visual" :
            n=="flag_banner_02_long_!Visual" || n=="reactivity_chaos_flag_02_!Visual";
    }

    internal static void Apply(int desired) {
        if(desired==0 || group!=null)return;
        try {
            int style=1;
            while(style<Scenes.Length && !SceneManager.GetSceneByName(Scenes[style]).isLoaded)style++;
            if(style==Scenes.Length)throw new InvalidOperationException("No regular bridge art scene loaded");
            if(style==desired){Status="Ceiling flags: "+Titles[style]+" (native)";return;}
            var scene=SceneManager.GetSceneByName(Scenes[style]);
            var originals=new List<MeshRenderer>();
            foreach(var root in scene.GetRootGameObjects())
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
                if(Target(style,r))originals.Add(r);
            int expected=style==1?4:style==4?9:12;
            if(originals.Count!=expected)throw new InvalidOperationException(Scenes[style]+" matched "+originals.Count+" of "+expected+" flag parts");
            group=new GameObject("BridgeCustomizer ceiling flags");
            group.SetActive(false);
            SceneManager.MoveGameObjectToScene(group,scene);
            if(desired!=5)Build(desired);
            foreach(var r in originals) {
                if(r.forceRenderingOff)continue;
                hidden.Add(r);
                r.forceRenderingOff=true;
            }
            group.SetActive(true);
            Status="Ceiling flags: "+Titles[desired];
            Main.Log(Status+" on "+Titles[style]+" ("+originals.Count+" native parts, "+group.transform.childCount+" replacements)");
        } catch(Exception e) {
            Clear();
            Status="Ceiling flags unchanged. See UMM log.";
            Main.Log(Status+" "+e);
        }
    }

    static AssetBundle Bundle(string name) {
        AssetBundle value;
        if(!bundles.TryGetValue(name,out value)) {
            value=BundlesLoadService.Instance.RequestBundle(name);
            if(value==null)throw new InvalidOperationException(name);
            bundles.Add(name,value);
        }
        return value;
    }
    static Material Mat(string id,string file="generic_objects_flags.worldtex") {
        var mat=Bundle(file).LoadAsset<Material>(id);
        if(mat==null || mat.shader==null)throw new InvalidOperationException("Missing flag material "+id);
        return mat;
    }
    sealed class Model {
        internal readonly Mesh Mesh;
        internal readonly Material[] Materials;
        internal Model(string id,string name,params Material[] materials) {
            Materials=materials;
            string file=name=="reactivity_chaos_flag_02"?"generic_objects_reactivity.worldart":"generic_objects_flags.worldart";
            // Some models also contain an unrelated plane under the same asset ID.
            foreach(var mesh in Bundle(file).LoadAssetWithSubAssets<Mesh>(id))
                if(mesh!=null && mesh.name==name){Mesh=mesh;break;}
            if(Mesh==null || Mesh.subMeshCount!=materials.Length)throw new InvalidOperationException("Unexpected flag model "+name);
        }
    }
    static void Add(Model model,float x,float y,float z,float scale,bool reverse) {
        var obj=new GameObject(model.Mesh.name);
        var t=obj.transform;
        t.SetParent(group.transform,false);
        t.localPosition=new Vector3(x,y,z);
        t.localRotation=Quaternion.Euler(0,reverse?180:0,0);
        t.localScale=Vector3.one*scale;
        obj.AddComponent<MeshFilter>().sharedMesh=model.Mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterials=model.Materials;
    }
    static void Build(int style) {
        if(style==2) {
            var cloth=Mat("77c57856999057244a40c0d5d3230714");
            var middle=new Model("12cea0aa1ca315c41927f62a654aea88","flag_banner_02",cloth);
            var outer=new Model("a30b2fd31cad90841bfe164d3c1e71cd","flag_banner_07",cloth);

            Add(middle,-4.618f,13.531f,-14.527f,2.05744f,true);
            Add(middle,4.587f,13.531f,-14.517f,2.05744f,false);
            Add(middle,4.587f,13.531f,-14.517f,2.05744f,true);
            Add(middle,-4.622f,13.531f,-14.509f,2.05744f,false);
            Add(outer,4.57f,13.55f,11.043f,2.3f,true);
            Add(outer,-4.41f,16.8f,-39.847f,2.3f,true);
            Add(outer,-4.74f,13.55f,11.063f,2.3f,false);
            Add(outer,4.25f,16.8f,-39.747f,2.3f,false);
            Add(outer,-4.74f,13.55f,10.963f,2.3f,true);
            Add(outer,-4.41f,16.8f,-39.747f,2.3f,false);
            Add(outer,4.25f,16.8f,-39.847f,2.3f,true);
            Add(outer,4.57f,13.55f,11.133f,2.3f,false);
        } else if(style==3) {
            var longFlag=new Model("777fcbbbc0ee09e448f263ac27e374b3","flag_banner_02_long",Mat("d402fc3a10c5bdb4ba6a9ff0b5e08aa0"));
            var chaos=new Model("0668a59ab5b6a6043898d1e0440b59dd","reactivity_chaos_flag_02",
                Mat("678b243f39e162449989e37d4ae0cad6","generic_objects_commoragh_props.worldtex"),
                Mat("404a4a6ce4f745d4593042da6cafa5a4","generic_signs.worldtex"),
                Mat("fe577d9e6afdd2a4382723500ffdc0dc"),Mat("6c68df4913a958741975b628b6486ffd"));

            Add(chaos,-4.5761f,13.31072f,-39.60635f,0.80554f,false);
            Add(chaos,4.6011f,13.31072f,-39.87634f,0.80554f,true);
            Add(chaos,4.6004f,12.963f,10.824f,1.0f,true);
            Add(chaos,-4.5819f,13.31072f,-39.89735f,0.80554f,true);
            Add(chaos,-4.5754f,12.963f,11.184f,1.0f,false);
            Add(chaos,4.6076f,12.963f,11.214f,1.0f,false);
            Add(chaos,4.6069f,13.31072f,-39.52634f,0.80554f,false);
            Add(chaos,-4.5826f,12.963f,10.874f,1.0f,true);
            Add(longFlag,-4.548f,13.41072f,-14.557f,1.75252f,true);
            Add(longFlag,4.682f,13.41072f,-14.486f,1.75252f,false);
            Add(longFlag,-4.548f,13.41072f,-14.557f,1.75252f,false);
            Add(longFlag,4.682f,13.41072f,-14.486f,1.75252f,true);
        } else {
            // Reconstruct the baked groups using the original three-submesh model.
            var rt=new Model("5b38c465aae476f4b8b81f0f96b74b54","rogue_trader_banner",
                Mat("ca7617b70bb383f438a5a40a23650ffe"),
                Mat("f96c3d5c84ae1d642b3af54ef8072d6f","generic_objects_debris.worldtex"),
                Mat("ffc086e769b811347a3d5d06f5f54143","generic_signs.worldtex"));
            if(style==1) {
                const float s=1.25352f,y=1.12f;
                Add(rt,-4.76f,y,-40.03f,s,true);
                Add(rt,4.29f,y,-40.06f,s,true);
                Add(rt,-3.91f,y,-14.78f,s,true);
                Add(rt,-3.91f,y,-14.21f,s,false);
                Add(rt,3.97f,y,-14.78f,s,true);
                Add(rt,3.97f,y,-14.21f,s,false);
                Add(rt,-4.99f,y,10.16f,s,false);
                Add(rt,4.94f,y,10.16f,s,false);
            } else {
                Add(rt,-4.76f,3.035f,-40.04f,1,true);
                Add(rt,-4.76f,3.035f,-39.65f,1,false);
                Add(rt,4.39f,3.03f,-40.06f,1,true);
                Add(rt,4.39f,3.03f,-39.68f,1,false);
                Add(rt,-4.45f,3.03f,-14.77f,1,true);
                Add(rt,-4.45f,3.03f,-14.24f,1,false);
                Add(rt,4.47f,3.03f,-14.74f,1,true);
                Add(rt,4.47f,3.03f,-14.25f,1,false);
                Add(rt,-4.59f,3.03f,10.72f,1,true);
                Add(rt,-4.59f,3.03f,11.26f,1,false);
                Add(rt,4.58f,3.03f,10.76f,1,true);
                Add(rt,4.58f,3.03f,11.34f,1,false);
            }
        }
    }
 }
}
