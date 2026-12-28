using UnityEngine;

namespace SealUnity
{
    public sealed class DemoHud : MonoBehaviour
    {
        public DemoBootstrap Game;
        GUIStyle panel,title,body,hint;
        Texture2D bg;
        void CreateStyles()
        {
            bg=new Texture2D(1,1,TextureFormat.RGBA32,false);
            bg.SetPixel(0,0,new Color(.035f,.055f,.075f,.87f));bg.Apply();
            panel=new GUIStyle(GUI.skin.box);panel.normal.background=bg;
            panel.padding=new RectOffset(14,14,10,10);
            title=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(.96f,.78f,.48f);
            body=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true};body.normal.textColor=new Color(.91f,.92f,.9f);
            hint=new GUIStyle(body){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        }
        void OnGUI()
        {
            if(Game==null||Game.Hero==null)return;
            if(panel==null)CreateStyles();
            float s=Mathf.Clamp(Screen.height/720f, .62f,1.6f);
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(s,s,1))*old;
            var w=Screen.width/s;var h=Screen.height/s;
            var panelW=Mathf.Min(490,w-28);
            GUILayout.BeginArea(new Rect(14,14,panelW,148),panel);
            GUILayout.Label("ПЕЧАТЬ ГЛУБИН · UNITY",title);
            GUILayout.Label(Game.InRuins?"Руины Лунного камня":"Речная Гавань",body);
            GUILayout.Label("Задание: "+Game.Progress.Quest,body);
            GUILayout.Label("Выносливость "+Mathf.RoundToInt(Game.Hero.Stamina)+"/100   •   Монеты "+Game.Progress.Gold,body);
            GUILayout.EndArea();
            GUI.Label(new Rect(w*.5f-12,h*.5f-12,24,24),"+",hint);
            if(Game.Hero.Target)GUI.Box(new Rect(w*.5f-Mathf.Min(180,w*.42f),h*.5f+22,Mathf.Min(360,w*.84f),38),Game.Hero.Target.caption+(Game.Hero.TouchMode?" · нажать действие":" · E"),panel);
            GUI.Box(new Rect(14,h-109,panelW,58),Game.Message,panel);
            if(Game.Hero.TouchMode)
            {
                GUI.Box(new Rect(18,h-46,panelW,34),"Левая область — движение · правая — обзор",panel);
                GUI.Box(new Rect(w-126,h-95,110,71),"ДЕЙСТВИЕ",panel);
            }
            else GUI.Label(new Rect(14,h-40,panelW,32),"WASD · Shift — бег · E — действие · Esc · F2",body);
            GUI.Box(new Rect(w-168,14,153,43),Game.QualityName,panel);
            GUI.matrix=old;
        }
        void OnDestroy(){if(bg)Destroy(bg);}
    }
}
