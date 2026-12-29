// Minimal Unity/JNI test double. The production bridge source is compiled with UNITY_ANDROID.
using System;
using System.Collections.Generic;
using System.Reflection;
using SealUnity;

namespace UnityEngine
{
    public class MonoBehaviour { protected static void DontDestroyOnLoad(GameObject o) {} }
    public class GameObject { public GameObject(string name) {} public T AddComponent<T>() where T:new()=>new T(); }
    public enum RuntimeInitializeLoadType { AfterSceneLoad }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType when) {} }
    public class AndroidJavaObject : IDisposable { public void Dispose(){} }
    public class AndroidJavaClass : AndroidJavaObject
    {
        public static readonly List<(string,bool)> Calls=new();
        public AndroidJavaClass(string name) { }
        public T GetStatic<T>(string name) where T:new()=>new T();
        public void CallStatic(string method,params object[] args)=>Calls.Add((method,(bool)args[1]));
    }
    public static class Debug { public static void LogWarning(string message){} }
}
internal static class Program
{
    private static int checks;
    private static void Check(bool test,string name){if(!test)throw new Exception(name);checks++;}
    public static void Main(){
        var type=typeof(RealmMobileUpdater);
        var field=type.GetField("instance",BindingFlags.Static|BindingFlags.NonPublic);
        var startup=type.GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic);
        var pause=type.GetMethod("OnApplicationPause",BindingFlags.Instance|BindingFlags.NonPublic);
        var calls=UnityEngine.AndroidJavaClass.Calls;
        startup.Invoke(null,null);
        Check(calls.Count==1&&calls[0]==("check",false),"startup check");
        RealmMobileUpdater.CheckNow();
        Check(calls.Count==2&&calls[1]==("check",true),"menu manual check");
        pause.Invoke(field.GetValue(null),new object[]{true});
        pause.Invoke(field.GetValue(null),new object[]{false});
        Check(calls.Count==4&&calls[2]==("onPaused",true)&&calls[3]==("onPaused",false),"pause and foreground JNI");
        field.SetValue(null,null);calls.Clear();
        RealmMobileUpdater.CheckNow();startup.Invoke(null,null);
        Check(calls.Count==1&&calls[0]==("check",true),"first menu check does not start duplicate auto request");
        Console.WriteLine("Unity Android updater bridge: "+checks+" checks passed");
    }
}
