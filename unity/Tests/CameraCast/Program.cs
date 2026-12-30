using System;
using SealUnity;
using UnityEngine;

internal static class Program
{
    static int checks;
    static readonly Vector3 Focus=new Vector3(1,2,3),Direction=new Vector3(0,0,1);
    static readonly Transform Hero=new Transform();
    static readonly Collider Child=new Collider(new Transform(new Transform(Hero))),
        Wall=new Collider(new Transform()),Actor=new Collider(new Transform()){Actor=true},
        Interaction=new Collider(new Transform()){Interaction=true},Fade=new Collider(new Transform()){Cutaway=true};
    static readonly RaycastHit[] LegacyBuffer=new RaycastHit[64];
    static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
    static RaycastHit H(Collider c,float d)=>new RaycastHit(c,d);

    // Prior exact FirstPersonHero.ApplyCamera nonalloc loop, with normalized
    // direction and query distance supplied; no fallback when full.
    static float Legacy(RealmTacticalOcclusion cutaway)
    {
        float distance=10;
        int count=Physics.SphereCastNonAlloc(Focus,.22f,Direction,LegacyBuffer,distance,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++){var hit=LegacyBuffer[i];
            if(hit.collider.transform.IsChildOf(Hero)||hit.collider.GetComponentInParent<DemoEnemy>()||hit.collider.GetComponentInParent<DemoInteractable>())continue;
            if(cutaway.Handle(hit.collider))continue;
            distance=Mathf.Min(distance,Mathf.Max(.30f,hit.distance-.12f));
        }
        return distance;
    }
    static float FullOracle(RaycastHit[] scene)
    {
        float distance=10;
        foreach(var hit in scene){
            var c=hit.collider;if(c.transform.IsChildOf(Hero)||c.Actor||c.Interaction||c.Cutaway)continue;
            distance=Math.Min(distance,Math.Max(.30f,hit.distance-.12f));
        }
        return distance;
    }
    static float Resolve(RealmCameraCast cast,RaycastHit[] data,out int full)
    {Physics.Set(data);float r=cast.Resolve(Focus,Direction,10,Hero,new RealmTacticalOcclusion());full=Physics.FullCalls;Check(Physics.NonAllocCalls==1,"one buffered cast");return r;}

    static void Main(string[] args)
    {
        var cast=new RealmCameraCast();
        // 70 legal ignored self hits plus nearest opaque wall. The old
        // arbitrary 64-entry result contains no wall and leaves camera 10m.
        var crowded=new RaycastHit[71];crowded[0]=H(Wall,1.20f);
        for(int i=1;i<crowded.Length;i++)crowded[i]=H(Child,2+i*.09f);
        Physics.Set(crowded);float old=Legacy(new RealmTacticalOcclusion());
        float actual=Resolve(cast,crowded,out int full),expected=FullOracle(crowded);
        Check(old==10&&old>expected,"reproduced existing camera penetration in legal truncated order");
        Check(actual==expected&&full==1&&expected<2,"saturated cast sees formerly omitted opaque wall");
        Console.WriteLine($"Reproduced old distance {old:F2} m vs complete cast {expected:F2} m; corrected solver {actual:F2} m.");
        // Exactly full must also fall back, since the API cannot distinguish
        // a complete 64-hit result from a truncated one.
        Array.Resize(ref crowded,64);Check(Resolve(cast,crowded,out full)==FullOracle(crowded)&&full==1,"exact capacity guarded");
        Array.Resize(ref crowded,63);Check(Resolve(cast,crowded,out full)==FullOracle(crowded)&&full==0,"unsaturated no extra query");
        var ignored=new RaycastHit[80];for(int i=0;i<ignored.Length;i++)ignored[i]=H(Child,(i+1)*.1f);
        Check(Resolve(cast,ignored,out full)==10&&full==1,"full self-only cast keeps distance");
        Check(Resolve(cast,Array.Empty<RaycastHit>(),out full)==10&&full==0,"no stale buffer entries after crowd");
        var normal=new[]{H(Actor,.5f),H(Interaction,.8f),H(Fade,1.1f),H(Child,2),H(Wall,5)};
        Physics.Set(normal);float prior=Legacy(new RealmTacticalOcclusion());
        Check(Resolve(cast,normal,out full)==prior&&full==0,"existing actor/self/cutaway and wall policy unchanged");
        Check(Resolve(cast,new[]{H(Wall,.05f)},out full)==.30f&&full==0,"near-wall lower bound unchanged");
        var random=new Random(582);var colliders=new[]{Wall,Child,Actor,Interaction,Fade};
        for(int i=0;i<12000;i++){
            int n=random.Next(0,100);var hits=new RaycastHit[n];
            for(int j=0;j<n;j++)hits[j]=H(colliders[random.Next(colliders.Length)],(float)random.NextDouble()*9.9f);
            Physics.Set(hits);old=Legacy(new RealmTacticalOcclusion());
            actual=Resolve(cast,hits,out full);
            Check(actual==FullOracle(hits),"complete-hit distance mismatch");
            Check(full==(n>=RealmCameraCast.Capacity?1:0),"fallback only when full");
            if(n<RealmCameraCast.Capacity)Check(actual==old,"normal-path behavior changed");
        }
        // Ordinary frames reuse the same result buffer. No new allocations or
        // extra physics queries, verified on narrow managed doubles only.
        Physics.Set(normal);var cutaway=new RealmTacticalOcclusion();
        for(int i=0;i<5000;i++)cast.Resolve(Focus,Direction,10,Hero,cutaway);
        int startCalls=Physics.FullCalls;long start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<200000;i++)cast.Resolve(Focus,Direction,10,Hero,cutaway);
        long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
        Check(bytes<=1024&&Physics.FullCalls==startCalls,"normal camera path allocated or repeated query");
        Console.WriteLine($"Camera cast: {checks:N0} baseline/fallback/filter/distance/allocation checks passed; 200,000 normal host casts allocated {bytes} B. Native device unmeasured.");
    }
}
