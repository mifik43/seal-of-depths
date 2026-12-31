using System;
using UnityEngine;
namespace SealUnity
{
    // Authored enamel, engraved corners and relief symbols; no pixel glyphs.
    // The existing controller owns every action and tap; the view is painting.
    public sealed class RealmQuickMenuView
    {
        static readonly string[] Labels={"Герой","Рюкзак","Карта","Журнал","Персонажи","Настройки","Графика","Обновление","Выход"};
        GUIStyle heading,body,center,small;
        static Rect R(MenuRect r)=>new Rect(r.X,r.Y,r.W,r.H);
        static Rect Inset(Rect r,float n)=>new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        static GUIStyle Style(TextAnchor align,FontStyle weight,bool wrap)=>new GUIStyle(GUI.skin.label){alignment=align,fontStyle=weight,wordWrap=wrap,richText=false,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
        void Init()
        {
            heading=Style(TextAnchor.MiddleLeft,FontStyle.Bold,false);body=Style(TextAnchor.MiddleCenter,FontStyle.Bold,true);
            center=Style(TextAnchor.MiddleCenter,FontStyle.Bold,false);small=Style(TextAnchor.MiddleLeft,FontStyle.Normal,true);
            RealmImperialUiArt.Serif(heading);RealmImperialUiArt.Serif(body);RealmImperialUiArt.Serif(center);
        }
        static void Paint(Rect r,Color color){if(r.width<=0||r.height<=0)return;var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        static void Label(Rect r,string value,GUIStyle style,int font,Color color)
        {
            if(r.width<=0||r.height<=0)return;
            var c=new GUIContent(value??"");style.fontSize=Math.Max(10,Math.Min(font,(int)r.height));style.normal.textColor=color;
            int min=Math.Max(10,(int)(style.fontSize*.72f));
            bool Fits(){
                if(!style.wordWrap)return style.CalcSize(c).x<=r.width;
                if(style.CalcHeight(c,r.width)>r.height)return false;
                foreach(var word in c.text.Split(new[]{' ','\n'},StringSplitOptions.RemoveEmptyEntries))
                    if(style.CalcSize(new GUIContent(word)).x>r.width)return false;
                return true;
            }
            while(style.fontSize>min&&!Fits())style.fontSize--;
            if(!Fits()){
                string content=c.text;int n=content.Length;
                while(n>0&&!Fits()){n--;c.text=content.Substring(0,n)+"…";}
            }
            GUI.Label(r,c,style);
        }
        public void Draw(RealmMenuLayout l,string hero,string quality,int skillPoints,string notice,Action resume,Action<RealmMenuShortcut> shortcut,Action<Rect,Action> hit,float reveal=1)
        {
            if(heading==null)Init();
            // Soft scrim leaves the actual paused world visible. Input remains
            // blocked until the original slide-in and tap map are ready.
            Paint(R(l.Screen),new Color(.015f,.03f,.05f,.19f));
            float offset=(1-Mathf.Clamp01(reveal))*(l.Screen.Right-l.Drawer.X);
            Rect Slide(MenuRect r)=>new Rect(r.X+offset,r.Y,r.W,r.H);
            GUI.BeginGroup(R(l.Screen));
            var panel=Slide(l.Drawer);RealmImperialUiArt.Panel(panel);
            var h=Slide(l.DrawerHeading);
            Label(new Rect(h.x+3,h.y,h.width-6,h.height*.55f),"МЕНЮ",heading,l.TitleFont,RealmImperialUiArt.Bright);
            bool error=!string.IsNullOrEmpty(notice);
            string sub=error?(notice.StartsWith("Сохранение не удалось",StringComparison.Ordinal)?"Не сохранено!":notice):hero;
            Label(new Rect(h.x+3,h.y+h.height*.55f,h.width-6,h.height*.45f),sub,small,l.SmallFont,error?new Color(1,.79f,.66f):RealmImperialUiArt.Muted);
            var close=Slide(l.DrawerClose);RealmImperialUiArt.Plate(close,true);
            Label(Inset(close,5),"Продолжить",center,Math.Max(12,(int)(l.ButtonFont*.83f)),RealmImperialUiArt.Ivory);if(reveal>=1)hit(close,resume);
            for(int i=0;i<RealmMenuLayout.ShortcutCount;i++){
                int current=i;var r=Slide(l.Shortcut(i));RealmImperialUiArt.Plate(r);
                // Landscape drawers use two or three columns depending on
                // physical space. Keep the same button bounds and no overlaps.
                float captionH=Mathf.Min(r.height*.40f,Mathf.Max(l.SmallFont*1.9f,l.Touch*.40f));
                var icon=new Rect(r.x+8,r.y+6,r.width-16,Mathf.Max(1,r.height-captionH-12));
                RealmImperialUiArt.Icon(icon,i);
                string caption=i==(int)RealmMenuShortcut.Graphics?Labels[i]+" · "+quality:Labels[i];
                if(i==(int)RealmMenuShortcut.Hero&&skillPoints>0)caption+=" · "+skillPoints;
                Label(new Rect(r.x+5,r.yMax-captionH-4,r.width-10,captionH),caption,body,Math.Max(12,(int)(l.ButtonFont*.84f)),RealmImperialUiArt.Ivory);
                if(reveal>=1)hit(r,()=>shortcut((RealmMenuShortcut)current));
            }
            // The feedback target remains available even if a save fails.
            // Full save warnings remain on the settings sheet; brief warning
            // in the drawer heading leaves no second connection mode.
            var foot=Slide(l.DrawerFeedback);RealmImperialUiArt.Plate(foot);
            Label(Inset(foot,5),"Написать разработчику",body,Math.Max(12,(int)(l.ButtonFont*.84f)),RealmImperialUiArt.Ivory);
            if(reveal>=1)hit(foot,()=>shortcut(RealmMenuShortcut.Feedback));
            GUI.EndGroup();
        }
    }
}
