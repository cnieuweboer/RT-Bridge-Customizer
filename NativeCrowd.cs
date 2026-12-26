using System;
using System.Collections.Generic;
using Kingmaker.View.Spawners;
using Owlcat.Runtime.Visual.Highlighting;
using Owlcat.Runtime.Visual.OccludedObjectHighlighting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BridgeCustomizer {
 internal static class NativeCrowd {
    static readonly List<UnitSpawner> sources=new List<UnitSpawner>();
    static readonly List<Renderer> renderers=new List<Renderer>();
    static readonly List<Highlighter> outlines=new List<Highlighter>();
    static readonly List<OccludedObjectHighlighter> occluded=new List<OccludedObjectHighlighter>();
    // Only restore components we changed. An outfit can be pooled and reused
    // by a different actor before the bridge unloads.
    static readonly HashSet<Component> changed=new HashSet<Component>();
    static readonly HashSet<Component> current=new HashSet<Component>();
    static readonly List<Component> released=new List<Component>();
    static float delay;

    internal static void Track(Scene scene) {
        foreach(var root in scene.GetRootGameObjects())
        foreach(var spawn in root.GetComponentsInChildren<UnitSpawner>(true)) {
            if(spawn==null || sources.Contains(spawn))continue;
            string n=spawn.name;
            if(n.StartsWith("Back_NPC_",StringComparison.Ordinal) ||
               n.StartsWith("Chaos_NPC_",StringComparison.Ordinal) ||
               n.StartsWith("Hope_CrewMemberNavy",StringComparison.Ordinal))sources.Add(spawn);
        }
        Main.Log("Monitoring native crowd in "+scene.name+" ("+sources.Count+" background spawners total)");
    }
    static void Suppress(Behaviour b) {
        if(b==null)return;
        current.Add(b);
        if(!b.enabled)return;
        changed.Add(b);
        b.enabled=false;
    }
    static void Hide(GameObject go) {
        go.GetComponentsInChildren<Renderer>(true,renderers);
        foreach(var r in renderers) {
            if(r==null)continue;
            current.Add(r);
            if(r.forceRenderingOff)continue;
            changed.Add(r);
            r.forceRenderingOff=true;
        }
        go.GetComponentsInChildren<Highlighter>(true,outlines);
        foreach(var h in outlines)Suppress(h);
        go.GetComponentsInChildren<OccludedObjectHighlighter>(true,occluded);
        foreach(var h in occluded)Suppress(h);
    }
    static void Restore(Component c) {
        if(c==null)return;
        var r=c as Renderer;
        if(r!=null)r.forceRenderingOff=false;
        else ((Behaviour)c).enabled=true;
    }
    internal static void Update(float dt) {
        if(sources.Count==0)return;
        delay-=dt;
        if(delay>0)return;
        delay=0.25f;
        try {
            current.Clear();
            foreach(var spawn in sources) {
                if(spawn==null || spawn.Data==null || !spawn.HasSpawned)continue;
                var actor=spawn.SpawnedUnit;
                if(actor==null || actor.View==null)continue;
                var view=actor.View;
                Hide(view.gameObject);
                var avatar=view.CharacterAvatar;
                if(avatar==null)continue;
                if(!avatar.transform.IsChildOf(view.transform))Hide(avatar.gameObject);
                var parts=avatar.OutfitObjectsSpawned;
                if(parts==null)continue;
                for(int i=0;i<parts.Count;i++) {
                    var part=parts[i];
                    if(part==null || part.GameObject==null)continue;
                    var t=part.GameObject.transform;
                    if(!t.IsChildOf(view.transform) && !t.IsChildOf(avatar.transform))Hide(part.GameObject);
                }
            }
            foreach(var c in changed)if(!current.Contains(c))released.Add(c);
            foreach(var c in released){Restore(c);changed.Remove(c);}
            released.Clear();
        } catch(Exception e) {
            Main.Log("Native crowd suppression stopped: "+e);
            Clear();
        }
    }
    internal static void Clear() {
        foreach(var c in changed)Restore(c);
        changed.Clear(); current.Clear(); released.Clear(); sources.Clear();
        renderers.Clear(); outlines.Clear(); occluded.Clear(); delay=0;
    }
 }
}
