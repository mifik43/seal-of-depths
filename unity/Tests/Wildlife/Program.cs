using System;
using System.Reflection;
using System.Linq;
using SealUnity;
using UnityEngine;
class Program
{
    static int checks;
    static void Check(bool yes,string message){checks++;if(!yes)throw new Exception(message);}
    static float DistanceXZ(Vector3 a,Vector3 b){var d=a-b;d.y=0;return d.magnitude;}
    sealed class Fixture
    {
        public readonly DemoBootstrap Game;
        public readonly RealmLocalWildlife Wildlife;
        readonly object creature;
        readonly bool surface;
        readonly FieldInfo actualField;
        readonly Transform visual;
        public Vector3 Actual=>(Vector3)actualField.GetValue(creature);
        public bool Visible=>visual.gameObject.activeSelf;
        public Transform Visual=>visual;
        public float Gait=>(float)creature.GetType().GetField("gait").GetValue(creature);
        public Fixture(RealmLocalWildlife.Species species=RealmLocalWildlife.Species.Rabbit)
        {
            Time.time=0;Time.deltaTime=1f/60;Physics.AllowsDirection=null;
            var parent=new GameObject("fixture world");Game=new GameObject("fixture game").AddComponent<DemoBootstrap>();surface=species==RealmLocalWildlife.Species.Rabbit;Game.Area=surface?DemoArea.Forest:DemoArea.UndergroundDungeon;
            Game.Hero=new GameObject("fixture hero").AddComponent<FirstPersonHero>();Game.Hero.Body=Game.Hero.gameObject.AddComponent<CharacterController>();
            Wildlife=new RealmLocalWildlife(Game,new DemoPalette(),parent.transform);Wildlife.Tick(surface,false,false);
            var pool=(Array)typeof(RealmLocalWildlife).GetField("pool",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(Wildlife);
            if(species==RealmLocalWildlife.Species.Mouse){Time.time=.26f;Wildlife.Tick(surface,false,false);}
            creature=pool.GetValue((int)species,species==RealmLocalWildlife.Species.Mouse?1:0);Check(creature!=null,"habitat spawned actual "+species);
            actualField=creature.GetType().GetField("actual");visual=((GameObject)creature.GetType().GetField("obj").GetValue(creature)).transform;
            // Settle interpolation to its real confirmed spawn; the fixture
            // changes only the test hero and obstacle, not rabbit AI state.
            visual.position=Actual;Game.Hero.transform.position=Actual-Vector3.forward*(surface?2:.8f);
        }
        public bool Squashed=>visual.localScale.y<.2f;
        public float FlattenedUntil=>(float)creature.GetType().GetField("flattenedUntil").GetValue(creature);
        public float WakeAt=>(float)creature.GetType().GetField("wakeAt").GetValue(creature);
        public void PrimeFootfall(Vector3 endpoint,float travel)
        {
            // Establish the preceding sample through the actual Tick, not by
            // injecting internal state. Flat floor; blocked routes keep the
            // insect at its confirmed visible position throughout this test.
            Physics.AllowsDirection=_=>false;
            Game.Hero.Body.isGrounded=false;
            Game.Hero.transform.position=endpoint-Vector3.forward*travel;
            Time.deltaTime=0;Wildlife.Tick(surface,false,false);
        }
        public void LandFootfall(Vector3 endpoint,float elapsed,bool grounded)
        {
            Game.Hero.Body.isGrounded=grounded;
            Game.Hero.transform.position=endpoint;
            Time.deltaTime=elapsed;Time.time+=elapsed;Wildlife.Tick(surface,false,false);
        }
        public Vector3 Step(Func<Vector3,bool> clear)
        {
            Physics.AllowsDirection=clear;Time.time+=.10f;Physics.GroundQueries=Physics.SphereQueries=0;Wildlife.Tick(surface,false,false);return Actual;
        }
    }
    static Vector3 LocalToRoot(Transform t,Transform root,Vector3 v){
        for(;t!=root;t=t.Parent){v=new Vector3(v.x*t.localScale.x,v.y*t.localScale.y,v.z*t.localScale.z);v=t.localRotation*v+t.localPosition;}
        return v;
    }
    static (Vector3 min,Vector3 max) MeshBounds(Fixture f,bool bodyOnly){
        var lo=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);var hi=new Vector3(float.MinValue,float.MinValue,float.MinValue);int meshCount=0;
        foreach(var mf in f.Visual.gameObject.GetComponentsInChildren<MeshFilter>()){
            if(bodyOnly&&mf.gameObject.name!="Shaped torso and haunch"&&mf.gameObject.name!="Muzzle and skull")continue;
            var mesh=mf.sharedMesh;Check(mesh.vertices.Length>0&&mesh.triangles.Length%3==0&&mesh.uv.Length==mesh.vertices.Length,"actual retained mesh data");meshCount++;
            foreach(var v in mesh.vertices){Check(float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z),"finite authored vertex");var q=LocalToRoot(mf.transform,f.Visual,v);lo=new Vector3(Math.Min(lo.x,q.x),Math.Min(lo.y,q.y),Math.Min(lo.z,q.z));hi=new Vector3(Math.Max(hi.x,q.x),Math.Max(hi.y,q.y),Math.Max(hi.z,q.z));}
            foreach(var i in mesh.triangles)Check(i>=0&&i<mesh.vertices.Length,"valid authored triangle index");
            for(int i=0;i<mesh.triangles.Length;i+=3){var a=mesh.vertices[mesh.triangles[i]];var b=mesh.vertices[mesh.triangles[i+1]];var c=mesh.vertices[mesh.triangles[i+2]];var u=b-a;var v=c-a;var cross=new Vector3(u.y*v.z-u.z*v.y,u.z*v.x-u.x*v.z,u.x*v.y-u.y*v.x);Check(cross.sqrMagnitude>1e-27f,"non-degenerate actual authored triangle");}
            if(mf.gameObject.name=="Curved limb"||mf.gameObject.name=="Shaped torso and haunch"||mf.gameObject.name=="Muzzle and skull") {
                var reachable=new bool[mesh.vertices.Length];var adjacency=new System.Collections.Generic.List<int>[mesh.vertices.Length];for(int i=0;i<adjacency.Length;i++)adjacency[i]=new System.Collections.Generic.List<int>();
                for(int i=0;i<mesh.triangles.Length;i+=3)for(int j=0;j<3;j++){int a=mesh.triangles[i+j],b=mesh.triangles[i+(j+1)%3];adjacency[a].Add(b);adjacency[b].Add(a);}
                var queue=new System.Collections.Generic.Queue<int>();reachable[0]=true;queue.Enqueue(0);while(queue.Count>0){foreach(int n in adjacency[queue.Dequeue()])if(!reachable[n]){reachable[n]=true;queue.Enqueue(n);}}
                Check(reachable.All(x=>x),"each actual torso, muzzle and articulated limb is one connected mesh, not scattered ellipses");
            }
        }
        Check(meshCount>=2,"assembled anatomy includes actual skin meshes");return(lo,hi);
    }
    static void VisualAndCity(){
        foreach(var species in new[]{RealmLocalWildlife.Species.Rabbit,RealmLocalWildlife.Species.Mouse,RealmLocalWildlife.Species.Roach}){
            // Underground starts Roach at slot0, Mouse at slot1; use the
            // Fixture species creation path with corrected index below.
            var f=new Fixture(species);var b=MeshBounds(f,true);var full=MeshBounds(f,false);float length=b.max.z-b.min.z;
            Console.WriteLine($"Actual {species} rest body + head {length:F4}m, full length {full.max.z-full.min.z:F4}m");
            switch(species){case RealmLocalWildlife.Species.Rabbit:Check(length>=.30f&&length<=.50f,"rabbit body metre scale");break;
            case RealmLocalWildlife.Species.Mouse:Check(length>=.07f&&length<=.125f,"mouse body metre scale");break;
            default:Check(length>=.02f&&length<=.05f,"roach body metre scale");break;}
            Check(full.min.y>=-.025f,"rest anatomy above approximate floor");
            // At late world time state changes no longer multiply elapsed time
            // into a discontinuous animation phase. Bound actual Tick deltas.
            for(int i=0;i<80;i++){
                Time.deltaTime=1f/60f;Time.time=500f+i/60f;f.Game.Hero.transform.position=f.Actual-Vector3.forward*(i<20?8f:i<55?.5f:8f);float before=f.Gait;
                f.LandFootfall(f.Game.Hero.transform.position,1f/60f,false);float after=f.Gait;float delta=(after-before+2*Mathf.PI)%(2*Mathf.PI);
                Check(delta<=35f/60f+.001f,"actual gait phase increment bounded at idle/alarm transition");
            }
        }
        var gardens=RealmEarthCapitalLayout.Plots.Where(p=>p.Kind=="garden").ToArray();bool anyGarden=false;
        foreach(var g in gardens)for(float x=g.X-g.Width/2+1;x<g.X+g.Width/2-1;x+=2)for(float z=g.Z-g.Depth/2+1;z<g.Z+g.Depth/2-1;z+=2)if(RealmLocalWildlife.AllowedCitySurface(RealmLocalWildlife.Species.Rabbit,x,z))anyGarden=true;
        Check(anyGarden,"actual green garden habitat available");
        foreach(var b in RealmEarthCapitalLayout.Bridges)foreach(var type in new[]{RealmLocalWildlife.Species.Rabbit,RealmLocalWildlife.Species.Mouse,RealmLocalWildlife.Species.Roach})Check(!RealmLocalWildlife.AllowedCitySurface(type,b.X,0),"no small creatures spawn on bridges");
        var plaza=RealmEarthCapitalLayout.Get("ПЛ-1");Check(!RealmLocalWildlife.AllowedCitySurface(RealmLocalWildlife.Species.Rabbit,plaza.X,plaza.Z),"no rabbits on ceremonial plaza");
    }
    static Fixture Footfall(float travel,float elapsed,float distance=.12f,float vertical=0,bool grounded=true,RealmLocalWildlife.Species species=RealmLocalWildlife.Species.Roach)
    {
        var f=new Fixture(species);var endpoint=f.Actual-Vector3.forward*distance+Vector3.up*vertical;
        f.PrimeFootfall(endpoint,travel);f.LandFootfall(endpoint,elapsed,grounded);return f;
    }
    static void Footfalls()
    {
        // Test the actual visual squash branch at identical walking speed,
        // not only the scalar predicate. Print every rate before asserting so
        // the failing old baseline retains evidence of the rate dependency.
        bool consistent=true;
        foreach(int fps in new[]{30,60,90,120,240}){
            float elapsed=1f/fps;
            var f=Footfall(elapsed,elapsed);
            Console.WriteLine($"Actual Tick footfall: 1m/s @ {fps}fps, travel {elapsed:F6}m, squashed={f.Squashed}");
            consistent&=f.Squashed;
        }
        Check(consistent,"same 1m/s footfall must squash at every display refresh rate");
        foreach(int fps in new[]{30,60,90,120,240}){
            float elapsed=1f/fps;
            foreach(float speed in new[]{0f,.5f,.895f,.905f,1f,3.3f,7.5f}){
                var f=Footfall(speed*elapsed,elapsed);
                Check(f.Squashed==(speed>.9f),$"actual Tick speed {speed} @ {fps}Hz, squash threshold .9m/s");
                if(f.Squashed){
                    Check(f.Visible&&Math.Abs(f.FlattenedUntil-(Time.time+.35f))<.00001f&&Math.Abs(f.WakeAt-(Time.time+15f))<.00001f,"same squash duration and recycle cooldown");
                }
            }
            Check(!Footfall(3.3f*elapsed,elapsed,grounded:false).Squashed,"airborne hero cannot trample insects");
            Check(!Footfall(3.3f*elapsed,elapsed,distance:.29f).Squashed,"outside footfall distance cannot trample insects");
            Check(!Footfall(3.3f*elapsed,elapsed,distance:.05f,vertical:.24f).Squashed,"vertical gap prevents footfall even inside distance radius");
            Check(!Footfall(3.3f*elapsed,elapsed,species:RealmLocalWildlife.Species.Rabbit).Squashed,"rabbit never squashed");
            // Exactly the previous 60Hz threshold, scaled to this timestep;
            // retain the strict comparison at the scalar boundary.
            float threshold=.015f*(elapsed/(1f/60f));
            Check(!RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,threshold,.12f,.1f,elapsed),"strict original threshold at each timestep");
            Check(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,threshold+.00001f,.12f,.1f,elapsed),"immediately above threshold allowed");
        }
        // The hero clamps its movement to .08s on a stalled frame, while
        // wildlife animation uses .05s. A 1m/s capped move is still a footfall;
        // a slow .5m/s capped step is not. Full-strength grounded dash remains.
        Check(Footfall(.08f,.2f).Squashed,"stall uses actual capped hero timestep");
        Check(!Footfall(.04f,.2f).Squashed,"stall does not use smaller animation timestep");
        Check(Footfall(.60f,.2f).Squashed,"grounded dash remains possible after a stalled frame");
        Check(!Footfall(.04f,0).Squashed,"zero-delta pause relocation cannot cause footfall");
        Check(!Footfall(5f,1f/60).Squashed,"nonlocal teleport landing beside insect cannot cause footfall");
        // A relocation while character creation is visible must not be
        // interpreted as fresh movement in the first unpaused gameplay frame.
        var creation=new Fixture(RealmLocalWildlife.Species.Roach);
        var end=creation.Actual-Vector3.forward*.12f;
        creation.PrimeFootfall(end,.40f);creation.Game.CreationOpen=true;
        creation.LandFootfall(end,1f/60,true);creation.Game.CreationOpen=false;
        creation.LandFootfall(end,1f/60,true);
        Check(!creation.Squashed,"creation-open sample resynchronizes instead of treating old position as motion");
        var pause=new Fixture(RealmLocalWildlife.Species.Roach);
        end=pause.Actual-Vector3.forward*.12f;pause.PrimeFootfall(end,.04f);
        pause.LandFootfall(end,0,true);pause.LandFootfall(end,1f/60,true);
        Check(!pause.Squashed,"stationary resume after pause neither stomps nor charges previous movement");
        var replaced=new Fixture(RealmLocalWildlife.Species.Roach);
        end=replaced.Actual-Vector3.forward*.12f;replaced.PrimeFootfall(end,.40f);
        replaced.Game.Hero=new GameObject("replacement hero").AddComponent<FirstPersonHero>();
        replaced.Game.Hero.Body=replaced.Game.Hero.gameObject.AddComponent<CharacterController>();
        replaced.LandFootfall(end,1f/60,true);
        Check(!replaced.Squashed,"first sample of replaced hero is not old hero movement");
        // A two-frame approach crosses the proximity radius only on the
        // current frame. Fast/slow cases alternate short and long deltas,
        // so reusing the previous frame's elapsed would classify incorrectly.
        foreach(float speed in new[]{.5f,1f})foreach(int priorFps in new[]{30,60,90,120,240})foreach(int currentFps in new[]{30,60,90,120,240}){
            float priorElapsed=1f/priorFps,elapsed=1f/currentFps;
            var variable=new Fixture(RealmLocalWildlife.Species.Roach);
            var priorEndpoint=variable.Actual-Vector3.forward*.281f;
            variable.PrimeFootfall(priorEndpoint,speed*priorElapsed);
            variable.LandFootfall(priorEndpoint,priorElapsed,true);
            Check(!variable.Squashed,"prior movement outside radius cannot stomp");
            variable.LandFootfall(priorEndpoint+Vector3.forward*(speed*elapsed),elapsed,true);
            Check(variable.Squashed==(speed>.9f),$"actual Tick uneven timing {priorFps}->{currentFps}fps at {speed}m/s");
        }
        foreach(float invalid in new[]{0f,-1f,float.NaN,float.PositiveInfinity})
            Check(!RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.06f,.12f,.1f,invalid),"invalid elapsed cannot stomp");
        Check(!RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,float.PositiveInfinity,.12f,.1f,1f/60),"nonfinite displacement cannot stomp");
        Check(!RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.04f,.28f,.1f,1f/60)&&!RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.04f,.12f,.23f,1f/60),"original strict distance and vertical radii");
    }
    static void Main()
    {
        var trapped=new Fixture();var before=trapped.Actual;var hero=trapped.Game.Hero.transform.position;
        var after=trapped.Step(direction=>direction.z<-.30f); // only path toward player is open
        float delta=DistanceXZ(after,hero)-DistanceXZ(before,hero);
        Console.WriteLine($"Actual RealmLocalWildlife.Tick, rabbit corner: distance before {DistanceXZ(before,hero):F4}, after {DistanceXZ(after,hero):F4}, delta {delta:F4}m");
        Check(delta>=-.00001f,"cornered rabbit must not run toward approaching player");
        Check(Vector3.Distance(after,before)<.00001f,"no safe path means stay in place");
        Check(Physics.GroundQueries<=5&&Physics.SphereQueries<=5,"same bounded path probe budget");
        // When an obstacle clears, the still-alarmed animal resumes escape.
        after=trapped.Step(_=>true);Check(DistanceXZ(after,hero)>DistanceXZ(before,hero)+.20f,"safe exit resumes after obstruction clears");
        foreach(int side in new[]{-1,1}){
            var escape=new Fixture();before=escape.Actual;hero=escape.Game.Hero.transform.position;
            after=escape.Step(direction=>direction.x*side>.5f&&direction.z>.7f);
            Check(DistanceXZ(after,hero)>DistanceXZ(before,hero)+.05f,"rabbit escapes via either safe side");
            Check((after.x-before.x)*side>.05f,"correct safe side was accepted");
            Check(escape.Wildlife.VisibleCount<=RealmLocalWildlife.PoolSize,"same visible budget");
        }
        var open=new Fixture();before=open.Actual;hero=open.Game.Hero.transform.position;after=open.Step(_=>true);
        Check(Math.Abs((DistanceXZ(after,hero)-DistanceXZ(before,hero))-.255f)<.0002f,"existing unobstructed flee speed remains 2.55m/s");
        // Approach from the opposite side on next tick: threat direction is
        // recalculated by the existing behavior, not a stale heading.
        var old=after;open.Game.Hero.transform.position=old+Vector3.forward*2;
        after=open.Step(_=>true);Check(after.z<old.z-.20f,"rabbit reacts to new threat direction");
        var distant=new Fixture();distant.Game.Hero.transform.position=distant.Actual-Vector3.forward*21;
        distant.Step(_=>true);Check(!distant.Visible&&distant.Wildlife.VisibleCount==0,"unchanged distance-based recycle at habitat boundary");
        var insect=new Fixture(RealmLocalWildlife.Species.Roach);before=insect.Actual;hero=insect.Game.Hero.transform.position;
        after=insect.Step(_=>true);Check(Math.Abs((DistanceXZ(after,hero)-DistanceXZ(before,hero))-.08f)<.0002f,"existing cavern roach flee speed remains .8m/s");
        Check(RealmLocalWildlife.AlertRadius(RealmLocalWildlife.Species.Rabbit)==4.6f&&RealmLocalWildlife.AlertRadius(RealmLocalWildlife.Species.Mouse)==2.1f&&RealmLocalWildlife.AlertRadius(RealmLocalWildlife.Species.Roach)==1.05f,"alert radii unchanged");
        Check(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.04f,.12f,.10f,1f/60)&&!RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Rabbit,true,.04f,.12f,.10f,1f/60),"existing footfall policy unchanged");
        Footfalls();
        VisualAndCity();
        Console.WriteLine($"PASS wildlife Tick: {checks} actual code assertions, synthetic obstacle directions and flat ground, not rendered Unity.");
    }
}
