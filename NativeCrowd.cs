using System;
using System.Collections.Generic;
using HarmonyLib;
using Kingmaker.Mechanics.Entities;
using Kingmaker.View;
using Kingmaker.View.Equipment;
using Kingmaker.View.Mechanics.Entities;
using Kingmaker.View.Spawners;
using Owlcat.Runtime.Visual.Highlighting;
using Owlcat.Runtime.Visual.OccludedObjectHighlighting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BridgeCustomizer {
 internal static class NativeCrowd {
    static readonly Dictionary<UnitSpawnerBase,Member> sources=new Dictionary<UnitSpawnerBase,Member>();
    static readonly Dictionary<AbstractUnitEntity,Member> actors=new Dictionary<AbstractUnitEntity,Member>();
    static readonly Dictionary<AbstractUnitEntityView,Member> views=new Dictionary<AbstractUnitEntityView,Member>();

    internal static void Install(Harmony h) {
        h.Patch(AccessTools.Method(typeof(UnitSpawnerBase),"Spawn",Type.EmptyTypes),postfix:Hook("Spawned"));
        h.Patch(AccessTools.Method(typeof(EntityViewBase),"AttachToData"),postfix:Hook("Attached"));
        h.Patch(AccessTools.Method(typeof(EntityViewBase),"DetachFromData"),prefix:Hook("Detaching"));
        // Owlcat's Character.OnUpdated subscriber calls this for both baked and rebuilt outfits.
        h.Patch(AccessTools.Method(typeof(AbstractUnitEntityView),"MarkRenderersAndCollidersAreUpdated"),postfix:Hook("Changed"));
        h.Patch(AccessTools.Method(typeof(UnitViewHandsEquipment),"RaiseModelSpawned"),postfix:Hook("EquipmentChanged"));
    }
    static HarmonyMethod Hook(string name) {return new HarmonyMethod(AccessTools.Method(typeof(NativeCrowd),name));}

    // Quarters and palace never coexist, but quarters and bridge share a scene.
    // Keep these registrations separate so redecorating cannot unhide the bridge.
    static readonly List<UnitSpawner> captives=new List<UnitSpawner>();
    static bool IsCabinCaptive(string name) {
        return name=="Chaos_NPC_Slave 5" || name=="Chaos_NPC_Slave 5 (1)" || name=="Chaos_NPC_Slave 5 (2)";
    }
    static void Register(UnitSpawner spawn) {
        sources.Add(spawn,new Member());
        if(spawn.Data!=null && spawn.HasSpawned)Spawned(spawn,spawn.SpawnedUnit);
    }
    internal static void TrackCaptives(GameObject root,bool cabin) {
        foreach(var spawn in root.GetComponentsInChildren<UnitSpawner>(true)) {
            if(spawn==null || sources.ContainsKey(spawn))continue;
            var parent=spawn.transform.parent;
            if(parent==null)continue;
            string n=spawn.name;
            if(cabin) {
                if(parent.name!="BackGroundNPC" || !IsCabinCaptive(n))continue;
            } else {
                if(parent.name!="ChaosNPC" || (n!="Royal (46)" && n!="Royal (47)" && n!="Royal (48)"))continue;
            }
            captives.Add(spawn);
            Register(spawn);
        }
        Main.Log((cabin?"Quarters":"Palace")+" native prisoner spawners tracked: "+captives.Count);
    }
    internal static void ClearCaptives() {
        foreach(var spawn in captives) {
            Member member;
            if(!sources.TryGetValue(spawn,out member))continue;
            sources.Remove(spawn);
            if(member.actor!=null)actors.Remove(member.actor);
            member.Detach();
        }
        captives.Clear();
    }
    internal static void Track(Scene scene) {
        foreach(var root in scene.GetRootGameObjects())
        foreach(var spawn in root.GetComponentsInChildren<UnitSpawner>(true)) {
            if(spawn==null || sources.ContainsKey(spawn))continue;
            string n=spawn.name;
            if(IsCabinCaptive(n))continue;
            if(!n.StartsWith("Back_NPC_",StringComparison.Ordinal) &&
               !n.StartsWith("Chaos_NPC_",StringComparison.Ordinal) &&
               !n.StartsWith("Hope_CrewMemberNavy",StringComparison.Ordinal))continue;
            Register(spawn);
        }
        Main.Log("Tracking native crowd in "+scene.name+" ("+(sources.Count-captives.Count)+" bridge spawners total)");
    }
    // Spawn may finish before or after a view is attached. Remember the actor
    // even while detached so a replacement view gets the same treatment.
    static void Spawned(UnitSpawnerBase __instance,AbstractUnitEntity __result) {
        Member member;
        if(sources.Count==0 || __result==null || !sources.TryGetValue(__instance,out member))return;
        try {
            if(member.actor!=null && member.actor!=__result) {
                actors.Remove(member.actor);
                member.Detach();
            }
            member.actor=__result;
            actors[__result]=member;
            if(__result.View!=null)member.Attach(__result.View);
        } catch(Exception e){Main.Log("Native crowd spawn: "+e);}
    }
    static void Attached(EntityViewBase __instance) {
        if(actors.Count==0)return;
        var view=__instance as AbstractUnitEntityView;
        if(view==null)return;
        try {
            Member member;
            var actor=view.Data;
            if(actor!=null && actors.TryGetValue(actor,out member))member.Attach(view);
        } catch(Exception e){Main.Log("Native crowd attach: "+e);}
    }
    static void Detaching(EntityViewBase __instance) {
        if(views.Count==0)return;
        var view=__instance as AbstractUnitEntityView;
        Member member;
        if(view!=null && views.TryGetValue(view,out member))member.Detach();
    }
    static void EquipmentChanged(UnitViewHandsEquipment __instance) {
        if(views.Count!=0)Changed(__instance.View);
    }
    static void Changed(AbstractUnitEntityView __instance) {
        Member member;
        if(views.Count!=0 && __instance!=null && views.TryGetValue(__instance,out member))member.Refresh();
    }

    sealed class Member {
        internal AbstractUnitEntity actor;
        AbstractUnitEntityView view;
        bool refreshing;
        readonly List<Renderer> renderers=new List<Renderer>();
        readonly List<Highlighter> outlines=new List<Highlighter>();
        readonly List<OccludedObjectHighlighter> occluded=new List<OccludedObjectHighlighter>();
        // Keep ownership local to this view. A refresh must never restore a
        // different hidden actor's equipment or a previously disabled outline.
        HashSet<Component> changed=new HashSet<Component>();
        HashSet<Component> next=new HashSet<Component>();

        internal void Attach(AbstractUnitEntityView value) {
            if(view!=value) {
                Detach();
                view=value;
                views[value]=this;
            }
            Refresh();
        }
        internal void Detach() {
            if(!ReferenceEquals(view,null))views.Remove(view);
            view=null;
            foreach(var c in changed)Restore(c);
            changed.Clear();
        }
        static void Restore(Component c) {
            if(c==null)return;
            var r=c as Renderer;
            if(r!=null)r.forceRenderingOff=false;
            else ((Behaviour)c).enabled=true;
        }
        void Suppress(Behaviour b) {
            if(b==null || (!b.enabled && !changed.Contains(b)))return;
            next.Add(b);
            if(b.enabled)b.enabled=false;
        }
        void Hide(GameObject go) {
            go.GetComponentsInChildren<Renderer>(true,renderers);
            foreach(var r in renderers) {
                if(r==null || (r.forceRenderingOff && !changed.Contains(r)))continue;
                next.Add(r);
                if(!r.forceRenderingOff)r.forceRenderingOff=true;
            }
            go.GetComponentsInChildren<Highlighter>(true,outlines);
            foreach(var h in outlines)Suppress(h);
            go.GetComponentsInChildren<OccludedObjectHighlighter>(true,occluded);
            foreach(var h in occluded)Suppress(h);
        }
        internal void Refresh() {
            if(refreshing || view==null)return;
            refreshing=true;
            try {
                Hide(view.gameObject);
                var avatar=view.CharacterAvatar;
                if(avatar!=null) {
                    if(!avatar.transform.IsChildOf(view.transform))Hide(avatar.gameObject);
                    var parts=avatar.OutfitObjectsSpawned;
                    if(parts!=null)for(int i=0;i<parts.Count;i++) {
                        var part=parts[i];
                        if(part==null || part.GameObject==null)continue;
                        var t=part.GameObject.transform;
                        if(!t.IsChildOf(view.transform) && !t.IsChildOf(avatar.transform))Hide(part.GameObject);
                    }
                }
                foreach(var c in changed)if(!next.Contains(c))Restore(c);
                var old=changed; changed=next; next=old;
            } catch(Exception e) {
                changed.UnionWith(next);
                Main.Log("Native crowd appearance: "+e);
            } finally {
                next.Clear(); renderers.Clear(); outlines.Clear(); occluded.Clear();
                refreshing=false;
            }
        }
    }
    internal static void Clear() {
        captives.Clear(); views.Clear(); actors.Clear();
        foreach(var member in sources.Values)member.Detach();
        sources.Clear();
    }
 }
}
