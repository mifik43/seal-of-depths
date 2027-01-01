using System;
using System.Collections.Generic;
namespace SealUnity.Editor {
 // Pure review only: calls supplied real-physics predicate at points and
 // intermediate edges. Never substitutes this model for native physics.
 public static class RealmSkyStructuralConnectivity {
  public readonly struct P {
   public readonly float X,Z;
   public P(float x,float z){X=x;Z=z;}
   public static float Distance(P a,P b)=> (float)Math.Sqrt((a.X-b.X)*(a.X-b.X)+(a.Z-b.Z)*(a.Z-b.Z));
  }
  public sealed class Grid {
   readonly int count,half;
   readonly float step,radius;
   readonly bool[] free,reach;
   readonly Func<P,bool> clear;
   public int FreeCount{get;private set;}
   public int ReachedCount{get;private set;}
   public int Samples{get;private set;}
   public Grid(float radius,float step,Func<P,bool> clear){
    if(float.IsNaN(radius)||float.IsInfinity(radius)||radius<2||radius>30||step<.2f||step>.6f||clear==null)throw new ArgumentException("grid bounds");
    this.radius=radius;this.step=step;this.clear=clear;
    half=(int)Math.Ceiling(radius/step);count=2*half+1;free=new bool[count*count];reach=new bool[free.Length];
    for(int z=0;z<count;z++)for(int x=0;x<count;x++){
     var p=At(x,z);int i=z*count+x;if(P.Distance(p,new P(0,0))>radius)continue;
     if(Test(p)){free[i]=true;FreeCount++;}
    }
   }
   P At(int x,int z)=>new P((x-half)*step,(z-half)*step);
   P At(int i)=>At(i%count,i/count);
   bool Test(P p){Samples++;return clear(p);}
   bool Segment(P a,P b){
    int n=Math.Max(1,(int)Math.Ceiling(P.Distance(a,b)/(.5f*step)));
    for(int i=1;i<=n;i++){float t=(float)i/n;if(!Test(new P(a.X+(b.X-a.X)*t,a.Z+(b.Z-a.Z)*t)))return false;}
    return true;
   }
   IEnumerable<int> Connectors(P p){
    if(!Test(p))yield break;
    int x0=(int)Math.Round(p.X/step)+half,z0=(int)Math.Round(p.Z/step)+half;
    for(int z=Math.Max(0,z0-2);z<=Math.Min(count-1,z0+2);z++)for(int x=Math.Max(0,x0-2);x<=Math.Min(count-1,x0+2);x++){
     int i=z*count+x;var q=At(i);if(free[i]&&P.Distance(p,q)<=step*1.6f&&Segment(p,q))yield return i;
    }
   }
   public bool Start(P p){
    Array.Clear(reach,0,reach.Length);ReachedCount=0;var queue=new Queue<int>();
    foreach(int i in Connectors(p))if(!reach[i]){reach[i]=true;queue.Enqueue(i);ReachedCount++;}
    while(queue.Count>0){
     int i=queue.Dequeue(),x=i%count,z=i/count;
     Visit(x-1,z);Visit(x+1,z);Visit(x,z-1);Visit(x,z+1);
     void Visit(int nx,int nz){
      if(nx<0||nx>=count||nz<0||nz>=count)return;int n=nz*count+nx;
      if(reach[n]||!free[n]||!Segment(At(i),At(n)))return;
      reach[n]=true;queue.Enqueue(n);ReachedCount++;
     }
    }
    return ReachedCount>0;
   }
   public bool Reachable(P p){foreach(int i in Connectors(p))if(reach[i])return true;return false;}
   // Read-only coordinate snapshots for the separate visual evidence fixture.
   public P[] FreeCoordinates(bool reachedOnly){
    var points=new List<P>();for(int i=0;i<free.Length;i++)if(free[i]&&(!reachedOnly||reach[i]))points.Add(At(i));
    return points.ToArray();
   }
   // The existing grid constructor tested these cells and marked them not free.
   // Return only its in-radius tested points: no new predicate evaluations.
   public P[] BlockedCoordinates(){
    var points=new List<P>();for(int i=0;i<free.Length;i++){
     var p=At(i);if(!free[i]&&P.Distance(p,new P(0,0))<=radius)points.Add(p);
    }
    return points.ToArray();
   }
  }
 }
}

