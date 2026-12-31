using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem;
using Kingmaker.Visual.VFXGraph;
using Owlcat.Runtime.Visual.Lighting;
using UnityEngine;
using Object=UnityEngine.Object;

namespace BridgeCustomizer {
 internal static partial class Palace {
    static readonly List<Light> hiddenLights=new List<Light>();
    static SceneEntitiesState prisoners;
    static readonly NativePlayback captivePlayback=new NativePlayback("Prisoner");
    internal static string PrisonerStatus {get {
        if(prisoners==null)return "";
        return captivePlayback.Status+(captivePlayback.Clips.Count>0?"\n"+captivePlayback.Clips.Status:"");
    }}
    static void ClearExtras() {
        foreach(var light in hiddenLights)if(light!=null)light.enabled=true;
        hiddenLights.Clear();
        NativeCrowd.ClearCaptives();
        if(prisoners==null)return;
        // Stop only this decoration's players before disposing their actors.
        captivePlayback.Clear();
        var state=prisoners;
        prisoners=null;
        try {state.Dispose();}catch(Exception e){Main.Log(e.ToString());}
    }
    static readonly Spot[] PalaceCaptives={
        new Spot("40ecb27873b6491980857e04479b7d67",-76.326f,54.273f,167.292f,33.386f,"84f392"),
        new Spot("490df80776ee4fa28b9dbca7e31cf9e1",-77.636f,54.318f,167.468f,3.99f,"5c6ffc"),
        new Spot("40ecb27873b6491980857e04479b7d67",-67.33f,55.483f,161.68f,-51.77f,"5c6ffc")
    };
    // BackGroundNPC in VoidshipBridge_SoulMarkChaos_Mechanics. The original
    // cutscenes are Crying_Spawned and Fear_OnSpawned, targeting SpawnedUnit.
    static readonly Spot[] CabinCaptives={
        new Spot("c972a9b4605d4c6baf7ec11bec2997a8",110.420986f,0.209076f,-26.650210f,106.09727f,"2fb071"),
        new Spot("50fe36cd26624fbc95f0d741895a60d9",120.430977f,0.209076f,-23.310176f,221.30457f,"5c6ffc"),
        new Spot("c972a9b4605d4c6baf7ec11bec2997a8",140.290873f,0.209076f,7.809893f,211.77593f,"5c6ffc")
    };
    static void SpawnPrisoners(string scene) {
        if(!NativeCrowd.Ready)return;
        prisoners=new SceneEntitiesState(scene){SkipSerialize=true};
        int count=0;
        foreach(var spot in inCabin?CabinCaptives:PalaceCaptives) {
            try {
                var bp=ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(spot.Id);
                if(bp==null)throw new InvalidOperationException("Missing prisoner "+spot.Id);
                var actor=Game.Instance.EntitySpawner.SpawnLightweightUnit(bp,spot.Point,
                    Quaternion.Euler(0,spot.Yaw,0),prisoners,null);
                if(actor==null)continue;
                captivePlayback.Add(actor,spot.Routine,prisoners);
                count++;
            } catch(Exception e){Main.Log("Prisoner "+spot.Id+": "+e);}
        }
        Status+="  Prisoners: "+count+"/3";
    }

