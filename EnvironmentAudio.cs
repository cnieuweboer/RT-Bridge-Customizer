using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Sound;
using Kingmaker.Visual.Sound;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BridgeCustomizer {
 // Only claim the exact scene instance. Footfall and DLC scenes reuse group names.
 internal static class EnvironmentAudio {
    sealed class Room {
        internal readonly string Scene,Name;
        readonly bool full;
        EtudeConnectedAudio source;
        bool native,writing;
        internal Room(string scene,string name,int selection) {
            Scene=scene;Name=name;full=selection==3;
        }
        internal void Filter(EtudeConnectedAudio obj,ref bool value) {
            if(writing || !ReferenceEquals(source,obj))return;
            native=value;
            value=full;
        }
        void Apply(bool value) {
            foreach(Transform child in source.transform) {
                if(child.gameObject.activeSelf==value)continue;
                writing=true;
                try {source.Toggle(value);}
                finally {writing=false;}
                break;
            }
        }
        internal void Release() {
            try {if(source!=null)Apply(native);}
            catch(Exception e){Main.Log("Could not restore "+Name+": "+e);}
            source=null;
        }
        internal void Refresh(bool suspended) {
            var scene=SceneManager.GetSceneByName(Scene);
            if(suspended || !scene.isLoaded){Release();return;}
            if(source!=null && source.gameObject.scene==scene){Apply(full);return;}
            Release();
            foreach(var root in scene.GetRootGameObjects())
                foreach(var obj in root.GetComponentsInChildren<EtudeConnectedAudio>(true)) {
                    if(obj.name!=Name || obj.transform.childCount==0)continue;
                    source=obj;
                    native=obj.transform.GetChild(0).gameObject.activeSelf;
                    Apply(full);
                    Main.Log("Ambience "+Scene+": "+native+" -> "+full);
                    return;
                }
            Main.WarnOnce("Missing audio group "+Name);
        }
    }
    static readonly List<Room> rooms=new List<Room>();
    static SceneWatch watch;
    static bool palace;
    internal static void Install(Harmony h) {
        h.Patch(AccessTools.Method(typeof(EtudeConnectedAudio),"Toggle",new[]{typeof(bool)}),
            prefix:new HarmonyMethod(AccessTools.Method(typeof(EnvironmentAudio),"Filter")));
    }
    static void Filter(EtudeConnectedAudio __instance,ref bool __0) {
        foreach(var room in rooms)room.Filter(__instance,ref __0);
    }
    internal static void Clear() {
        if(watch!=null){watch.Stop();watch=null;}
        foreach(var room in rooms)room.Release();
        rooms.Clear();
    }
    internal static void Start(int bridge,int cabin,int style) {
        Clear();
        try {
            var area=Game.Instance.CurrentlyLoadedArea;
            palace=Palace.IsPeaceful(area);
            if(Main.IsBridge(area)) {
                if(bridge!=0)rooms.Add(new Room("VoidshipBridge_Audio","Soulmark_Chaos_EtudeConnectedAudio",bridge));
                if(cabin!=0)rooms.Add(new Room("VoidshipBridgeRTCabin_Audio","Soulmark_RTCabin_Chaos_EtudeConnectedAudio",cabin));
            } else if(palace && style!=0) {
                rooms.Add(Palace.IsInside(area)
                    ? new Room("RogueTraderPalacePeaceful_PlayerLair_Audio","RTPalaceIndoor_SoulmarkChaos_AudioEtude",style)
                    : new Room("RogueTraderPalacePeaceful_Audio","RTPalace_SoulmarkChaos_AudioEtude",style));
            }
            if(rooms.Count==0)return;
            var names=rooms.ConvertAll(room=>room.Scene);
            if(palace)names.Add(Palace.Ceremony);
            watch=new SceneWatch(names.ToArray(),Refresh,Clear);
            watch.Start();
        } catch(Exception e){Clear();Main.Log("Ambience setup failed: "+e);}
    }
    internal static void Refresh() {
        if(watch==null)return;
        try {
            bool suspended=palace && Palace.CeremonyActive;
            foreach(var room in rooms)room.Refresh(suspended);
        } catch(Exception e){Clear();Main.Log("Ambience refresh failed: "+e);}
    }
 }

 internal static partial class Palace {
    static readonly List<Behaviour> muted=new List<Behaviour>();
    static readonly List<SoundFx> addedFx=new List<SoundFx>();
    static void ReleaseSounds() {
        // SoundFx can have a start queued until the end of the frame.
        foreach(var fx in addedFx)if(fx!=null)fx.BlockSoundFXPlaying=true;
        addedFx.Clear();
        foreach(var source in muted)if(source!=null) {
            var fx=source as SoundFx;
            if(fx!=null)fx.BlockSoundFXPlaying=false;
            source.enabled=true;
        }
        muted.Clear();
    }
    static void HideSounds(GameObject root) {
        if(!Main.MatchSounds)return;
        foreach(var fx in root.GetComponentsInChildren<SoundFx>(true)) {
            if(!fx.enabled || fx.BlockSoundFXPlaying || (inCabin && !CabinProp(fx)))continue;
            var events=fx.EventsOnStart;
            if(events==null || events.Length!=1)continue;
            string id=events[0].Event;
            if(id!="FX_Censer00_Play" && id!="FireBarrell00_Play")continue;
            muted.Add(fx);
            fx.enabled=false;
            fx.BlockSoundFXPlaying=true;
        }
        if(inCabin)return;
        foreach(var source in root.GetComponentsInChildren<SoundEventsEmitter>(true)) {
            if(!source.enabled || source.SoundBank!="PREF_Astrolabia")continue;
            muted.Add(source);
            source.enabled=false;
        }
    }
    static SoundFXSettings[] Events(string id) {
        return new[]{new SoundFXSettings{Event=id,Gain=100f,Pitch=50f,Delay=0f}};
    }
    // Build on inactive decoration roots so Awake sees the complete registration.
    static void BuildSounds(string key) {
        if(!Main.MatchSounds)return;
        int count=0;
        try {
            using(var reader=new StreamReader(typeof(Palace).Assembly.GetManifestResourceStream("DecorationSounds.txt"))) {
                string line;
                while((line=reader.ReadLine())!=null) {
                    if(!MatchesLayout(key,line))continue;
                    var row=line.Split('|');
                    string id=row[1];
                    var node=Child(id,group.transform);
                    node.localPosition=Vec(row,2);
                    var go=node.gameObject;
                    go.AddComponent<AudioObject>().ShouldUpdatePosition=id!="FX_Censer00";
                    if(id=="PREF_Astrolabia") {
                        var emitter=go.AddComponent<SoundEventsEmitter>();
                        emitter.SoundBank=id;
                        emitter.EventsOnEnable=Events(id+"_Play");
                    } else {
                        var fx=go.AddComponent<SoundFx>();
                        fx.EventsOnStart=Events(id+"_Play");
                        fx.EventsOnDestroy=Events(id+"_Stop");
                        addedFx.Add(fx);
                    }
                    count++;
                }
            }
            Main.Log("Decoration audio "+key+": "+count+" sources");
        } catch(Exception e){Main.Log("Decoration audio failed: "+e);}
    }
 }
}
