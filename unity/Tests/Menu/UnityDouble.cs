// Narrow local Unity API doubles. Tests execute the actual menu, view,
// layout and tap map while the gameplay/save/update services are isolated.
using System;
using System.Collections.Generic;
namespace UnityEngine
{
    public struct Vector2{public float x,y;public Vector2(float X,float Y){x=X;y=Y;}
      public static Vector2 zero=>new(0,0);public static Vector2 up=>new(0,1);public static Vector2 down=>new(0,-1);public static Vector2 left=>new(-1,0);public static Vector2 right=>new(1,0);
      public float magnitude=>MathF.Sqrt(x*x+y*y);public Vector2 normalized=>magnitude>0?this/magnitude:zero;
      public static Vector2 operator+(Vector2 a,Vector2 b)=>new(a.x+b.x,a.y+b.y);public static Vector2 operator-(Vector2 a,Vector2 b)=>new(a.x-b.x,a.y-b.y);public static Vector2 operator*(Vector2 a,float b)=>new(a.x*b,a.y*b);public static Vector2 operator/(Vector2 a,float b)=>new(a.x/b,a.y/b);public static float Distance(Vector2 a,Vector2 b)=>(a-b).magnitude;
      public static bool operator==(Vector2 a,Vector2 b)=>Distance(a,b)<.00001f;public static bool operator!=(Vector2 a,Vector2 b)=>!(a==b);public override bool Equals(object o)=>o is Vector2 v&&v==this;public override int GetHashCode()=>HashCode.Combine(x,y);}
    public struct Vector3{public float x,y,z;public Vector3(float X,float Y,float Z){x=X;y=Y;z=Z;}}
    public struct Quaternion{public static Quaternion identity=>default;}
    public struct Matrix4x4{public static Matrix4x4 TRS(Vector3 a,Quaternion b,Vector3 c)=>default;public static Matrix4x4 operator*(Matrix4x4 a,Matrix4x4 b)=>default;}
    public struct Rect{public float x,y,width,height;public Rect(float X,float Y,float W,float H){x=X;y=Y;width=W;height=H;}public float xMin=>x;public float yMin=>y;public float xMax=>x+width;public float yMax=>y+height;public Vector2 center=>new Vector2(x+width/2,y+height/2);public Vector2 min=>new(xMin,yMin);public Vector2 max=>new(xMax,yMax);public bool Overlaps(Rect r)=>x<r.xMax&&r.x<xMax&&y<r.yMax&&r.y<yMax;public override string ToString()=>$"{x},{y},{width},{height}";public bool Contains(Vector2 v)=>v.x>=x&&v.x<xMax&&v.y>=y&&v.y<yMax;}
    public struct Color{public float r,g,b,a;public Color(float R,float G,float B,float A=1){r=R;g=G;b=B;a=A;}public static Color white=>new Color(1,1,1);}
    public static class Mathf{public static float Max(float a,float b)=>Math.Max(a,b);public static int Max(int a,int b)=>Math.Max(a,b);public static float Min(float a,float b)=>Math.Min(a,b);public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);public static float Sqrt(float x)=>MathF.Sqrt(x);public static float Abs(float x)=>MathF.Abs(x);public static float Clamp01(float v)=>Math.Clamp(v,0,1);public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);public static int CeilToInt(float v)=>(int)Math.Ceiling(v);public static int FloorToInt(float v)=>(int)Math.Floor(v);public static float Round(float v)=>(float)Math.Round(v);public static float SmoothStep(float a,float b,float t){t=Clamp01(t);return a+(b-a)*t*t*(3-2*t);}}
    public class MonoBehaviour{}
    public enum FontStyle{Normal,Bold}public enum TextAnchor{MiddleCenter,MiddleLeft}public enum TextClipping{Clip}
    public class RectOffset{public RectOffset(int l,int r,int t,int b){}}
    public class GUIStyleState{public Color textColor=Color.white;}
    public class GUIContent{public string text;public GUIContent(string s){text=s;}public static GUIContent none=>new GUIContent("");}
    public class GUIStyle{public Font font;public int fontSize=15;public FontStyle fontStyle;public TextAnchor alignment;public bool wordWrap,richText;public TextClipping clipping;public RectOffset padding;public GUIStyleState normal=new();public GUIStyle(){}public GUIStyle(GUIStyle a){fontSize=a.fontSize;fontStyle=a.fontStyle;alignment=a.alignment;wordWrap=a.wordWrap;richText=a.richText;clipping=a.clipping;normal.textColor=a.normal.textColor;}public static GUIStyle none=>new GUIStyle();public Vector2 CalcSize(GUIContent c)=>new Vector2(fontSize*.56f*(c.text?.Length??0),fontSize);public float CalcHeight(GUIContent c,float w)=>Math.Max(1,(float)Math.Ceiling(CalcSize(c).x/Math.Max(1,w)))*fontSize*1.12f;}
    public class Skin{public GUIStyle label=new(),box=new();}
    public class Font{} public enum ScaleMode{ScaleToFit}
    public class Texture2D{public int width,height;public string name;public static Texture2D whiteTexture=new();}
    public static class Resources{public static T Load<T>(string path) where T:class,new(){if(typeof(T)==typeof(Texture2D)){int n=path.Contains("icon_")?192:path.Contains("button")?256:512;return new Texture2D{width=n,height=n,name=path} as T;}return new T();}}
    public static class GUI{
        public record Command(string Kind,Rect Rect,string Text,Color Color,int Font=0,Rect? UV=null);
        public static Color color=Color.white,backgroundColor=Color.white;public static Skin skin=new();public static Matrix4x4 matrix;
        public static List<Command> cmds=new();public static Vector2? click;public static int GroupDepth;
        public static void BeginGroup(Rect r){GroupDepth++;}public static void EndGroup(){GroupDepth--;}
        public static void DrawTexture(Rect r,Texture2D t)=>cmds.Add(new Command("texture",r,"",color));
        public static void DrawTexture(Rect r,Texture2D t,ScaleMode m,bool alpha)=>cmds.Add(new Command("texture",r,t.name,color));
        public static void DrawTextureWithTexCoords(Rect r,Texture2D t,Rect uv,bool alpha)=>cmds.Add(new Command("texture",r,t.name,color,0,uv));
        public static void Label(Rect r,string s,GUIStyle style)=>Label(r,new GUIContent(s),style);
        public static void Label(Rect r,GUIContent c,GUIStyle style)=>cmds.Add(new Command("label",r,c.text,style.normal.textColor,style.fontSize));
        public static void Box(Rect r,string s,GUIStyle style)=>cmds.Add(new Command("box",r,s,backgroundColor));
        public static bool Button(Rect r,string s,GUIStyle style)=>Button(r,new GUIContent(s),style);
        public static bool Button(Rect r,GUIContent c,GUIStyle style){cmds.Add(new Command("button",r,c.text,backgroundColor));if(click.HasValue&&r.Contains(click.Value)){click=null;return true;}return false;}
    }
    public enum EventType{Repaint} public class Event{public EventType type=EventType.Repaint;public static Event current=new();}
    public static class Time{public static float unscaledTime=1,timeScale=1;}
    public static class Screen{public static int width=844,height=390;public static Rect safeArea=new Rect(0,0,844,390);}
    public static class Application{public static string version="test";public static int QuitCalls;public static void Quit(){QuitCalls++;}}
    public static class PlayerPrefs{public static int LastSlot=-1;public static int GetInt(string key,int fallback)=>LastSlot;}
    public enum CursorLockMode{None}public static class Cursor{public static CursorLockMode lockState;}
    public enum TouchPhase{Began,Ended,Moved}public struct Touch{public Vector2 position;public TouchPhase phase;}
    public enum KeyCode{Escape}public static class Input{public static Touch[] touches=Array.Empty<Touch>();public static bool Escape;public static bool GetKeyDown(KeyCode key){bool pressed=Escape;Escape=false;return pressed;}}
}
namespace SealUnity
{
    public enum HudAction{None,Menu,Inventory,Map,ChatQuest,MainMenu,Camera,Chat,ChatShow,Use,Ascend,Descend,Travel,RunToggle,CycleTarget,Attack,Magic,Guard,Dodge,Potion,Blocked,OnlineChat}
    public sealed class DemoHud{public HudAction LastAction;public int CloseCalls,DispatchCalls;public bool Covered;
        public static float LayoutScale(float w,float h,bool touch)=>Math.Max(.2f,Math.Min(w/(touch?620f:940f),h/(touch?360f:580f)));
        public void ClosePanels(){CloseCalls++;Covered=false;}public bool TryCloseOverlay(){if(!Covered)return false;Covered=false;return true;}public void Dispatch(HudAction action){LastAction=action;DispatchCalls++;Covered=true;}}
    public sealed class Hero{public bool TouchMode=true;public int Clears,Refreshes,RunResets;public void ClearInput(){Clears++;}public void RefreshControls(){Refreshes++;}public void ResetRunMode(){RunResets++;}}
    public sealed class Sheet{public bool Open;public void Close(){Open=false;}}
    public sealed class ProgressInfo{public int SkillPoints=3;}
    public sealed class DemoBootstrap{
        public DemoHud Hud=new();public Sheet TradeHud=new(),CraftHud=new();public Hero Hero=new();public ProgressInfo Progress=new();
        public bool CreationOpen,SaveResult=true,SlotResult=true,ArchiveResult=true;public string ActiveName="Synthetic hero",QualityName="Средняя";
        public int ActiveSlot=0,SaveCalls,QualityCalls,RequestedSlot=-1,ArchiveCalls;public bool RequestedCreate;
        public bool SaveCharacter(){SaveCalls++;return SaveResult;}
        public void CycleQuality(){QualityCalls++;QualityName="Высокая";}
        public bool RequestSlot(int slot,bool create){RequestedSlot=slot;RequestedCreate=create;return SlotResult;}
        public bool ArchiveSlot(int slot){ArchiveCalls++;return slot!=ActiveSlot&&ArchiveResult;}
    }
    public sealed class RealmSlotSummary{public bool Readable,Occupied;public string Name,Caption;}
    public static class RealmCharacterSlots{
        public const int Count=4;public static bool ValidSlot(int i)=>i>=0&&i<Count;
        public static RealmSlotSummary Summary(int i)=>new RealmSlotSummary{Occupied=i<2,Readable=i==0,Name="Synthetic "+i,Caption="Synthetic slot "+i};
    }
    public static class RealmControlSettings{public static bool FixedJoystick,AutoSprint,InvertY,ShowWeapon=true;public static float Sensitivity=1;public static string CameraCaption="Средняя";public static void ToggleJoystick()=>FixedJoystick=!FixedJoystick;public static void CycleSensitivity()=>Sensitivity+=.1f;public static void ToggleAutoSprint()=>AutoSprint=!AutoSprint;public static void ToggleInvert()=>InvertY=!InvertY;public static void ToggleWeapon()=>ShowWeapon=!ShowWeapon;public static void CycleZoom()=>CameraCaption="Близко";public static void Reset(){FixedJoystick=false;AutoSprint=false;Sensitivity=1;}}
    public static class RealmMobileUpdater{public static int Calls;public static void CheckNow(){Calls++;}}
}

namespace SealUnity{public static class RealmCoopMode{public static bool LobbyOpen(RealmMainMenu menu)=>false;public static int Calls,FeedbackCalls,EnsureCalls;public static void EnsureOnline(RealmMainMenu menu){EnsureCalls++;}public static string Caption(RealmMainMenu menu)=>"Офлайн";public static void Open(RealmMainMenu menu){Calls++;}public static void OpenFeedback(RealmMainMenu menu){FeedbackCalls++;}}}

namespace SealUnity.Editor {public static class RealmDialogueSmoke{public static void VerifyAll()=>throw new System.NotSupportedException("Native dialogue smoke not called by host");}}
namespace UnityEngine{ public static class Debug{public static void Log(string s)=>Console.WriteLine(s);}}
