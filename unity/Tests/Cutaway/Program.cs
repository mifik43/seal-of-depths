using System;
using System.Collections.Generic;
using System.Diagnostics;
using SealUnity;
using UnityEngine;

internal static class Program
{
    static int checks;
    static void Check(bool yes,string message){checks++;if(!yes)throw new Exception(message);}
    static readonly Material SharedA=new Material("Shared A",new Color(.72f,.24f,.83f,.92f));
    static readonly Material SharedB=new Material("Shared B",new Color(.23f,.65f,.41f,.68f));
    static readonly Color ColorA=SharedA.GetColor("_BaseColor"),ColorB=SharedB.GetColor("_BaseColor");
    sealed class Wall
    {
        public readonly GameObject node;
        public readonly Collider collider;
        public readonly Renderer renderer;
        public readonly Material[] original;
        public Wall(string name,params Material[] materials)
        {node=new GameObject(name);renderer=new Renderer(node,materials);collider=new Collider(node);original=materials;}
    }
    static void ColorMatches(Material material,Color original,float alpha,string message)
    {original.a*=alpha;Check(material.GetColor("_BaseColor").Exactly(original),message);}
    static void Originals(Wall wall)
    {
        Check(wall.collider.enabled,"physical collider untouched");
        for(int i=0;i<wall.original.Length;i++)Check(ReferenceEquals(wall.renderer.At(i),wall.original[i]),"original restored");
        Check(SharedA.GetColor("_BaseColor").Exactly(ColorA)&&SharedB.GetColor("_BaseColor").Exactly(ColorB),"shared assets untouched");
    }
    static float Advance(float alpha,bool occluded,float dt)=>Mathf.MoveTowards(alpha,occluded?.16f:1,Mathf.Max(0,dt)*(occluded?9:5));
    static void Timeline()
    {
        var view=new RealmTacticalOcclusion();var wall=new Wall("Ordinary wall",SharedA,SharedB);
        float alpha=1;bool attached=false;
        for(int n=0;n<570;n++){
            // Stop/re-enter during both fades; cover 60/30Hz, zero dt,
            // negative dt, strong frame drops and a quality toggle.
            bool occluded=n<190||n>=195&&n<360||n>=390&&n<470;
            float dt=n%37==0?0:n%71==0?-.03f:n%13==0?.077f:n%3==0?1f/30:1f/60;
            view.Begin();
            if(n==100||n==220||n==430)wall.renderer.enabled=false;
            if(n==160||n==300||n==450)wall.renderer.enabled=true;
            if(occluded){
                Check(view.Handle(wall.collider),"real wall accepted");
                if(!attached){attached=true;alpha=1;}
            }
            if(attached)alpha=Advance(alpha,occluded,dt);
            view.End(dt);
            if(attached&&!occluded&&alpha>=.999f){attached=false;alpha=1;}
            if(attached){
                Check(view.Count==1&&!wall.renderer.forceRenderingOff&&!ReferenceEquals(wall.renderer.At(0),SharedA),"owned transparent copies");
                ColorMatches(wall.renderer.At(0),ColorA,alpha,"frame A alpha/color");
                ColorMatches(wall.renderer.At(1),ColorB,alpha,"frame B alpha/color");
                Check(wall.collider.enabled,"collisions unchanged");
            }else{Check(view.Count==0,"released");Originals(wall);}
        }
        view.Reset();Originals(wall);Check(view.Count==0,"camera switch clears");
    }
    static void Cleanup()
    {
        var view=new RealmTacticalOcclusion();
        foreach(bool playing in new[]{true,false}){
            Application.isPlaying=playing;
            var wall=new Wall("Cleanup wall",SharedA,SharedB);
            view.Begin();Check(view.Handle(wall.collider),"initial contact");view.End(.2f);
            var heldA=wall.renderer.At(0);var heldB=wall.renderer.At(1);
            wall.node.activeInHierarchy=false;view.Begin();view.End(.3f);
            Check(view.Count==0&&!heldA&&!heldB,"inactive renderer restored and copies destroyed");Originals(wall);
            wall.node.activeInHierarchy=true;view.Begin();Check(view.Handle(wall.collider),"re-entry");view.End(.2f);
            ColorMatches(wall.renderer.At(0),ColorA,.16f,"re-entry exact fade");
            heldA=wall.renderer.At(0);heldB=wall.renderer.At(1);
            UnityEngine.Object.Destroy(wall.renderer);view.Begin();view.End(.02f);
            Check(view.Count==0&&!heldA&&!heldB,"destroyed renderer releases owned copies");
        }
        var unsupported=new Wall("Unsupported",new Material("No surface",ColorA,false));
        view.Begin();Check(view.Handle(unsupported.collider),"fallback accepted");view.End(.02f);
        Check(unsupported.renderer.forceRenderingOff,"unsupported fallback hidden");
        view.Begin();view.End(0);Check(!unsupported.renderer.forceRenderingOff,"fallback restored");Originals(unsupported);
        var hidden=new Wall("Initially hidden",SharedA);hidden.renderer.forceRenderingOff=true;
        view.Begin();Check(view.Handle(hidden.collider),"prior hidden accepted");view.End(.2f);
        Check(hidden.renderer.forceRenderingOff&&ReferenceEquals(hidden.renderer.At(0),SharedA),"no clone for prior-hidden renderer");
        view.Reset();Check(hidden.renderer.forceRenderingOff&&view.Count==0,"original hidden status retained");
    }
    static void RussianPilot()
    {
        var root=new GameObject("Russian house");
        var tiers=new LOD[3];var renderers=new List<Renderer>();
        for(int i=0;i<tiers.Length;i++){
            var rs=new Renderer[13];
            for(int j=0;j<rs.Length;j++){
                var child=new GameObject("authored native tier renderer");
                child.transform.parent=root.transform;
                rs[j]=new Renderer(child,new[]{SharedA});renderers.Add(rs[j]);
            }
            tiers[i]=new LOD(rs);
        }
        root.lod=new LODGroup(tiers);
        var childWall=new GameObject("Russian architecture collision | stone facade");
        childWall.transform.parent=root.transform;var c=new Collider(childWall);
        var view=new RealmTacticalOcclusion();view.Begin();
        Check(view.Handle(c)&&view.Count==39,"bounded explicit three-tier Russian cutaway");
        view.End(.2f);foreach(var rr in renderers)ColorMatches(rr.At(0),ColorA,.16f,"native pilot fade");
        Check(c.enabled,"pilot collision remains enabled");view.Reset();
        foreach(var rr in renderers)Check(ReferenceEquals(rr.At(0),SharedA),"pilot native material restored");
        var unrelated=new GameObject("Other district");unrelated.lod=root.lod;childWall.transform.parent=unrelated.transform;
        var probe=new RealmTacticalOcclusion();probe.Begin();Check(!probe.Handle(c),"generic hierarchy not admitted by pilot label");
        Check(probe.Count==0,"pilot cannot cut away unrelated district");
    }
    static void Measure(bool baseline)
    {
        const int Frames=600,WallCount=48;
        var walls=new List<Wall>();
        for(int i=0;i<WallCount;i++)walls.Add(new Wall("Occluding "+i,SharedA,SharedB));
        var overflow=new Wall("Over budget",SharedA);
        var view=new RealmTacticalOcclusion();
        void Paint(float dt){
            view.Begin();foreach(var wall in walls)if(!view.Handle(wall.collider))throw new Exception("active wall not accepted");
            view.End(dt);
        }
        for(int i=0;i<30;i++)Paint(1f/60);
        Check(view.Count==WallCount&&!view.Handle(overflow.collider),"same 48-renderer budget");
        foreach(var wall in walls){ColorMatches(wall.renderer.At(0),ColorA,.16f,"stable fade");ColorMatches(wall.renderer.At(1),ColorB,.16f,"stable fade");}
        var stopwatch=new Stopwatch();
        Material.SetColorCalls=0;long start=GC.GetAllocatedBytesForCurrentThread();stopwatch.Start();
        for(int i=0;i<Frames;i++)Paint(1f/60);
        stopwatch.Stop();long allocated=GC.GetAllocatedBytesForCurrentThread()-start,steadyCalls=Material.SetColorCalls;
        Check(steadyCalls==(baseline?WallCount*2L*Frames:0),"unexpected steady material API calls");
        Check(allocated<=1024,"managed steady path allocation grew");
        long transition=0;Material.SetColorCalls=0;
        // Full restoration and renewed contact. Both retain identical color
        // samples and original material references.
        float alpha=.16f;for(int n=0;n<20;n++){
            view.Begin();alpha=Advance(alpha,false,1f/60);view.End(1f/60);
            foreach(var wall in walls)if(view.Count>0)ColorMatches(wall.renderer.At(0),ColorA,alpha,"restore exact");
        }
        Check(view.Count==0,"all restored");foreach(var wall in walls)Originals(wall);
        for(int i=0;i<20;i++)Paint(1f/60);
        transition=Material.SetColorCalls;
        foreach(var wall in walls)ColorMatches(wall.renderer.At(0),ColorA,.16f,"re-entry exact");
        var copy=walls[0].renderer.At(0);view.Reset();
        Check(!copy&&view.Count==0,"camera reset destroys clone");foreach(var wall in walls)Originals(wall);
        Console.WriteLine($"Cutaway {(baseline?"baseline":"optimized")}: {Frames} steady frames × {WallCount} occluding renderers × 2 materials = {steadyCalls:N0} SetColor calls; {allocated:N0} managed B; host ticks {stopwatch.ElapsedTicks:N0}; fade-out/re-entry calls {transition:N0}. Unity/native FPS not measured.");
    }
    static void Main(string[] args)
    {
        bool baseline=Array.IndexOf(args,"--baseline")>=0;
        Timeline();Cleanup();RussianPilot();Measure(baseline);
        Console.WriteLine($"{checks:N0} exact frame-color, original-material, collider, cleanup and call-count checks passed.");
    }
}
