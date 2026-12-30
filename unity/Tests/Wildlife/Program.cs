using System;
using System.Reflection;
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
        public Fixture(RealmLocalWildlife.Species species=RealmLocalWildlife.Species.Rabbit)
        {
            Time.time=0;Time.deltaTime=1f/60;Physics.AllowsDirection=null;
            var parent=new GameObject("fixture world");Game=new GameObject("fixture game").AddComponent<DemoBootstrap>();surface=species==RealmLocalWildlife.Species.Rabbit;Game.Area=surface?DemoArea.Forest:DemoArea.UndergroundDungeon;
            Game.Hero=new GameObject("fixture hero").AddComponent<FirstPersonHero>();Game.Hero.Body=Game.Hero.gameObject.AddComponent<CharacterController>();
            Wildlife=new RealmLocalWildlife(Game,new DemoPalette(),parent.transform);Wildlife.Tick(surface,false,false);
            var pool=(Array)typeof(RealmLocalWildlife).GetField("pool",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(Wildlife);
            creature=pool.GetValue((int)species,0);Check(creature!=null,"habitat spawned actual "+species);
            actualField=creature.GetType().GetField("actual");visual=((GameObject)creature.GetType().GetField("obj").GetValue(creature)).transform;
            // Settle interpolation to its real confirmed spawn; the fixture
            // changes only the test hero and obstacle, not rabbit AI state.
            visual.position=Actual;Game.Hero.transform.position=Actual-Vector3.forward*(surface?2:.8f);
        }
        public Vector3 Step(Func<Vector3,bool> clear)
        {
            Physics.AllowsDirection=clear;Time.time+=.10f;Physics.GroundQueries=Physics.SphereQueries=0;Wildlife.Tick(surface,false,false);return Actual;
        }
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
        Check(RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Roach,true,.04f,.12f,.10f)&&!RealmLocalWildlife.Crushable(RealmLocalWildlife.Species.Rabbit,true,.04f,.12f,.10f),"existing footfall policy unchanged");
        Console.WriteLine($"PASS wildlife Tick: {checks} actual code assertions, synthetic obstacle directions and flat ground, not rendered Unity.");
    }
}
