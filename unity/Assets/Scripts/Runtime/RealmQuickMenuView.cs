using System;
using UnityEngine;
namespace SealUnity
{
    // Original compact blue/gold menu; no placeholder or invisible controls.
    public sealed class RealmQuickMenuView
    {
        static readonly Color Ink=new Color(.025f,.061f,.105f,.94f),Blue=new Color(.095f,.18f,.29f,.95f),Gold=new Color(.82f,.66f,.36f),Bright=new Color(1,.89f,.61f),Ivory=new Color(.95f,.97f,1),Muted=new Color(.70f,.80f,.89f);
        static readonly string[] Labels={"Герой","Рюкзак","Карта","Журнал","Персонажи","Управление","Графика","Обновление","Выход"};
        // Nine hand-authored monochrome glyphs, tiny and local.
        static readonly string[][] Glyphs={
            new[]{"000111000","001000100","010000010","010000010","001000100","000111000","001000100","010000010","111111111"},
            new[]{"001111100","001000100","011111110","100000001","100111001","100101001","100111001","100000001","011111110"},
            new[]{"100011101","110100111","111000111","101010101","101010101","101010101","111000111","110100011","100111001"},
            new[]{"111101111","100101001","101101101","100101001","101101101","100101001","100101001","100101001","111111111"},
            new[]{"011000110","100101001","100101001","011000110","010000010","101001101","100110001","100110001","111111111"},
            new[]{"010000010","010010010","111010010","010111010","010010010","010010111","010010010","010010010","010000010"},
            new[]{"111111111","100000001","100010001","100101001","101000101","100000001","111111111","000010000","001111100"},
            new[]{"001111100","010000010","100000001","100000111","100001001","100000001","100000001","010000010","001111100"},
            new[]{"111110000","100010000","100010100","100010010","100111111","100010010","100010100","100010000","111110000"}
        };
        GUIStyle heading,body,center,small;
        static Rect R(MenuRect r)=>new Rect(r.X,r.Y,r.W,r.H);
        static Rect Inset(Rect r,float n)=>new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        static GUIStyle Style(TextAnchor align,FontStyle weight,bool wrap)=>new GUIStyle(GUI.skin.label){alignment=align,fontStyle=weight,wordWrap=wrap,richText=false,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
        void Init(){heading=Style(TextAnchor.MiddleLeft,FontStyle.Bold,false);body=Style(TextAnchor.MiddleCenter,FontStyle.Bold,true);center=Style(TextAnchor.MiddleCenter,FontStyle.Bold,false);small=Style(TextAnchor.MiddleLeft,FontStyle.Normal,true);}
        static void Paint(Rect r,Color color){if(r.width<=0||r.height<=0)return;var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        static void Frame(Rect r,Color edge,Color fill,float width=1.5f){Paint(r,fill);Paint(new Rect(r.x,r.y,r.width,width),edge);Paint(new Rect(r.x,r.yMax-width,r.width,width),edge);Paint(new Rect(r.x,r.y,width,r.height),edge);Paint(new Rect(r.xMax-width,r.y,width,r.height),edge);}
        static void Label(Rect r,string value,GUIStyle style,int font,Color color)
        {
            if(r.width<=0||r.height<=0)return;
            var c=new GUIContent(value??"");style.fontSize=Math.Max(10,Math.Min(font,(int)r.height));style.normal.textColor=color;
            int min=Math.Max(10,(int)(style.fontSize*.80f));
            bool Fits()=>style.wordWrap?style.CalcHeight(c,r.width)<=r.height:style.CalcSize(c).x<=r.width;
            while(style.fontSize>min&&!Fits())style.fontSize--;
            if(!Fits()){
                string content=c.text;int n=content.Length;
                while(n>0&&!Fits()){n--;c.text=content.Substring(0,n)+"…";}
            }
            GUI.Label(r,c,style);
        }
        static void Glyph(Rect r,int index,Color tint)
        {
            var pattern=Glyphs[index];float size=Mathf.Min(r.width,r.height),step=size/9f;
            float x=r.x+(r.width-size)*.5f,y=r.y+(r.height-size)*.5f;
            for(int j=0;j<9;j++){string row=pattern[j];int start=-1;
                for(int i=0;i<=9;i++)if(i<9&&row[i]=='1'){if(start<0)start=i;}else if(start>=0){Paint(new Rect(x+start*step,y+j*step,(i-start)*step,step),tint);start=-1;}}
        }
        public void Draw(RealmMenuLayout l,string hero,string quality,int skillPoints,string notice,Action resume,Action<RealmMenuShortcut> shortcut,Action<Rect,Action> hit,float reveal=1)
        {
            if(heading==null)Init();
            // Subtle scrim leaves the paused world visible. Input ownership is
            // still the main menu controller, including all outside taps.
            Paint(R(l.Screen),new Color(.015f,.03f,.05f,.19f));
            float offset=(1-Mathf.Clamp01(reveal))*(l.Screen.Right-l.Drawer.X);
            Rect Slide(MenuRect r)=>new Rect(r.X+offset,r.Y,r.W,r.H);
            GUI.BeginGroup(R(l.Screen));
            var panel=Slide(l.Drawer);Frame(panel,Gold,Ink,1.5f);
            Paint(new Rect(panel.x+4,panel.y+4,2,panel.height-8),new Color(.34f,.65f,.78f,.50f));
            var h=Slide(l.DrawerHeading);
            Label(new Rect(h.x,h.y,h.width,h.height*.55f),"МЕНЮ",heading,l.TitleFont,Bright);
            Label(new Rect(h.x,h.y+h.height*.55f,h.width,h.height*.45f),hero,small,l.SmallFont,Muted);
            var close=Slide(l.DrawerClose);Frame(close,Gold,new Color(.12f,.29f,.35f),1.6f);
            Label(Inset(close,3),"Продолжить",center,l.ButtonFont,Ivory);if(reveal>=1)hit(close,resume);
            for(int i=0;i<RealmMenuLayout.ShortcutCount;i++){
                int current=i;var r=Slide(l.Shortcut(i));Frame(r,new Color(.34f,.47f,.59f),Blue,1);
                Paint(new Rect(r.x+3,r.y+3,r.width-6,1.3f),new Color(.80f,.66f,.40f,.60f));
                float cap=Mathf.Min(r.height*.48f,Mathf.Max(l.SmallFont*2.35f,l.Touch*.46f));
                var icon=new Rect(r.x+5,r.y+5,r.width-10,r.height-cap-10);
                Glyph(icon,i,i==(int)RealmMenuShortcut.Exit?new Color(.92f,.61f,.48f):Bright);
                string caption=i==(int)RealmMenuShortcut.Graphics?Labels[i]+" · "+quality:Labels[i];
                if(i==(int)RealmMenuShortcut.Hero&&skillPoints>0)caption+=" · "+skillPoints;
                Label(new Rect(r.x+3,r.yMax-cap-3,r.width-6,cap),caption,body,l.ButtonFont,Ivory);
                if(reveal>=1)hit(r,()=>shortcut((RealmMenuShortcut)current));
            }
            var foot=Slide(l.DrawerNote);bool error=!string.IsNullOrEmpty(notice);
            if(error){
                Frame(foot,new Color(.78f,.46f,.34f),new Color(.22f,.13f,.15f,.97f),1);
                Label(Inset(foot,3),notice,small,l.SmallFont,new Color(1,.79f,.66f));
            }else{
                Frame(foot,Gold,new Color(.12f,.29f,.35f),1.6f);
                Label(Inset(foot,3),"Играть с друзьями",center,l.ButtonFont,Ivory);
                if(reveal>=1)hit(foot,()=>shortcut(RealmMenuShortcut.Coop));
            }
            GUI.EndGroup();
        }
    }
}
