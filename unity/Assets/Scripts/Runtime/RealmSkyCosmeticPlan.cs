using System;
using System.Collections.Generic;
namespace SealUnity {
 // Pure metre-space plan for user-approved B visual style. NO Unity or physics dependency.
 public static class RealmSkyCosmeticPlan {
  public struct P {public readonly float X,Z;public P(float x,float z){X=x;Z=z;}public float Norm=>(float)Math.Sqrt(X*X+Z*Z);}
  public struct Landing {public readonly P Direction;public readonly float Width;public Landing(P p,float width){Direction=p;Width=width;}}
  public sealed class Input {public int id,city;public float radius,footprint;public P entry;public Landing[] landings=new Landing[0];public P[] actors=new P[0];}
  public struct Slot {public readonly int Kind;public readonly P Center;public readonly float Radius;public Slot(int kind,P center,float r){Kind=kind;Center=center;Radius=r;}}
  public sealed class Plan {public int rockVariant;public float inner,outer;public bool[] pathSectors;public Slot[] slots;}
  public const int Sectors=64;public const int Lantern=0,Tree=1,Shrub=2;
  public static float Distance(P a,P b)=>new P(a.X-b.X,a.Z-b.Z).Norm;
  static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
  static P At(float r,float angle)=>new P(r*(float)Math.Cos(angle),r*(float)Math.Sin(angle));
  static float DistSegment(P x,P a,P b){float dx=b.X-a.X,dz=b.Z-a.Z,den=dx*dx+dz*dz;float t=den<1e-6f?0:Math.Max(0,Math.Min(1,((x.X-a.X)*dx+(x.Z-a.Z)*dz)/den));return Distance(x,new P(a.X+t*dx,a.Z+t*dz));}
  static bool NearLanding(Input input,P p,float margin){
   foreach(var l in input.landings){float norm=l.Direction.Norm;if(norm<.9f||norm>1.1f||l.Width<=0)throw new ArgumentException("unit landing direction/width");
    var d=new P(l.Direction.X/norm,l.Direction.Z/norm);
    // reserve physical bridge overlap + 2.4m inward visitor access; use conservative radius.
    var a=new P(d.X*(input.radius-3.5f),d.Z*(input.radius-3.5f));var b=new P(d.X*(input.radius+.6f),d.Z*(input.radius+.6f));
    if(DistSegment(p,a,b)<l.Width*.5f+margin)return true;
   }
   return false;
  }
  static bool NearEntry(Input input,P p,float margin){
   // Source facade is -Z in Unity. Native marker reflection may mirror X,
   // so reserve both signs of entry X. No automatic door/interaction changes.
   foreach(float x in new[]{input.entry.X,-input.entry.X}){
    var a=new P(x,input.entry.Z);var n=a.Norm;if(n<.1f)a=new P(0,-input.footprint);
    var d=new P(a.X/Math.Max(.1f,a.Norm),a.Z/Math.Max(.1f,a.Norm));
    var end=new P(d.X*input.radius,d.Z*input.radius);
    if(DistSegment(p,a,end)<1.0f+margin)return true;
   }
   return false;
  }
  public static bool ClearSlot(Input input,Slot slot,float inner,float outer,IList<Slot> others){
   if(slot.Radius<=0||!Finite(slot.Center.X)||!Finite(slot.Center.Z))return false;
   float r=slot.Center.Norm;
   if(r-slot.Radius<input.footprint+.15f||r+slot.Radius>input.radius-.04f)return false;
   if(NearLanding(input,slot.Center,slot.Radius+.65f)||NearEntry(input,slot.Center,slot.Radius+.50f))return false;
   foreach(var actor in input.actors){if(!Finite(actor.X)||!Finite(actor.Z)||Distance(actor,slot.Center)<slot.Radius+1.0f)return false;}
   // Entire decoration stays outside the ring walkable visual band plus margin.
   if(inner<outer&&r+slot.Radius>inner-.12f&&r-slot.Radius<outer+.10f)return false;
   foreach(var s in others)if(Distance(slot.Center,s.Center)<slot.Radius+s.Radius+.5f)return false;
   return true;
  }
  public static Plan Build(Input x){
   if(x==null||x.id<1||x.id>76||!Finite(x.radius)||!Finite(x.footprint)||x.radius<4||x.footprint<0||!Finite(x.entry.X)||!Finite(x.entry.Z)||x.landings==null||x.actors==null||x.radius-x.footprint<1.6f-.001f)throw new ArgumentException("private QA radius clearance required");
   var plan=new Plan{rockVariant=(x.id*7+x.city*3)%6,inner=Math.Max(x.radius-1.70f,x.footprint+.10f),outer=x.radius-.65f,pathSectors=new bool[Sectors]};
   if(plan.outer-plan.inner<.50f){plan.inner=plan.outer;}
   for(int i=0;i<Sectors;i++){
    var p=At((plan.inner+plan.outer)*.5f,(i+.5f)*2*(float)Math.PI/Sectors);
    // Keep path sections out of bridge/door visual overlap. Floor always physical.
    plan.pathSectors[i]=plan.inner<plan.outer&&!NearLanding(x,p,.30f)&&!NearEntry(x,p,.30f);
    foreach(float r in new[]{plan.inner,plan.outer})foreach(float t in new[]{i,i+1f}){var q=At(r,t*2*(float)Math.PI/Sectors);if(NearLanding(x,q,.25f)||NearEntry(x,q,.25f))plan.pathSectors[i]=false;}
   }
   var slots=new List<Slot>();
   // Lanterns are on the outside strip; trees/shrubs only where actual measured
   // building circumference leaves enough interior room. Narrow islands stay unblocked.
   int maxLamps=2+(x.radius>=12?1:0),maxTrees=x.radius-x.footprint>=3.3f?2:0,maxShrubs=x.radius-x.footprint>=2.6f?2:0;
   int[] kinds={Lantern,Tree,Shrub};int[] maxima={maxLamps,maxTrees,maxShrubs};
   float[] radii={.17f,.80f,.30f};float[] positions={x.radius-.30f,plan.inner-1.0f,plan.inner-.48f};
   for(int k=0;k<kinds.Length;k++){
    int accepted=0;for(int j=0;j<20&&accepted<maxima[k];j++){
     float ang=((j*7+x.id*3)%20)*2*(float)Math.PI/20;
     var s=new Slot(kinds[k],At(positions[k],ang),radii[k]);
     if(ClearSlot(x,s,plan.inner,plan.outer,slots)){slots.Add(s);accepted++;}
    }
   }
   plan.slots=slots.ToArray();return plan;
  }
 }
}
