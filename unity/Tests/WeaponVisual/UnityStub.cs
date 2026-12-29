// Host-only lifecycle double. Native Unity smoke checks imported FBX meshes.
using System;
using System.Collections.Generic;
using System.Linq;
namespace UnityEngine
{
    public class Object
    {
        internal bool destroyed;
        public static implicit operator bool(Object obj)=>obj!=null&&!obj.destroyed;
        public static bool operator !(Object obj)=>!(bool)obj;
        static readonly List<GameObject> pending=new List<GameObject>();
        public static void Destroy(GameObject o){pending.Add(o);}
        public static void DestroyImmediate(GameObject o){o.destroyed=true;o.transform.parent?.children.Remove(o.transform);}
        public static void EndFrame(){foreach(var o in pending)DestroyImmediate(o);pending.Clear();}
    }
    public static class Application {public static bool isPlaying=true;}
    public struct Vector3 {public Vector3(float x,float y,float z){}public static Vector3 zero=>new Vector3();}
    public struct Quaternion {public static Quaternion identity=>new Quaternion();public static Quaternion Euler(float a,float b,float c)=>new Quaternion();}
    public class Transform:Object
    {
        public GameObject gameObject;
        public Transform parent;
        internal readonly List<Transform> children=new List<Transform>();
        public int childCount=>children.Count;
        public Transform(GameObject o,Transform p){gameObject=o;parent=p;p?.children.Add(this);}
    }
    public class GameObject:Object
    {
        public readonly Transform transform;public string name;public int layer=27;
        public bool activeSelf=true;public Renderer renderer;
        public GameObject(string n,Transform p=null){name=n;transform=new Transform(this,p);}
        public void SetActive(bool a){activeSelf=a;}
        IEnumerable<GameObject> Desc(){yield return this;foreach(var tr in transform.children)foreach(var o in tr.gameObject.Desc())yield return o;}
        public T[] GetComponentsInChildren<T>(bool unused) where T:class
        {
            if(typeof(T)==typeof(Transform))return Desc().Select(o=>o.transform as T).ToArray();
            if(typeof(T)==typeof(Renderer))return Desc().Where(o=>o.renderer!=null).Select(o=>o.renderer as T).ToArray();
            throw new NotImplementedException();
        }
    }
    public class Renderer:Object
    {
        public GameObject gameObject;public Rendering.ShadowCastingMode shadowCastingMode;public bool receiveShadows=true;
        public Renderer(GameObject o){gameObject=o;}
    }
    namespace Rendering{public enum ShadowCastingMode {Off,On,ShadowsOnly}}
}
namespace SealUnity
{
    public class DemoPalette:UnityEngine.Object{}
    public static class RealmForgeArt
    {
        public static UnityEngine.GameObject Build(string key,UnityEngine.Transform parent,UnityEngine.Vector3 position,DemoPalette palette,float scale=1,UnityEngine.Quaternion? rotation=null)
        {
            var o=new UnityEngine.GameObject("Imperial equipment · "+key,parent);
            o.renderer=new UnityEngine.Renderer(o);return o;
        }
        public static void ViewGrip(UnityEngine.Transform root,DemoPalette p){Build("glove",root,UnityEngine.Vector3.zero,p);}
    }
}
