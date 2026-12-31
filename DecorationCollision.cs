using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Pathfinding;
using UnityEngine;

namespace BridgeCustomizer {
 internal static partial class Palace {
    static readonly List<NavmeshCut> hiddenCuts=new List<NavmeshCut>();
    static readonly List<Collider> hiddenSurfaces=new List<Collider>();

    static void RestoreDecorationCollision() {
        foreach(var c in hiddenCuts)if(c!=null)c.enabled=true;
        foreach(var c in hiddenSurfaces)if(c!=null)c.enabled=true;
        hiddenCuts.Clear();
        hiddenSurfaces.Clear();
    }

    // Only the active rectangular cuts authored for these decorations.
    // Configure them before the parent is activated and registered with A*.
    static void AddDecorationCut(string[] r) {
        var t=Child(inCabin?"Cabin obstacle":"Palace obstacle",group.transform);
        Pose(t,r,2);
        if(!inCabin)t.gameObject.layer=12;
        var cut=t.gameObject.AddComponent<NavmeshCut>();
        cut.type=NavmeshCut.MeshType.Rectangle;
        cut.rectangleSize=new Vector2(Number(r,12),Number(r,13));
        cut.height=Number(r,14);
        cut.center=Vec(r,15);
        cut.useRotationAndScale=r[18]=="1";
        cut.cutsAddedGeom=true;
        cut.isDual=false;
    }

    // Only the non-trigger collision types and layers found under the
    // decoration roots. Leave actors, interactables and shared scenery alone.
    static void HidePalaceCollision(GameObject root) {
        foreach(var cut in root.GetComponentsInChildren<NavmeshCut>(true)) {
            if(!cut.enabled || cut.gameObject.layer!=12)continue;
            hiddenCuts.Add(cut);
            cut.enabled=false;
        }
        foreach(var c in root.GetComponentsInChildren<Collider>(true)) {
            if(!c.enabled || c.isTrigger)continue;
            int layer=c.gameObject.layer;
            if(!(c is MeshCollider && layer==27) && !(c is BoxCollider && (layer==0 || layer==8 || layer==14)))continue;
            hiddenSurfaces.Add(c);
            c.enabled=false;
        }
    }

    // Build after the visual animation hierarchy so its mesh indices stay stable.
    // Rows contain a world pose followed by a mesh reference, box or cut dimensions.
    static int BuildPalaceCollision(string key) {
        var assets=new Assets();
        int count=0;
        using(var reader=new StreamReader(typeof(Palace).Assembly.GetManifestResourceStream("PalaceCollision.txt"))) {
            string line;
            while((line=reader.ReadLine())!=null && line!="---")assets.catalog.Add(line.Split('|'));
            while((line=reader.ReadLine())!=null) {
                if(!line.StartsWith(key+"|",System.StringComparison.Ordinal))continue;
                var r=line.Split('|');
                count++;
                if(r[1]=="N"){AddDecorationCut(r);continue;}
                var t=Child("Palace surface",group.transform);
                Pose(t,r,2);
                if(r[1]=="M") {
                    t.gameObject.layer=27;
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh=assets.Get<Mesh>(r[12]);
                } else if(r[1]=="B") {
                    t.gameObject.layer=int.Parse(r[12],CultureInfo.InvariantCulture);
                    var box=t.gameObject.AddComponent<BoxCollider>();
                    box.size=Vec(r,13);
                    box.center=Vec(r,16);
                } else throw new IOException("Unknown palace collision type "+r[1]);
            }
        }
        if(count==0)throw new IOException("Missing palace collision layout "+key);
        return count;
    }
 }
}