    static readonly Dictionary<string,string> FxIds=new Dictionary<string,string>{
        {"FireBarrell00","b52996cb347beb94fa674ff2e142f7f0"},
        {"FX_Censer00","6b3ee61529de5af428c06f70d7049020"},
        {"FX_Censer00_smoll","4ab28e624ebbdc04191d740b51013fb8"},
        {"CogitatorScreen04","3b69640feb723604894579004962b6fd"},
        {"CandleComposite00","1411104d0cdedde419b7d97d60d9326c"}
    };
    static float Number(string[] r,int n){return float.Parse(r[n],CultureInfo.InvariantCulture);}
    static Vector3 Vec(string[] r,int n){return new Vector3(Number(r,n),Number(r,n+1),Number(r,n+2));}
    static void Pose(Transform t,string[] r,int n) {
        t.localPosition=Vec(r,n);
        t.localRotation=new Quaternion(Number(r,n+3),Number(r,n+4),Number(r,n+5),Number(r,n+6));
        t.localScale=Vec(r,n+7);
    }
    static Transform Child(string name,Transform parent) {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }
    // Light rows store position, RGBA, intensity, range and Owlcat renderer settings.
    static void AddLight(string[] r) {
        var go=Child("Palace light",group.transform).gameObject;
        go.transform.localPosition=Vec(r,2);
        var light=go.AddComponent<Light>();
        light.type=LightType.Point;
        light.color=new Color(Number(r,5),Number(r,6),Number(r,7),Number(r,8));
        light.intensity=Number(r,9);
        light.range=Number(r,10);
        light.shadows=LightShadows.None;
        var data=go.GetComponent<OwlcatAdditionalLightData>() ?? go.AddComponent<OwlcatAdditionalLightData>();
        data.UsePipelineSettings=r[11]=="1";
        data.InnerRadius=Number(r,12);
        data.FalloffType=(LightFalloffType)int.Parse(r[13]);
        data.LightLayerMask=(LightLayerEnum)int.Parse(r[14]);
        data.VolumetricLighting=r[15]=="1";
        data.VolumetricIntensity=Number(r,16);
        data.VolumetricShadows=r[17]=="1";
    }
    static GameObject Fx(string name) {
        var prefab=Bundle("fx").LoadAsset<GameObject>(FxIds[name]);
        if(prefab==null || prefab.name!=name)throw new IOException("Missing palace FX "+name);
        return prefab;
    }
    // Clone only the particle leaves. Root objects include audio, light and zone scripts.
    static void AddParticles(string[] r,Dictionary<string,ParticleSystem> parts) {
        string key=r[2]+"|"+r[3];
        ParticleSystem original;
        if(!parts.TryGetValue(key,out original)){
            foreach(var ps in Fx(r[2]).GetComponentsInChildren<ParticleSystem>(true))
                if(ps.transform.childCount==0)parts[r[2]+"|"+ps.name]=ps;
            if(!parts.TryGetValue(key,out original))throw new IOException("Missing FX component "+key);
        }
        var copy=Object.Instantiate(original,group.transform,false);
        Pose(copy.transform,r,4);
        var renderer=copy.GetComponent<ParticleSystemRenderer>();
        if(renderer!=null)renderer.enabled=true;
        copy.gameObject.SetActive(true);
        var main=copy.main;
        main.playOnAwake=true;
    }
    static void AddCandles(List<Transform> wicks) {
        if(wicks.Count==0)return;
        var copy=Object.Instantiate(Fx("CandleComposite00"),group.transform,false);
        var binder=copy.GetComponent<VFXOwlcatMultiplePositionBinder>();
        if(binder==null){Object.Destroy(copy);throw new IOException("Missing candle binder");}
        // The group remains inactive until all wick positions are assigned.
        binder.Targets=wicks;
        copy.SetActive(true);
    }
    static void Animate(Transform target) {
        bool cage=target.name=="corruption_cage_03";
        var file=cage?"generic_objects_corruption.worldart":"dungeons_imperial_voidship.worldart";
        var id=cage?"97b9f777ecbfb9548bf3c1256863d4dc":"17b07aa761b77084da2e1bcbf553033e";
        var controller=Bundle(file).LoadAsset<RuntimeAnimatorController>(id);
        if(controller==null)throw new IOException("Missing controller "+target.name);
        target.gameObject.AddComponent<Animator>().runtimeAnimatorController=controller;
    }
    static void BuildEffects(string key) {
        var meshes=new List<Transform>();
        foreach(Transform t in group.transform)meshes.Add(t);
        var nodes=new Dictionary<string,Transform>();
        var controllers=new List<Transform>();
        var parts=new Dictionary<string,ParticleSystem>();
        var wicks=new List<Transform>();
        var failed=new HashSet<string>();
        int lights=0,particles=0;
        using(var reader=new StreamReader(typeof(Palace).Assembly.GetManifestResourceStream(inCabin?"CabinEffects.txt":"PalaceEffects.txt"))) {
            string line;
            while((line=reader.ReadLine())!=null) {
                if(!line.StartsWith(key+"|",StringComparison.Ordinal))continue;
                var r=line.Split('|');
                string kind=r[1]=="P"?r[2]+" "+r[3]:r[1];
                if(failed.Contains(kind))continue;
                try {
                    switch(r[1]) {
                        case "N": if(inCabin)AddDecorationCut(r);break;
                        case "L": AddLight(r);lights++;break;
                        case "P": AddParticles(r,parts);particles++;break;
                        case "C":
                            var wick=Child("Wick",group.transform);
                            wick.localPosition=Vec(r,2);wicks.Add(wick);break;
                        case "A":
                            // Rebuild only the animation paths, reusing already placed meshes.
                            var parent=r[3]=="0"?group.transform:nodes[r[3]];
                            int index=int.Parse(r[4]);
                            var node=index<0?Child(r[5],parent):meshes[index];
                            node.name=r[5];node.SetParent(parent,false);
                            Pose(node,r,6);
                            nodes.Add(r[2],node);
                            if(r[3]=="0")controllers.Add(node);
                            break;
                    }
                } catch(Exception e){failed.Add(kind);Main.Log("Decor FX "+kind+": "+e);}
            }
        }
        foreach(var t in controllers)try {Animate(t);}catch(Exception e){failed.Add("Animation");Main.Log(e.Message);}
        try {AddCandles(wicks);}catch(Exception e){failed.Add("Candles");Main.Log(e.Message);}
        Main.Log("Decor FX "+key+" lights="+lights+" particles="+particles+" wicks="+wicks.Count);
        if(failed.Count>0)Status+="  Some components unavailable. See UMM log.";
    }
 }
}
