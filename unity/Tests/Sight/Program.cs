using System;
using System.Diagnostics;
using SealUnity;
using UnityEngine;

internal static class Program
{
    static int checks;
    static readonly Vector3 From=new Vector3(1,2,3),To=new Vector3(1,2,13);
    static readonly Transform Source=new Transform(),Target=new Transform(),Wall=new Transform();
    static readonly Collider SourceChild=new Collider(new Transform(new Transform(Source))),
        TargetChild=new Collider(new Transform(Target)),WallCollider=new Collider(Wall),TargetRoot=new Collider(Target);
    static void Check(bool yes,string message){checks++;if(!yes)throw new Exception(message);}
    static bool Original(Vector3 from,Vector3 to,Transform source,Transform target)
    {
        var diff=to-from;
        var hits=Physics.RaycastAll(from,diff.normalized,diff.magnitude,~0,QueryTriggerInteraction.Ignore);
        Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        foreach(var h in hits){
            var t=h.collider.transform;
            if(t.IsChildOf(source))continue;
            if(t.IsChildOf(target))return true;
            return false;
        }
        return true;
    }
    static RaycastHit H(Collider c,float d)=>new RaycastHit(c,d);
    static void Compare(RealmSightQuery query,RaycastHit[] data,bool? fallback=null)
    {
        Physics.Set(data);bool expected=Original(From,To,Source,Target);
        Physics.Set(data);bool actual=query.Clear(From,To,Source,Target);
        Check(actual==expected,"legacy visibility result changed");
        Check(Physics.BufferedCalls==1,"one buffered query");
        if(fallback.HasValue)Check(Physics.FullCalls==(fallback.Value?1:0),"expected exact legacy fallback");
    }
    static void Main()
    {
        var query=new RealmSightQuery();
        Compare(query,Array.Empty<RaycastHit>(),false);
        Compare(query,new[]{H(SourceChild,.1f),H(SourceChild,.2f)},false);
        Compare(query,new[]{H(TargetChild,1),H(SourceChild,.5f),H(WallCollider,5)},false);
        Compare(query,new[]{H(TargetRoot,5),H(SourceChild,.5f),H(WallCollider,1)},false);
        Compare(query,new[]{H(WallCollider,1),H(TargetRoot,1)},true);
        Compare(query,new[]{H(TargetRoot,1),H(WallCollider,1)},true);
        Compare(query,new[]{H(WallCollider,4),H(TargetRoot,4),H(TargetChild,1)},false);
        Compare(query,new[]{H(SourceChild,1),H(TargetRoot,1)},false);
        Compare(query,new[]{H(SourceChild,2),H(SourceChild,2),H(TargetRoot,3)},false);
        var crowded=new RealmSightQuery(3);
        Compare(crowded,new[]{H(WallCollider,.2f),H(TargetRoot,6),H(SourceChild,.1f)},true);
        Compare(crowded,new[]{H(WallCollider,.2f),H(SourceChild,1),H(SourceChild,2),H(SourceChild,3),H(TargetRoot,6)},true);
        Compare(crowded,new[]{H(TargetRoot,.2f),H(SourceChild,1),H(SourceChild,2),H(SourceChild,3),H(WallCollider,6)},true);
        Compare(query,new[]{H(TargetRoot,1)},false); // stale/crowded buffer entries must not leak
        var random=new Random(731);var colliders=new[]{SourceChild,TargetChild,WallCollider,TargetRoot};
        for(int i=0;i<18000;i++){
            int n=random.Next(0,50);var data=new RaycastHit[n];
            for(int j=0;j<n;j++){
                float d=i%2==0?random.Next(1,12)*.5f:(float)random.NextDouble()*9;
                data[j]=H(colliders[random.Next(colliders.Length)],d);
            }
            float lowest=float.PositiveInfinity;int nearestCount=0;
            foreach(var hit in data)if(!hit.collider.transform.IsChildOf(Source)){
                if(hit.distance<lowest){lowest=hit.distance;nearestCount=1;}
                else if(hit.distance==lowest)nearestCount++;
            }
            Compare(query,data,n>=RealmSightQuery.DefaultCapacity||nearestCount>1);
        }
        // Allocation measurement on the common unsaturated, untied path,
        // under the same deterministic query double. No Unity FPS claim.
        var normal=new[]{H(SourceChild,.2f),H(WallCollider,8),H(TargetRoot,5),H(TargetChild,3),H(SourceChild,.9f),H(WallCollider,9)};
        Physics.Set(normal);
        for(int i=0;i<3000;i++){Original(From,To,Source,Target);query.Clear(From,To,Source,Target);}
        const int Iterations=200000;
        var watch=new Stopwatch();long start=GC.GetAllocatedBytesForCurrentThread();watch.Start();
        int a=0,b=0;
        for(int i=0;i<Iterations;i++)if(Original(From,To,Source,Target))a++;
        watch.Stop();long before=GC.GetAllocatedBytesForCurrentThread()-start;long oldTicks=watch.ElapsedTicks;
        watch.Restart();start=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<Iterations;i++)if(query.Clear(From,To,Source,Target))b++;
        watch.Stop();long after=GC.GetAllocatedBytesForCurrentThread()-start;long newTicks=watch.ElapsedTicks;
        Check(a==b&&a==Iterations,"measured query results differ");
        Check(before>=Iterations*24L&&after<=1024,"managed result-array allocation did not disappear");
        Console.WriteLine($"LOS host: {checks} exact result/parameter/fallback/allocation checks passed.");
        Console.WriteLine($"Managed allocation over {Iterations:N0} synthetic unsaturated queries: legacy {before:N0} B, buffered {after:N0} B; measured host ticks {oldTicks:N0} → {newTicks:N0} (Unity physics/device FPS not measured).");
    }
}
