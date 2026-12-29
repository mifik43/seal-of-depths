// A minimal test double for the Unity APIs used by RealmCombatVisuals.
// This executes production mesh and pool code, not a graphics driver. Native
// smoke in RealmCombatSmoke independently checks actual Unity mesh/components.
using System;
using System.Collections.Generic;
using System.Linq;
using N=System.Numerics;
namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off, On } }
namespace UnityEngine {
    public class Object {public string name;public static implicit operator bool(Object x)=>x!=null;public static void Destroy(Object x){}public static void DestroyImmediate(Object x){}}
    public class Component:Object {public GameObject gameObject;public Transform transform=>gameObject.transform;public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();}
    public class MonoBehaviour:Component{}
    public class GameObject:Object {
        public Transform transform;public bool activeSelf=true;
        readonly List<Component> components=new List<Component>();
        public GameObject(string n){name=n;transform=AddComponent<Transform>();}
        public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);return c;}
        public T GetComponent<T>() where T:Component=>components.OfType<T>().FirstOrDefault();
        public void SetActive(bool active)=>activeSelf=active;
    }
    public class Transform:Component {
        public Vector3 localScale=Vector3.one,position;public Quaternion rotation=Quaternion.identity;
        public readonly List<Transform> Children=new List<Transform>();
        public void SetParent(Transform parent,bool world)=>parent.Children.Add(this);
        public void SetPositionAndRotation(Vector3 p,Quaternion q){position=p;rotation=q;}
    }
    public struct Vector3 {
        public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 one=>new Vector3(1,1,1);public static Vector3 up=>new Vector3(0,1,0);public static Vector3 right=>new Vector3(1,0,0);public static Vector3 forward=>new Vector3(0,0,1);
        public float sqrMagnitude=>x*x+y*y+z*z;public float magnitude=>MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized=>magnitude>1e-8f?this*(1/magnitude):new Vector3(0,0,0);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float f)=>new Vector3(a.x*f,a.y*f,a.z*f);
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*Mathf.Clamp01(t);
        public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
    }
    public struct Quaternion {
        public N.Quaternion q;public Quaternion(N.Quaternion q){this.q=q;}
        public static Quaternion identity=>new Quaternion(N.Quaternion.Identity);
        public static Quaternion operator *(Quaternion a,Quaternion b)=>new Quaternion(a.q*b.q);
        public static Quaternion AngleAxis(float degree,Vector3 axis)=>new Quaternion(N.Quaternion.CreateFromAxisAngle(new N.Vector3(axis.x,axis.y,axis.z),degree*Mathf.Deg2Rad));
        public static Quaternion Euler(float x,float y,float z)=>AngleAxis(y,Vector3.up)*AngleAxis(x,Vector3.right)*AngleAxis(z,Vector3.forward);
        public static Quaternion LookRotation(Vector3 f)=>LookRotation(f,Vector3.up);
        public static Quaternion LookRotation(Vector3 f,Vector3 up){f=f.normalized;var r=Vector3.Cross(up,f).normalized;up=Vector3.Cross(f,r);return new Quaternion(N.Quaternion.CreateFromRotationMatrix(new N.Matrix4x4(r.x,r.y,r.z,0,up.x,up.y,up.z,0,f.x,f.y,f.z,0,0,0,0,1)));}
    }
    public struct Color {public float r,g,b,a;public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}public static Color white=>new Color(1,1,1);}
    public static class Mathf {
        public const float PI=MathF.PI,Deg2Rad=PI/180;
        public static float Max(float a,float b)=>MathF.Max(a,b);public static float Min(float a,float b)=>MathF.Min(a,b);public static float Abs(float x)=>MathF.Abs(x);
        public static float Sin(float x)=>MathF.Sin(x);public static float Cos(float x)=>MathF.Cos(x);public static float Pow(float a,float b)=>MathF.Pow(a,b);
        public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);public static float Clamp01(float x)=>Clamp(x,0,1);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);public static float InverseLerp(float a,float b,float x)=>Clamp01((x-a)/(b-a));
        public static float SmoothStep(float a,float b,float t){t=Clamp01(t);return a+(b-a)*t*t*(3-2*t);}
    }
    public class Mesh:Object {public Vector3[] vertices;public Color[] colors;public int[] triangles;public int vertexCount=>vertices.Length;public void SetVertices(List<Vector3> v)=>vertices=v.ToArray();public void SetColors(List<Color> c)=>colors=c.ToArray();public void SetTriangles(List<int> t,int n)=>triangles=t.ToArray();public void RecalculateBounds(){}}
    public class Shader:Object {public bool isSupported=true;public static int PropertyToID(string x)=>1;}
    public static class Resources {public static T Load<T>(string x)where T:Object,new()=>new T();}
    public class Material:Object {public Material(Shader s){}}
    public class MaterialPropertyBlock {public Color tint;public void SetColor(int id,Color c)=>tint=c;}
    public class MeshFilter:Component {public Mesh sharedMesh;}
    public class MeshRenderer:Component {public bool enabled=true,receiveShadows;public Material sharedMaterial;public Rendering.ShadowCastingMode shadowCastingMode;public Color tint;public void SetPropertyBlock(MaterialPropertyBlock p)=>tint=p.tint;}
    public static class Time{public static float deltaTime;}
    public static class Application{public static bool isPlaying;}
}
