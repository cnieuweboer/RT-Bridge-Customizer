using System;
using System.Collections.Generic;
using Kingmaker;
using Kingmaker.AreaLogic.Cutscenes;
using Kingmaker.AreaLogic.Cutscenes.Commands;
using Kingmaker.Blueprints;
using Kingmaker.Designers.EventConditionActionSystem.ContextData;
using Kingmaker.Designers.EventConditionActionSystem.NamedParameters;
using Kingmaker.EntitySystem;
using Kingmaker.Mechanics.Entities;

namespace BridgeCustomizer {
 internal sealed class NativePlayback {
    internal bool Enabled=true;
    readonly string label;
    internal NativePlayback(string label) {this.label=label;}
    internal readonly Ambient Clips=new Ambient();
    sealed class Request {
        internal AbstractUnitEntity Actor;
        internal string Key,Id;
        internal SceneEntitiesState Owner;
    }
    readonly Queue<Request> queue=new Queue<Request>();
    readonly List<CutscenePlayerData> players=new List<CutscenePlayerData>();
    SceneEntitiesState temporary;
    float elapsed;
    int fallback;
    internal int Count {get{return players.Count+queue.Count+fallback;}}
    // Owlcat ticks launched players. Only pending starts and live clip tracks need us.
    internal bool NeedsUpdate {get{return queue.Count!=0 || Clips.NeedsUpdate;}}
    internal string Status {get{return label+" scripts launched: "+players.Count+" / "+Count+"    Fallbacks: "+fallback;}}
    internal void Add(AbstractUnitEntity actor,string key,SceneEntitiesState owner) {
        string id;
        if(!Enabled || !Scripts.Ids.TryGetValue(key,out id))Clips.Add(actor,key);
        else queue.Enqueue(new Request{Actor=actor,Key=key,Id=id,Owner=owner});
        Main.SyncPlaybackUpdates();
    }
    // Only the audited spawner scripts can enter here. Reject extra commands
    // introduced by a different game build or a blueprint patch.
    static bool Allowed(Gate gate,HashSet<Gate> seen) {
        if(gate==null || !seen.Add(gate))return true;
        if(seen.Count>32)return false;
        foreach(var track in gate.Tracks) {
            foreach(var command in track.Commands) {
                if(command is CommandUnitPlayCutsceneAnimation || command is CommandDelay ||
                   command is CommandMarkUnitControlled)continue;
                var signal=command as CommandActivateGate;
                if(signal==null || !Allowed(signal.SignalData.Gate,seen))return false;
            }
            if(!Allowed(track.EndGate,seen))return false;
        }
        return true;
    }
    void Start(Request r) {
        var scene=ResourcesLibrary.TryGetBlueprint<Cutscene>(r.Id);
        if(scene==null || scene.LockControl || scene.ForbidDialogs || scene.ShowOverlay ||
           (scene.Anchors!=null && scene.Anchors.Length!=0) ||
           (scene.OnStopped!=null && scene.OnStopped.Actions!=null && scene.OnStopped.Actions.Length!=0) ||
           (scene.OnFinished!=null && scene.OnFinished.Actions!=null && scene.OnFinished.Actions.Length!=0) ||
           !Allowed(scene,new HashSet<Gate>()))throw new InvalidOperationException("Script unavailable or outside approved commands");
        if(r.Owner==null || !r.Owner.SkipSerialize || r.Actor.HoldingState!=r.Owner)
            throw new InvalidOperationException("Temporary actor state unavailable");
        // Dispose the players before their actors. Never pass a null state to Play.
        if(temporary==null)temporary=new SceneEntitiesState(r.Owner.SceneName){SkipSerialize=true};
        using(SpawnedUnitData.Request().Setup(r.Actor,temporary)) {
            var args=new ParametrizedContextSetter();
            args.AdditionalParams.Add("Spawned",r.Actor.FromAbstractUnitEntity());
            var view=CutscenePlayerView.Play(scene,args,false,temporary);
            var data=view.PlayerData;
            players.Add(data);
            try {data.TickScene(false);}
            catch {if(!data.IsDisposed && !data.IsFinished)data.Stop();players.Remove(data);throw;}
        }
    }
    internal void Update(float dt) {
        StartQueued(dt);
        Clips.Update(dt);
    }
    void StartQueued(float dt) {
        if(queue.Count==0 || Game.Instance==null || Game.Instance.IsUnloading || Game.Instance.IsPaused)return;
        elapsed+=Math.Max(0,Math.Min(0.2f,dt));
        int left=Math.Min(4,queue.Count);
        while(left-->0 && queue.Count>0) {
            var r=queue.Dequeue();
            try {
                if(elapsed<5 && (r.Actor.HoldingState==null || r.Actor.View==null)) {queue.Enqueue(r);continue;}
                Start(r);
            } catch(Exception e) {
                fallback++;
                Main.Log("Script fallback "+r.Id+" "+(fallback==1?e.ToString():e.Message));
                Clips.Add(r.Actor,r.Key);
            }
        }
        if(queue.Count==0)Main.Log(Status);
    }
    internal void Clear() {
        queue.Clear();
        var state=temporary;temporary=null;
        // SceneEntitiesState.Dispose invokes OnDispose for all remaining players
        // inside the engine's DisposeInProgress context, releasing their tracks.
        if(state!=null)try {state.Dispose();}catch(Exception e){Main.Log(e.ToString());}
        players.Clear();elapsed=0;fallback=0;
        Clips.Clear();
        Main.SyncPlaybackUpdates();
    }
 }
}
