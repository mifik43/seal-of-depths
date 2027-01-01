using System;
using System.Collections.Generic;
using UnityEngine;
namespace SealUnity {
 public static class RealmSkyGameplayPlan {
  public readonly struct Anchor {public readonly string Id;public readonly int Node;public readonly float X,Z;public Anchor(string id,int node,float x,float z){Id=id;Node=node;X=x;Z=z;}}
  internal static readonly Anchor[] Anchors={
   new Anchor("temple",5,1.124f,12.851f),
   new Anchor("dungeon",24,0.689f,7.870f),
   new Anchor("region",4,0.702f,8.029f),
   new Anchor("crossroads",9,1.037f,11.855f),
   new Anchor("harbour",9,-11.719f,2.066f),
   new Anchor("auction",12,-9.750f,1.719f),
   new Anchor("wing1",13,0.863f,9.862f),
   new Anchor("wing2",14,0.689f,7.870f),
   new Anchor("wing3",15,0.689f,7.870f),
   new Anchor("capital0",6,0.702f,8.029f),
   new Anchor("capital2",7,0.689f,7.870f),
   new Anchor("capital3",8,0.698f,7.980f),
   new Anchor("town2",10,0.950f,10.859f),
   new Anchor("town3",10,-2.821f,-10.529f),
   new Anchor("amber_caravan",21,0.689f,7.870f),
   new Anchor("pearl_caravan",23,0.689f,7.870f),
   new Anchor("wind_region",50,5.074f,-1.847f),
   new Anchor("wind_next",49,6.900f,0.000f),
   new Anchor("wind_cap",58,0.514f,5.878f),
   new Anchor("cloud_region",68,-4.677f,2.700f),
   new Anchor("cloud_next",69,-4.677f,2.700f),
   new Anchor("cloud_cap",75,0.514f,5.878f),
   new Anchor("wind_resource0",44,0.556f,6.356f),
   new Anchor("wind_resource1",45,0.539f,6.166f),
   new Anchor("wind_resource2",51,-4.677f,2.700f),
   new Anchor("wind_resource3",52,2.565f,5.501f),
   new Anchor("wind_resource4",54,0.471f,5.379f),
   new Anchor("wind_resource5",55,6.900f,0.000f),
   new Anchor("cloud_resource0",60,0.601f,6.874f),
   new Anchor("cloud_resource1",61,-3.097f,-4.423f),
   new Anchor("cloud_resource2",70,0.471f,5.379f),
   new Anchor("cloud_resource3",71,2.282f,4.894f),
   new Anchor("cloud_resource4",72,5.074f,-1.847f),
   new Anchor("cloud_resource5",74,0.601f,6.874f),
  };
  public static IEnumerable<Anchor> ReviewAnchors {get{foreach(var p in Anchors)yield return p;}}
  internal static RealmSkyCosmeticPlan.P[] Reserves(int node){var a=new List<RealmSkyCosmeticPlan.P>();foreach(var p in Anchors)if(p.Node==node)a.Add(new RealmSkyCosmeticPlan.P(p.X,p.Z));return a.ToArray();}
  internal static Transform Island(Transform city,int node){
   Transform found=null;foreach(var t in city.GetComponentsInChildren<Transform>(true))if(t.name.StartsWith("Sky island "+node+" ",StringComparison.Ordinal)){if(found)throw new InvalidOperationException("Duplicate site "+node);found=t;}
   if(!found)throw new InvalidOperationException("Missing site "+node);return found;
  }
  internal static Transform Place(Transform city,string id,out Vector3 at){foreach(var p in Anchors)if(p.Id==id){at=new Vector3(p.X,0,p.Z);return Island(city,p.Node);}throw new InvalidOperationException("Missing gameplay anchor "+id);}
 }
}
