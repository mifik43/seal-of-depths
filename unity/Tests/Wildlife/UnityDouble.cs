// A deterministic flat-ground/blocked-heading Unity API test double. Tests
// link and execute RealmLocalWildlife.Tick itself, not a copied AI algorithm.
// This does not claim to emulate Unity's real physics or rendering pipeline.
using System;
using System.Collections.Generic;
using System.Linq;
using N=System.Numerics;
namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off, On } }
namespace UnityEngine {
    public class Object {public string name;public static implicit operator bool(Object x)=>x!=null;public static void Destroy(Object x){} }
    public class Component:Object {public GameObject gameObject;public Transform transform=>gameObject.transform;public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();}
    public class MonoBehaviour:Component{}
    public class GameObject:Object {
        public Transform transform;public bool activeSelf=true;
        readonly List<Component> components=new List<Component>();
        public GameObject(string n){name=n;transform=AddComponent<Transform>();}
        public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);return c;}
        public T GetComponent<T>() where T:Component=>components.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>() where T:Component=>components.OfType<T>().Concat(transform.Children.SelectMany(c=>c.gameObject.GetComponentsInChildren<T>())).ToArray();
        public void SetActive(bool active)=>activeSelf=active;
    }
    public class Transform:Component {
        public Vector3 localScale=Vector3.one,position,localPosition;public Quaternion rotation=Quaternion.identity,localRotation=Quaternion.identity;
        public Transform Parent;public readonly List<Transform> Children=new List<Transform>();
        public void SetParent(Transform parent,bool world){Parent=parent;if(parent!=null)parent.Children.Add(this);}
        public bool IsChildOf(Transform target){for(var t=this;t!=null;t=t.Parent)if(t==target)return true;return false;}
    }
    public struct Vector2 {public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}}
    public struct Vector3 {
        public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 zero=>new Vector3(0,0,0);public static Vector3 one=>new Vector3(1,1,1);public static Vector3 up=>new Vector3(0,1,0);public static Vector3 right=>new Vector3(1,0,0);public static Vector3 forward=>new Vector3(0,0,1);public static Vector3 down=>new Vector3(0,-1,0);
        public float sqrMagnitude=>x*x+y*y+z*z;public float magnitude=>MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized=>magnitude>1e-8f?this*(1/magnitude):zero;
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float f)=>new Vector3(a.x*f,a.y*f,a.z*f);
        public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
        public static Vector3 MoveTowards(Vector3 a,Vector3 b,float distance){var d=b-a;return d.magnitude<=distance?b:a+d.normalized*distance;}
    }
    public struct Quaternion {
        readonly N.Quaternion q;public Quaternion(N.Quaternion q){this.q=q;}
        public static Quaternion identity=>new Quaternion(N.Quaternion.Identity);
        public static Quaternion operator *(Quaternion a,Quaternion b)=>new Quaternion(a.q*b.q);
        public static Vector3 operator *(Quaternion a,Vector3 b){var v=N.Vector3.Transform(new N.Vector3(b.x,b.y,b.z),a.q);return new Vector3(v.X,v.Y,v.Z);}
        public static Quaternion AngleAxis(float degree,Vector3 axis)=>new Quaternion(N.Quaternion.CreateFromAxisAngle(new N.Vector3(axis.x,axis.y,axis.z),degree*Mathf.Deg2Rad));
        public static Quaternion Euler(float x,float y,float z)=>AngleAxis(y,Vector3.up)*AngleAxis(x,Vector3.right)*AngleAxis(z,Vector3.forward);
        public static Quaternion Euler(Vector3 e)=>Euler(e.x,e.y,e.z);
        public static Quaternion RotateTowards(Quaternion a,Quaternion b,float max){float dot=Math.Clamp(Math.Abs(N.Quaternion.Dot(a.q,b.q)),0,1),angle=2*MathF.Acos(dot)*Mathf.Rad2Deg;return angle<1e-5f?b:new Quaternion(N.Quaternion.Slerp(a.q,b.q,Math.Clamp(max/angle,0,1)));}
    }
    public static class Mathf {
        public const float PI=MathF.PI,Deg2Rad=PI/180,Rad2Deg=180/PI;
        public static float Max(float a,float b)=>MathF.Max(a,b);public static float Min(float a,float b)=>MathF.Min(a,b);public static float Abs(float x)=>MathF.Abs(x);
        public static float Sin(float x)=>MathF.Sin(x);public static float Cos(float x)=>MathF.Cos(x);public static float Atan2(float a,float b)=>MathF.Atan2(a,b);
        public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);public static float Lerp(float a,float b,float t)=>a+(b-a)*Math.Clamp(t,0,1);
    }
    public class Mesh:Object{public Vector3[] vertices=Array.Empty<Vector3>();public int[] triangles=Array.Empty<int>();public Vector2[] uv=Array.Empty<Vector2>();}
    public class MeshFilter:Component{public Mesh sharedMesh;}
    public struct Color{public float r,g,b,a;public Color(float R,float G,float B,float A=1){r=R;g=G;b=B;a=A;}}
    public class Material:Object{public Material(){}public Material(Material m){}public void SetColor(string k,Color c){}public void SetFloat(string k,float v){}}
    public class Renderer:Component{public Rendering.ShadowCastingMode shadowCastingMode;}
    public class Collider:Component{}
    public class CharacterController:Collider{public bool isGrounded=true;}
    public struct RaycastHit {public Collider collider;public Vector3 normal,point;public float distance;}
    public enum QueryTriggerInteraction{ Ignore }
    public static class Physics {
        static readonly Collider floor=new GameObject("fixture floor").AddComponent<Collider>(),wall=new GameObject("fixture obstruction").AddComponent<Collider>();
        public static Func<Vector3,bool> AllowsDirection;public static int GroundQueries,SphereQueries;
        public static int RaycastNonAlloc(Vector3 origin,Vector3 direction,RaycastHit[] hits,float distance,int mask,QueryTriggerInteraction trigger){GroundQueries++;if(origin.y<0||origin.y>distance)return 0;hits[0]=new RaycastHit{collider=floor,normal=Vector3.up,point=new Vector3(origin.x,0,origin.z),distance=origin.y};return 1;}
        public static int SphereCastNonAlloc(Vector3 origin,float size,Vector3 direction,RaycastHit[] hits,float distance,int mask,QueryTriggerInteraction trigger){SphereQueries++;if(AllowsDirection==null||AllowsDirection(direction))return 0;hits[0]=new RaycastHit{collider=wall,normal=Vector3.right,point=origin,distance=0};return 1;}
        public static int OverlapSphereNonAlloc(Vector3 p,float size,Collider[] items,int mask,QueryTriggerInteraction trigger)=>0;
        public static bool CheckSphere(Vector3 p,float size,int mask,QueryTriggerInteraction trigger)=>false;
    }
    public static class Time{public static float time,deltaTime;}
}
namespace SealUnity {
    using UnityEngine;
    public sealed class FirstPersonHero:MonoBehaviour{public CharacterController Body;}
    public sealed class DemoBootstrap:MonoBehaviour{public FirstPersonHero Hero;public bool CreationOpen,InWater;public DemoArea Area;}
    public sealed class DemoPalette{public Material dark=new Material(),leather=new Material(),bark=new Material(),ivory=new Material();}
    public static class RealmEnvironmentArt{public static int Quality=2;}
    public static class Geometry {
        public static GameObject Group(string name,Transform parent,Vector3 at){var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=at;return g;}
        public static GameObject MeshObject(string name,Transform parent,Vector3 at,Mesh m,Material mat){var g=Group(name,parent,at);g.AddComponent<Renderer>();g.AddComponent<MeshFilter>().sharedMesh=m;return g;}
        public static GameObject Ball(string name,Transform parent,Vector3 at,Vector3 size,Material mat){var g=Group(name,parent,at);g.AddComponent<Renderer>();return g;}
        public static Mesh Make(string name,List<Vector3> v,List<Vector2> uv,List<int> t)=>new Mesh{name=name,vertices=v.ToArray(),uv=uv.ToArray(),triangles=t.ToArray()};
    }
}
