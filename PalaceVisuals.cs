using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace BridgeCustomizer {
 internal static partial class Palace {
    static readonly List<Volume> suppressedVolumes=new List<Volume>();
    static VolumeProfile palaceProfile;
    static Mesh courtyardBody;
    // The bridge and cabin share a map but must release their assets independently.
    static readonly Dictionary<string,AssetBundle> bridgeBundles=new Dictionary<string,AssetBundle>();
    static GameObject earlyBridge;
    static VolumeProfile bridgeProfile;

    internal static void BuildEarlyBridge(Scene scene,bool lighting) {
        // A late mechanics scene only needs suppression. Keep the existing art.
        if(earlyBridge!=null && earlyBridge.scene.handle==scene.handle)return;
        ReleaseEarlyBridge();
        earlyBridge=new GameObject("BridgeCustomizer early Heretical bridge");
        earlyBridge.SetActive(false);
        SceneManager.MoveGameObjectToScene(earlyBridge,scene);
        BuildLayout("B5","EarlyBridgeLayout.txt",earlyBridge,bridgeBundles);
        int count=earlyBridge.transform.childCount;
        if(count!=139)throw new InvalidOperationException("Incomplete early bridge layout: "+count);
        if(lighting) {
            bridgeProfile=ScriptableObject.CreateInstance<VolumeProfile>();
            bridgeProfile.name="BridgeCustomizer early Heretical profile";
            try {
                PalaceProfiles.Fill(bridgeProfile,"B5");
                AddGlobalVolume(earlyBridge,bridgeProfile);
            } catch(Exception e) {
                DestroyProfile(ref bridgeProfile);
                Main.Log("Early bridge post-processing unavailable: "+e);
            }
        }
        earlyBridge.SetActive(true);
        Main.Log("Early Heretical bridge meshes="+count+" profile="+(bridgeProfile!=null));
    }

    internal static void ReleaseEarlyBridge() {
        if(earlyBridge!=null){earlyBridge.SetActive(false);Object.Destroy(earlyBridge);}
        earlyBridge=null;
        DestroyProfile(ref bridgeProfile);
        ReleaseBundles(bridgeBundles);
    }

    static void DestroyProfile(ref VolumeProfile profile) {
        if(profile==null)return;
        foreach(var c in profile.components)if(c!=null)Object.Destroy(c);
        Object.Destroy(profile);
        profile=null;
    }

    static void AddGlobalVolume(GameObject owner,VolumeProfile profile) {
        owner.layer=2;
        var volume=owner.AddComponent<Volume>();
        volume.isGlobal=true;
        volume.priority=0f;
        volume.weight=1f;
        volume.sharedProfile=profile;
    }

    static void ClearPalaceVisuals() {
        RestoreProfiles();
        if(courtyardBody!=null)Object.Destroy(courtyardBody);
        courtyardBody=null;
    }

    static void RestoreProfiles() {
        foreach(var v in suppressedVolumes)if(v!=null)v.enabled=true;
        suppressedVolumes.Clear();
        DestroyProfile(ref palaceProfile);
    }

    // The global volume is a sibling of the scenery. Never change the area's
    // base lighting, local volumes or the shared profiles on native objects.
    static void MatchPalaceProfile(int mask) {
        GameObject owner=null;
        try {
            if(choice>=2 && (mask & (1<<choice))==0) {
                string key=(inside?"I":"O")+choice;
                palaceProfile=ScriptableObject.CreateInstance<VolumeProfile>();
                palaceProfile.name="BridgeCustomizer palace "+key;
                PalaceProfiles.Fill(palaceProfile,key);
                owner=new GameObject(palaceProfile.name);
                owner.transform.SetParent(group.transform,false);
                AddGlobalVolume(owner,palaceProfile);
            }
            for(int i=2;i<=4;i++) {
                if(i==choice || (mask & (1<<i))==0)continue;
                var scene=SceneManager.GetSceneByName(DecorationName(i));
                foreach(var root in scene.GetRootGameObjects()) {
                    if(root.name!="PostProcessingVolumes (1)")continue;
                    var child=root.transform.Find("PostProcessingVolume_Global");
                    var v=child==null?null:child.GetComponent<Volume>();
                    if(v==null || !v.isGlobal || !v.enabled)continue;
                    suppressedVolumes.Add(v);
                    v.enabled=false;
                }
            }
            Main.Log("Palace post-processing: "+(palaceProfile==null?"native/base":palaceProfile.name)+
                ", suppressed="+suppressedVolumes.Count);
        } catch(Exception e) {
            if(owner!=null){owner.SetActive(false);Object.Destroy(owner);}
            RestoreProfiles();
            Main.Log("Palace post-processing unchanged: "+e);
        }
    }

    // The outdoor default scene stores an inactive copy with the same pose,
    // mesh and material. Bake only its skin, never activate the character.
    static void AddCourtyardBody(Scene defaults) {
        GameObject body=null;
        try {
            foreach(var root in defaults.GetRootGameObjects()) {
                if(root.name!="SoulMarks_PalaceElements")continue;
                var node=root.transform.Find("ChaosPalaceElemetnts/Corpses/BCT_HumanMaleCommoner02_v7 (1)/Character.animator/Renderer_Character_Diffuse_Cutout");
                var skin=node==null?null:node.GetComponent<SkinnedMeshRenderer>();
                if(skin==null || skin.sharedMesh==null || skin.sharedMaterial==null)continue;
                var mesh=courtyardBody=new Mesh();
                mesh.name="BridgeCustomizer courtyard body";
                skin.BakeMesh(mesh);
                mesh.RecalculateBounds();
                if(mesh.vertexCount==0 || mesh.bounds.size.sqrMagnitude<0.01f)
                    throw new InvalidOperationException("Empty courtyard pose");
                body=new GameObject(mesh.name);
                body.transform.SetParent(group.transform,false);
                body.transform.SetPositionAndRotation(node.position,node.rotation);
                body.transform.localScale=node.lossyScale;
                body.layer=node.gameObject.layer;
                body.AddComponent<MeshFilter>().sharedMesh=mesh;
                body.AddComponent<MeshRenderer>().sharedMaterials=skin.sharedMaterials;
                Main.Log("Added static Heretical courtyard body");
                return;
            }
            Main.Log("Heretical courtyard pose unavailable in "+defaults.name);
        } catch(Exception e) {
            if(body!=null){body.SetActive(false);Object.Destroy(body);}
            if(courtyardBody!=null)Object.Destroy(courtyardBody);
            courtyardBody=null;
            Main.Log("Skipped Heretical courtyard body: "+e);
        }
    }
 }
}
