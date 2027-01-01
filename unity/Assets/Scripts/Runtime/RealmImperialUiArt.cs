using System;
using UnityEngine;
namespace SealUnity
{
    // Original enamel-and-brass UI skin. All metrics are in the same logical
    // safe-area canvas as the existing input controller; never own input.
    public static class RealmImperialUiArt
    {
        public const string Root="ImperialUI/";
        public static readonly string[] IconNames={"hero","inventory","map","journal","characters","settings","graphics","update","exit"};
        public static readonly Color Ivory=new Color(.97f,.92f,.79f), Bright=new Color(1,.84f,.52f), Muted=new Color(.77f,.86f,.86f);
        static readonly Color Gold=new Color(.79f,.58f,.29f),Ink=new Color(.026f,.075f,.096f,.98f);
        static bool initialized;
        static Texture2D panel,button,primary,backdrop,dialogue;
        static Font serif;
        static readonly Texture2D[] icons=new Texture2D[IconNames.Length];
        static void Load()
        {
            if(initialized)return;initialized=true;
            panel=Resources.Load<Texture2D>(Root+"panel");
            button=Resources.Load<Texture2D>(Root+"button");
            primary=Resources.Load<Texture2D>(Root+"button_primary");
            backdrop=Resources.Load<Texture2D>(Root+"backdrop");
            dialogue=Resources.Load<Texture2D>(Root+"dialogue_medallion");
            serif=Resources.Load<Font>(Root+"title-serif");
            for(int i=0;i<icons.Length;i++)icons[i]=Resources.Load<Texture2D>(Root+"icon_"+IconNames[i]);
        }
        // Keep the installed dynamic font and Cyrillic labels separate from
        // raster artwork. UI localization/hero names never become pixels.
        public static void Serif(GUIStyle style)
        {Load();if(serif!=null){style.font=serif;style.fontStyle=FontStyle.Normal;}}
        static void Fill(Rect r,Color color)
        {if(r.width<=0||r.height<=0)return;Color old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        static void Fallback(Rect r,Color fill)
        {
            Fill(r,Gold);
            if(r.width>3&&r.height>3)Fill(new Rect(r.x+1.5f,r.y+1.5f,r.width-3,r.height-3),fill);
        }
        // Nine-slice keeps every corner and engraved border the same shape
        // even at ultrawide/tall aspect ratios. No temporary meshes, textures,
        // GUIStyles or arrays are allocated for each plate.
        static void Nine(Rect r,Texture2D tex,float sourceCut,float edge,Color fallback)
        {
            if(r.width<=0||r.height<=0)return;
            if(tex==null){Fallback(r,fallback);return;}
            float b=Mathf.Min(edge,Mathf.Min(r.width,r.height)*.46f);
            var prior=GUI.color;GUI.color=Color.white;
            for(int j=0;j<3;j++)for(int i=0;i<3;i++){
                float x=i==0?r.x:i==1?r.x+b:r.xMax-b;
                float y=j==0?r.y:j==1?r.y+b:r.yMax-b;
                float w=i==1?r.width-2*b:b,h=j==1?r.height-2*b:b;
                float u=i==0?0:i==1?sourceCut:1-sourceCut;
                // Unity UV origin is bottom-left; geometry is top-left.
                float v=j==0?1-sourceCut:j==1?sourceCut:0;
                float sw=i==1?1-2*sourceCut:sourceCut,sh=j==1?1-2*sourceCut:sourceCut;
                if(w>0&&h>0)GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),tex,new Rect(u,v,sw,sh),true);
            }
            GUI.color=prior;
        }
        public static void Panel(Rect r){Load();Nine(r,panel,.32f,23,Ink);}
        public static void Backdrop(Rect r)
        {
            Load();Fill(r,Ink);Nine(r,backdrop,.28f,30,Ink);
        }
        public static void Plate(Rect r,bool selected=false)
        {
            Load();Nine(r,selected?primary:button,.24f,Mathf.Min(12,r.height*.25f),selected?new Color(.31f,.09f,.12f):Ink);
        }
        public static bool Icon(Rect r,int index)
        {
            Load();if(index<0||index>=icons.Length||icons[index]==null||r.width<=0||r.height<=0)return false;
            var old=GUI.color;GUI.color=Color.white;GUI.DrawTexture(r,icons[index],ScaleMode.ScaleToFit,true);GUI.color=old;return true;
        }
        // Dialogue medallion's blank enamel cartouche holds genuine text.
        // On smallest physical displays the bubble icon remains legible; the
        // existing large hit target is unchanged and no art protrudes outside.
        public static bool Dialogue(Rect r,GUIStyle caption,float physicalScale,bool hidden,string overrideCaption=null)
        {
            Load();if(dialogue==null||r.width<=0||r.height<=0)return false;
            var old=GUI.color;GUI.color=Color.white;
            GUI.DrawTexture(r,dialogue,ScaleMode.ScaleToFit,true);
            var label=new Rect(r.x+r.width*.20f,r.y+r.height*.685f,r.width*.60f,r.height*.15f);
            if(r.width*physicalScale>=64){
                int previous=caption.fontSize;
                caption.fontSize=Math.Max(8,(int)Mathf.Min(label.height*1.04f,r.width*.125f));
                caption.normal.textColor=Ivory;
                string text=overrideCaption??(hidden?"Показать":"Диалог");
                while(caption.fontSize>8&&caption.CalcSize(new GUIContent(text)).x>label.width)caption.fontSize--;
                if(caption.CalcSize(new GUIContent(text)).x<=label.width)GUI.Label(label,text,caption);
                caption.fontSize=previous;
            }
            GUI.color=old;return true;
        }
        // Called by native build smoke outside OnGUI; checks only resources.
        public static bool AssetsReady()
        {
            Load();if(panel==null||button==null||primary==null||backdrop==null||dialogue==null||serif==null)return false;
            if(panel.width!=512||panel.height!=512||button.width!=256||button.height!=256||
               backdrop.width!=512||backdrop.height!=512||primary.width!=256||primary.height!=256||dialogue.width!=512||dialogue.height!=512)return false;
            foreach(var icon in icons)if(icon==null||icon.width!=192||icon.height!=192)return false;
            return true;
        }
    }
}
