using System;
using UnityEngine;

namespace SealUnity
{
    // Original imperial parchment and teal enamel visual language. Drawing
    // and touch geometry share the same tested RealmHuntBoardLayout.
    public sealed class RealmHuntBoardView
    {
        static readonly Color Ink=new Color(.13f,.24f,.23f),Paper=new Color(.96f,.92f,.81f),Gold=new Color(.76f,.58f,.29f),
            Border=new Color(.53f,.43f,.27f),Deep=new Color(.055f,.14f,.15f),Teal=new Color(.14f,.36f,.34f),
            Light=new Color(1,.96f,.84f),Muted=new Color(.37f,.42f,.34f);
        GUIStyle heading,body,small,center,button;
        Texture2D art,xp,gold;
        bool loaded;
        GUIStyle Style(TextAnchor alignment,FontStyle weight,bool wrap){
            return new GUIStyle(GUI.skin.label){alignment=alignment,fontStyle=weight,wordWrap=wrap,
                clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
        }
        void Init(){
            heading=Style(TextAnchor.MiddleLeft,FontStyle.Bold,true);
            body=Style(TextAnchor.MiddleLeft,FontStyle.Normal,true);
            small=Style(TextAnchor.MiddleLeft,FontStyle.Normal,true);
            center=Style(TextAnchor.MiddleCenter,FontStyle.Bold,true);
            button=Style(TextAnchor.MiddleCenter,FontStyle.Bold,true);
        }
        static Rect R(HuntRect r)=>new Rect(r.X,r.Y,r.W,r.H);
        static Rect Inset(Rect r,float n)=>new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        static void Paint(Rect r,Color color){
            var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        }
        static void Frame(Rect r,Color edge,Color fill,float width=1.5f){Paint(r,edge);Paint(Inset(r,width),fill);}
        static void Label(Rect rect,string value,GUIStyle style,int font,Color color){
            style.fontSize=font;style.normal.textColor=color;GUI.Label(rect,value,style);
        }
        void Reward(HuntRect slot,string title,string value,Texture2D icon,RealmHuntBoardLayout layout){
            var r=R(slot);Frame(r,new Color(.72f,.60f,.39f),new Color(.993f,.965f,.88f));
            float size=Mathf.Min(r.height-8,r.width*.28f);
            var i=new Rect(r.x+5,r.y+(r.height-size)*.5f,size,size);
            if(icon)GUI.DrawTexture(i,icon,ScaleMode.ScaleToFit,true);
            else {Frame(i,Gold,Teal);Label(i,title,center,layout.SmallFont,Light);}
            var t=new Rect(i.xMax+5,r.y+3,r.xMax-i.xMax-9,r.height-6);
            Label(t,value,heading,layout.BodyFont,Ink);
        }
        void Control(Rect r,string value,bool enabled,bool primary,RealmHuntBoardLayout layout,Action callback,Action<Rect,Action> hit){
            var edge=enabled?Gold:new Color(.65f,.64f,.52f);
            var fill=enabled?(primary?Teal:Deep):new Color(.61f,.65f,.56f);
            Frame(r,edge,fill,2);
            if(enabled)Paint(new Rect(r.x+3,r.y+3,r.width-6,1.5f),new Color(.82f,.72f,.46f,.65f));
            Label(Inset(r,3),value,button,layout.ButtonFont,enabled?Light:Ink);
            if(enabled&&callback!=null)hit(r,callback);
        }
        public void Draw(RealmHuntBoardLayout l,RealmHuntBoardState state,Action close,Action<HuntBoardAction> act,Action<Rect,Action> hit)
        {
            if(heading==null)Init();
            if(!loaded){
                loaded=true;art=Resources.Load<Texture2D>("QuestArt/imperial_hunt");
                xp=Resources.Load<Texture2D>("Textures/ui_item_medal");gold=Resources.Load<Texture2D>("Textures/ui_item_gold");
            }
            Paint(R(l.Screen),Deep);
            Label(R(l.HeaderTitle),l.Tall?"ИМПЕРСКИЙ ПРИКАЗ":"ИМПЕРСКИЕ ПОРУЧЕНИЯ",heading,l.HeaderFont,Light);
            Label(R(l.HeaderSubtitle),l.Tall&&l.Scale<.51f?"Земное царство · ежедневно":"Земное царство · ежедневный приказ",small,l.SmallFont,new Color(.83f,.80f,.63f));
            Control(R(l.Close),"Закрыть",true,false,l,close,hit);
            var a=R(l.Art);Frame(a,Gold,Teal,2);
            if(art)GUI.DrawTexture(Inset(a,3),art,ScaleMode.ScaleAndCrop,false);
            var artLabel=R(l.ArtLabel);Paint(artLabel,new Color(.065f,.18f,.18f,.93f));
            Label(artLabel,"ЗЕМНЫЕ ПРОСТОРЫ",center,l.SmallFont,Light);
            var card=R(l.Card);Frame(card,Gold,Paper,2);
            Paint(new Rect(card.x+4,card.y+4,card.width-8,2),new Color(.89f,.74f,.42f));
            Label(R(l.Title),"Охота на волков",heading,l.TitleFont,Ink);
            var st=R(l.Status);var statusFill=state.Phase==HuntBoardPhase.Ready?new Color(.87f,.73f,.39f):
                state.Phase==HuntBoardPhase.Hunting?new Color(.81f,.88f,.76f):state.Phase==HuntBoardPhase.Available?new Color(.86f,.83f,.68f):new Color(.83f,.82f,.74f);
            Frame(st,Border,statusFill,1);Label(Inset(st,2),state.Status,center,l.SmallFont,Ink);
            Label(R(l.Objective),"Победи "+state.Goal+" волков в Земных просторах. Вернись к доске за наградой.",body,l.BodyFont,Ink);
            Label(R(l.ProgressLabel),"Прогресс охоты · "+state.Kills+" / "+state.Goal,heading,l.BodyFont,Ink);
            for(int i=0;i<state.Goal;i++){
                var seg=R(l.Segment(i,state.Goal));
                Frame(seg,new Color(.69f,.59f,.39f),i<state.Kills?Teal:new Color(.86f,.83f,.70f),1);
                if(i<state.Kills&&seg.height>5)Paint(new Rect(seg.x+2,seg.y+2,seg.width-4,1),new Color(.57f,.76f,.59f));
            }
            Reward(l.RewardXp,"XP","+"+state.RewardXp+" опыта",xp,l);
            Reward(l.RewardGold,"◈","+"+state.RewardGold+" монет",gold,l);
            Label(R(l.Note),state.Note,small,l.SmallFont,Muted);
            var expected=state.Action;
            Control(R(l.Action),state.Button,expected!=HuntBoardAction.None||state.Phase==HuntBoardPhase.Hunting,true,l,
                state.Phase==HuntBoardPhase.Hunting?close:(Action)(()=>act(expected)),hit);
        }
    }
}
