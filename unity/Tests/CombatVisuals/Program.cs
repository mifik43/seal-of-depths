using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using UnityEngine;
using SealUnity;
class Program {
    static int checks;
    static void Check(bool good,string message){checks++;if(!good)throw new Exception(message);}
    static bool Near(float a,float b,float eps=.0001f)=>MathF.Abs(a-b)<eps;
    static bool Near(Vector3 a,Vector3 b)=>Vector3.Distance(a,b)<.0001f;
    static bool Finite(Vector3 v)=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z);
    static IEnumerable<GameObject> Parts(GameObject host)=>host.transform.Children.Select(c=>c.gameObject);
    static Mesh MeshOf(GameObject g)=>g.GetComponent<MeshFilter>().sharedMesh;
    static MeshRenderer Render(GameObject g)=>g.GetComponent<MeshRenderer>();
    static int Active(GameObject host)=>Parts(host).Count(g=>g.activeSelf);
    static object Serialize(Mesh mesh)=>new { name=mesh.name, vertices=mesh.vertices.Select(v=>new[]{v.x,v.y,v.z}),colors=mesh.colors.Select(v=>new[]{v.r,v.g,v.b,v.a}),triangles=mesh.triangles };
    static void Main(string[] args){
        var all=new[]{RealmCombatVisuals.Ribbon(false),RealmCombatVisuals.Ribbon(true),RealmCombatVisuals.SparkBurst(),RealmCombatVisuals.Projectile(false),RealmCombatVisuals.Projectile(true)};
        foreach(var m in all){Check(m.vertexCount>=60&&m.vertexCount<=120&&m.triangles.Length<=480,"mesh budget");Check(m.colors.Length==m.vertexCount,"vertex colors");Check(m.triangles.Length%3==0,"triangle list");
            foreach(var v in m.vertices)Check(Finite(v)&&v.sqrMagnitude<4,"finite bounded vertices");
            foreach(var i in m.triangles)Check(i>=0&&i<m.vertexCount,"index in mesh");
            foreach(var c in m.colors)Check(c.a>=0&&c.a<=1,"alpha valid");
            Check(m.colors.Any(c=>c.a==0)&&m.colors.Any(c=>c.a>.9f),"faded and opaque core");}
        foreach(var m in all.Skip(3)){Check(m.vertices.All(v=>v.z<=0)&&m.vertices.Any(v=>v.z==0)&&m.vertices.Min(v=>v.z)<-.5f,"exact tip at impact origin");Check(m.vertices.Any(v=>v.x>.08f)&&m.vertices.Any(v=>v.y>.08f),"cross strips provide depth");}
        Check(all[4].vertices.Any(v=>MathF.Abs(v.x)>.03f&&MathF.Abs(v.y)>.03f),"rune streamers wrap the 3D core");
        Check(all[3].vertexCount!=all[4].vertexCount&&all[3].vertices.Min(v=>v.z)>all[4].vertices.Min(v=>v.z),"distinct short fletched arrow and long rune shape");
        var kinds=Enum.GetValues<DamageKind>();Check(kinds.Select(k=>RealmCombatVisuals.Element(k)).Distinct().Count()==kinds.Length,"six element colors");
        Check(RealmCombatVisuals.SwipeRoll(RealmWeaponLook.Key(RealmClass.Archer,"sword"))==-12&&RealmCombatVisuals.SwipeRoll(RealmWeaponLook.Key(RealmClass.Warrior,"staff"))==-43&&RealmCombatVisuals.SwipeRoll(RealmWeaponLook.Key(RealmClass.Tank,null))==-68,"actual equipped weapon changes melee presentation");
        foreach(bool magic in new[]{false,true})foreach(bool critical in new[]{false,true})foreach(var element in kinds)foreach(float d in new[]{.02f,.25f,1f,4f,9f,12f}){
            var host=new GameObject("fx");var fx=RealmCombatVisuals.For(host.transform);Check(fx==RealmCombatVisuals.For(host.transform),"same component reused");
            var hero=new Vector3(3,1.05f,-5);var start=hero+new Vector3(0,.45f,.45f);var target=start+new Vector3(d*.8f,d*.1f,d*.5f);
            fx.Strike(hero,start,target,element,true,magic,critical,"bow",true);
            var list=Parts(host).ToArray();Check(list.Length==(critical?3:2),"single flight and impact; optional critical ring");
            var flight=list[0];var impact=list[1];Check(MeshOf(flight).name==(magic?"Elemental rune bolt":"Forged arrow ink"),"correct projectile silhouette");Check(Render(flight).enabled&&!Render(impact).enabled,"impact hidden before arrival");
            Check(Near(flight.transform.position,start)&&Near(impact.transform.position,target),"initial exact endpoints");
            float t=RealmCombatVisuals.FlightTime(Vector3.Distance(start,target),magic);Check(t>=.12f&&t<=.26f,"bounded flight duration");
            fx.Advance(t*.5f);Check(Near(flight.transform.position,Vector3.Lerp(start,target,.5f)),"real mesh half flight" );Check(!Render(impact).enabled,"no premature impact");
            var colour=RealmCombatVisuals.Element(element);var tint=Render(flight).tint;Check(Near(tint.r,colour.r)&&Near(tint.g,colour.g)&&Near(tint.b,colour.b)&&tint.a>0,"actual element on traveling mesh");
            Check(Render(flight).sharedMaterial==Render(impact).sharedMaterial,"one shared material");
            fx.Advance(t*.5f+.001f);Check(!flight.activeSelf&&impact.activeSelf&&Render(impact).enabled,"arrival exactly before impact");Check(Near(impact.transform.position,target),"same endpoint");
            fx.Advance(1);Check(Active(host)==0,"all expire");
        }
        foreach(var weapon in new[]{"saber","hammer","staff"}){
            var host=new GameObject("melee");var fx=RealmCombatVisuals.For(host.transform);var hero=new Vector3(0,1,0);var target=hero+Vector3.forward*2;
            fx.Strike(hero,hero,target,DamageKind.Heavy,false,false,false,weapon,true);var nodes=Parts(host).ToArray();
            Check(nodes.Length==(weapon=="hammer"?3:2),"only hammer extra ring");Check(MeshOf(nodes[0]).name=="Tapered sabre ink","shared sweep geometry");
            Check(nodes[0].transform.rotation.q.Z<0,"attack sweeps tipped");fx.Advance(.05f);Check(!Render(nodes[1]).enabled,"melee impact delayed");fx.Advance(.03f);Check(Render(nodes[1]).enabled,"melee impact revealed");fx.Clear();Check(Active(host)==0,"clear all on area change");
        }
        {var host=new GameObject("cap");var fx=RealmCombatVisuals.For(host.transform);var start=Vector3.up;var target=start+Vector3.forward*8;
            fx.Strike(start,start,start,DamageKind.Fire,true,true,false,"staff",true);Check(Parts(host).Count()==1&&Render(Parts(host).First()).enabled,"zero length no invalid orientation, instant cosmetic impact");fx.Clear();
            fx.Strike(start,start,target,DamageKind.Physical,true,false,false,"bow",false);Check(Active(host)==1,"no fake impact when damage zero");fx.Clear();
            for(int i=0;i<1000;i++)fx.Strike(start,start,target,DamageKind.Fire,true,true,true,"staff",true);
            Check(Parts(host).Count()==RealmCombatVisuals.Capacity,"bounded even 1000 concurrent cosmetic effects");Check(Parts(host).Select(MeshOf).Distinct().Count()<=3&&Parts(host).Select(x=>Render(x).sharedMaterial).Distinct().Count()==1,"mesh and material reuse");
            fx.Advance(float.NaN);fx.Advance(float.PositiveInfinity);fx.Advance(-1);Check(Active(host)==RealmCombatVisuals.Capacity,"invalid tick ignored");fx.Advance(3);Check(Active(host)==0,"all expire despite overloaded pool");
            fx.Heal(start);var heal=Parts(host).Single(x=>x.activeSelf);Check(MeshOf(heal).name=="Ground healing halo"&&Near(heal.transform.position,start+Vector3.up*.045f),"heal retained");fx.Advance(2);Check(Active(host)==0,"heal expires");
        }
        if(args.Length>0)File.WriteAllText(args[0],JsonSerializer.Serialize(all.Select(Serialize)));
        Console.WriteLine($"Combat presentation: {checks}/{checks} host checks passed (actual RealmCombatVisuals geometry, timing, pool; Unity API test double).");
    }
}
