using System;
using Kingmaker;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BridgeCustomizer {
 // One subscription per active override. Identity matters when a scene
 // unloads and a new scene with the same name arrives in the same frame.
 internal sealed class SceneWatch {
     readonly string[] names;
     readonly int[] handles;
     readonly Action refresh,clear;
     bool pending,stopped;
     internal SceneWatch(string[] names,Action refresh,Action clear) {
         this.refresh=refresh;
         this.clear=clear;
         this.names=names;
         handles=new int[names.Length];
     }
     internal void Start() {
         SceneManager.sceneLoaded+=Loaded;
         SceneManager.sceneUnloaded+=Unloaded;
         try {RefreshIfChanged(true);}
         catch {Stop();throw;}
     }
     internal void Stop() {
         stopped=true;
         SceneManager.sceneLoaded-=Loaded;
         SceneManager.sceneUnloaded-=Unloaded;
     }
     void Loaded(Scene scene,LoadSceneMode mode) {
         string name=scene.name;
         foreach(string watched in names)
             if(string.Equals(watched,name,StringComparison.OrdinalIgnoreCase)){Schedule();return;}
     }
     void Unloaded(Scene scene) {
         // The name can be unavailable after Unity invalidates a scene.
         if(Array.IndexOf(handles,scene.handle)>=0)Schedule();
     }
     async void Schedule() {
         if(pending || stopped)return;
         pending=true;
         try {
             // Leave Unity's load callback before spawning or disposing objects.
             await Awaitable.NextFrameAsync();
             pending=false;
             if(!stopped && Game.Instance!=null && !Game.Instance.IsUnloading)RefreshIfChanged(false);
         } catch(Exception e) {
             if(stopped)return;
             clear();
             Main.Log(refresh.Method.Name + " failed: "+e);
         }
     }
     void RefreshIfChanged(bool initial) {
         bool changed=initial;
         for(int i=0;i<names.Length;i++) {
             var scene=SceneManager.GetSceneByName(names[i]);
             int handle=scene.isLoaded?scene.handle:0;
             if(handles[i]!=handle)changed=true;
             handles[i]=handle;
         }
         if(!changed)return;
         refresh();
     }
 }
}
