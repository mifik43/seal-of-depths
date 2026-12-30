using System;
using UnityEngine.Rendering;

namespace UnityEngine
{
    // Narrow managed doubles: real production state machine, recorded native
    // API calls. Unity rendering/collision is checked by native editor CI.
    public class Object
    {
        public bool Alive=true;
        public string name;
        public static implicit operator bool(Object obj)=>obj!=null&&obj.Alive;
        public static void Destroy(Object obj){if(obj!=null)obj.Alive=false;}
        public static void DestroyImmediate(Object obj)=>Destroy(obj);
    }
    public sealed class GameObject:Object
    {
        public bool activeInHierarchy=true;
        public readonly Transform transform;
        public Renderer renderer;
        public LODGroup lod;
        public object actor;
        public GameObject(string name){this.name=name;transform=new Transform(this);}
    }
    public sealed class Transform:Object
    {
        public readonly GameObject gameObject;
        public Transform parent;
        public Transform(GameObject node){gameObject=node;name=node.name;}
        public T GetComponent<T>() where T:class=>gameObject.lod as T??gameObject.renderer as T;
        public bool IsChildOf(Transform ancestor){for(var t=this;t!=null;t=t.parent)if(t==ancestor)return true;return false;}
        public T[] GetComponentsInChildren<T>(bool inactive) where T:class
            =>gameObject.renderer is T r?new[]{r}:Array.Empty<T>();
    }
    public struct LOD{public Renderer[] renderers;public LOD(Renderer[] r){renderers=r;}}
    public sealed class LODGroup:Object{readonly LOD[] lods;public LODGroup(LOD[] l){lods=l;}public LOD[] GetLODs()=>lods;}
    public class Component:Object
    {
        public readonly GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public Component(GameObject node){gameObject=node;name=node.name;}
        public T GetComponent<T>() where T:class=>gameObject.renderer as T;
        public T GetComponentInParent<T>() where T:class
        {
            for(var t=transform;t!=null;t=t.parent)if(t.gameObject.actor is T found)return found;
            return null;
        }
        public T[] GetComponentsInChildren<T>(bool inactive) where T:class=>transform.GetComponentsInChildren<T>(inactive);
    }
    public struct Vector3 {public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}}
    public struct Bounds
    {
        public Vector3 size;
        public Bounds(Vector3 size){this.size=size;}
        public void Encapsulate(Bounds other){size=new Vector3(Math.Max(size.x,other.size.x),Math.Max(size.y,other.size.y),Math.Max(size.z,other.size.z));}
    }
    public sealed class Collider:Component
    {
        public Bounds bounds=new Bounds(new Vector3(.5f,3,7));
        public bool enabled=true;
        public Collider(GameObject node):base(node){}
    }
    public sealed class Renderer:Component
    {
        public Bounds bounds=new Bounds(new Vector3(.5f,3,7));
        public bool forceRenderingOff,enabled=true;
        Material[] materials;
        public Renderer(GameObject node,Material[] materials):base(node){this.materials=(Material[])materials.Clone();node.renderer=this;}
        public Material[] sharedMaterials {get=>(Material[])materials.Clone();set=>materials=(Material[])value.Clone();}
        public Material At(int i)=>materials[i]; // test-only, no allocation in hot measurement
    }
    public struct Color
    {
        public float r,g,b,a;
        public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}
        public bool Exactly(Color c)=>r==c.r&&g==c.g&&b==c.b&&a==c.a;
    }
    public sealed class Material:Object
    {
        public static long SetColorCalls;
        public bool Supported=true;
        public int renderQueue;
        Color baseColor;
        public Material(string name,Color color,bool supported=true){this.name=name;baseColor=color;Supported=supported;}
        public Material(Material source){name=source.name;baseColor=source.baseColor;Supported=source.Supported;}
        public bool HasProperty(string name)=>Supported;
        public Color GetColor(string name)=>baseColor;
        public void SetColor(string name,Color value)
        {if(name!="_BaseColor")throw new Exception("Unexpected color parameter");SetColorCalls++;baseColor=value;}
        public void SetFloat(string name,float value){}
        public void SetOverrideTag(string name,string value){}
        public void EnableKeyword(string text){} public void DisableKeyword(string text){}
        public void SetShaderPassEnabled(string name,bool value){}
    }
    public static class Mathf
    {
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static float MoveTowards(float current,float target,float maxDelta)
            =>Math.Abs(target-current)<=maxDelta?target:current+Math.Sign(target-current)*maxDelta;
    }
    public static class Application {public static bool isPlaying=true;}
}
namespace UnityEngine.Rendering
{
    public enum RenderQueue { Transparent=3000 }
    public enum BlendMode { One=1,SrcAlpha=5,OneMinusSrcAlpha=10 }
}
namespace SealUnity { public sealed class DemoEnemy:UnityEngine.Object{} public sealed class DemoInteractable:UnityEngine.Object{} }
