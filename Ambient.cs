using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Mechanics.Entities;
using Kingmaker.ResourceLinks;
using Kingmaker.Visual.Animation;
using Kingmaker.Visual.Animation.Actions;
using Kingmaker.Visual.Animation.Kingmaker.Actions;

namespace BridgeCustomizer {
 internal sealed class Motion {
    internal readonly string Asset;
    internal readonly float FadeIn,FadeOut,Limit,Min,Max;
    internal Motion(string id,float fadeIn,float fadeOut,float limit) {
        Asset=id; FadeIn=fadeIn; FadeOut=fadeOut; Limit=limit;
    }
    internal Motion(float min,float max) {Min=min; Max=Math.Max(min,max);}
 }
 // Only the visual tracks are replayed. Never create a persistent cutscene player.
 internal sealed class Ambient {
    readonly List<Performer> actors=new List<Performer>();
    readonly Dictionary<string,AnimationClipWrapper> clips=new Dictionary<string,AnimationClipWrapper>();
    static readonly System.Random random=new System.Random();
    int started,failed;
    float elapsed;
    bool reported;
    internal int Count { get {return actors.Count;} }
    internal bool NeedsUpdate {get{return actors.Count>failed;}}
    internal string Status {get {return "Clip playback started: "+started+" / "+Count+"    Errors: "+failed;}}
    static float Range(float a,float b) {return a+(float)random.NextDouble()*(b-a);}
    internal void Add(AbstractUnitEntity unit,string key) { actors.Add(new Performer(this,unit,key)); }
    internal void Clear() {
        foreach(var a in actors) try {a.Stop();} catch(Exception e){Main.Log(e.Message);}
        actors.Clear(); clips.Clear(); started=failed=0; elapsed=0; reported=false;
    }
    internal void Update(float dt) {
        if(actors.Count==0 || Game.Instance==null || Game.Instance.IsUnloading || Game.Instance.IsPaused)return;
        dt=Math.Min(0.2f,Math.Max(0f,dt));
        elapsed+=dt;
        for(int i=0;i<actors.Count;i++) {
            var a=actors[i];
            if(a.Disabled)continue;
            try {a.Tick(dt);}
            catch(Exception e) {
                a.Disabled=true; failed++;
                Main.Log("Animation "+a.Key+" skipped: "+(failed==1?e.ToString():e.Message));
            }
        }
        if(!reported && (started+failed>=Count || elapsed>10)) {reported=true;Main.Log(Status);}
    }
    sealed class Performer {
        readonly Ambient owner;
        readonly AbstractUnitEntity unit;
        internal readonly string Key;
        internal bool Disabled;
        Motion[] track;
        int next;
        float blendAt;
        bool Prayer {get {return Key=="142b55";}}
        bool played;
        float wait,remaining;
        AnimationActionHandle handle;
        internal Performer(Ambient owner,AbstractUnitEntity actor,string key) {
            this.owner=owner;
            unit=actor; Key=key; wait=Range(0.15f,key=="3d3779"?3f:1.5f);
        }
        internal void Stop() {
            if(handle!=null && !handle.IsFinished && !handle.IsReleased && !handle.IsInterrupted)
                handle.Release();
            handle=null;
        }
        internal void Tick(float dt) {
            if(wait>0) {wait-=dt;return;}
            if(handle!=null) {
                if(handle.IsStarted && !played) {played=true;owner.started++;}
                if(!handle.IsFinished && !handle.IsInterrupted && !handle.IsReleased && !handle.IsSkipped) {
                    if(Prayer && blendAt>0 && handle.IsStarted && handle.GetTime()>=blendAt) {
                        // Crossfade before the last frame can give way to a standing idle.
                        Stop();
                    } else {
                        if(remaining>0 && handle.IsStarted && (remaining-=dt)<=0)Stop();
                        return;
                    }
                }
                handle=null;
            }
            if(unit.View==null || unit.View.AnimationManager==null) {wait=0.25f;return;}
            // Index zero is the standing-to-kneeling transition. Never replay it.
            if(Prayer && track!=null && next>=track.Length) next=track.Length-1;
            if(track!=null && next>=track.Length) {
                track=null;
                switch(Key) {
                    case "6472ae": wait=Range(1,2); break;
                    case "6d7ab1": case "905ce6": wait=Range(3,6); break;
                    case "ac36c5": case "b1d54c": wait=Range(1,3); break;
                    case "1f0dab": wait=Range(3,10); break;
                    case "2fb071": wait=Range(0,3); break;
                    default: wait=0.12f; break;
                }
                return;
            }
            var options=Routines.Data[Key];
            if(track==null) {track=options[random.Next(options.Length)];next=0;}
            var step=track[next++];
            if(step.Asset==null) {wait=Range(step.Min,step.Max);return;}
            AnimationClipWrapper clip;
            if(!owner.clips.TryGetValue(step.Asset,out clip) || clip==null) {
                var link=new AnimationClipWrapperLink {AssetId=step.Asset};
                clip=link.Load(false,false);
                if(clip==null)throw new InvalidOperationException("Missing clip "+step.Asset);
                owner.clips[step.Asset]=clip;
            }
            var manager=unit.View.AnimationManager;
            var action=UnitAnimationActionClip.Create(clip,"BridgeCustomizer");
            bool loop=clip.IsLooping && (step.Limit>0 || next==track.Length);
            blendAt=Prayer && !loop?Math.Max(0.25f,clip.Length-0.18f):0f;
            action.DurationType=(Prayer || loop)?ClipDurationType.Endless:ClipDurationType.Oneshot;
            action.TransitionIn=Prayer?0.18f:step.FadeIn;
            action.TransitionOut=Prayer?0.18f:step.FadeOut;
            remaining=step.Limit;
            if(loop && remaining<=0 && options.Length>1)remaining=Math.Max(clip.Length,Range(5,12));
            handle=manager.CreateHandle(action);
            handle.HasCrossfadePriority=true;
            handle.SkipFirstTick=false;
            handle.SkipFirstTickOnHandle=false;
            handle.CorrectTransitionOutTime=true;
            manager.Execute(handle);

        }
    }
 }
}
