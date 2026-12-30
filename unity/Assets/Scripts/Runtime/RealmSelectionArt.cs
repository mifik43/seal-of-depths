using System;
using UnityEngine;
namespace SealUnity
{
    // Original mesh-generator dioramas are pre-rendered offline: no duplicate world,
    // rendering camera, render target or per-frame textures.
    public sealed class RealmSelectionArt
    {
        static readonly string[] Paths={"earth","sky","water","deep"};
        static readonly Color[] Ink={new Color(.19f,.32f,.18f),new Color(.20f,.34f,.45f),new Color(.10f,.35f,.38f),new Color(.42f,.23f,.16f)};
        static readonly Color[] Wash={new Color(.78f,.79f,.58f),new Color(.78f,.85f,.85f),new Color(.64f,.83f,.80f),new Color(.84f,.72f,.60f)};
        Texture2D[] plates;Texture2D paper;
        GUIStyle name,capital,detail;
        int font=-1,small=-1;
        public static Texture2D Plate(Kingdom realm)=>Resources.Load<Texture2D>("Textures/realm_select_"+Paths[(int)realm]);
        public static Texture2D Parchment()=>Resources.Load<Texture2D>("Textures/realm_select_paper");
        void Styles(RealmSelectionLayout l)
        {
            if(font==l.Font&&small==l.Small)return;
            font=l.Font;small=l.Small;
            name=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,fontSize=font,alignment=TextAnchor.MiddleCenter,wordWrap=false,clipping=TextClipping.Clip};name.normal.textColor=new Color(.13f,.10f,.07f);
            capital=new GUIStyle(name){fontSize=small,fontStyle=FontStyle.Normal,wordWrap=true};
            detail=new GUIStyle(GUI.skin.label){fontSize=l.Small,fontStyle=FontStyle.Normal,alignment=TextAnchor.MiddleCenter,wordWrap=true,clipping=TextClipping.Clip};detail.normal.textColor=new Color(.19f,.13f,.08f);
        }
        static void Fill(Rect r,Color c){if(r.width<=0||r.height<=0)return;var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        void Paper(Rect r,Color wash)
        {
            if(!paper){Fill(r,wash);return;}
            var old=GUI.color;GUI.color=wash;GUI.DrawTexture(r,paper);GUI.color=old;
        }
        static Rect Shrink(Rect r,float n)=>new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        public void Draw(RealmSelectionLayout l,Kingdom selected,Action<Rect,Kingdom> bind)
        {
            Styles(l);
            if(!l.Compact&&plates==null){paper=Parchment();plates=new Texture2D[4];for(int i=0;i<4;i++)plates[i]=Plate((Kingdom)i);}
            Paper(new Rect(0,l.Header.yMax+2*l.Unit,l.Width,l.Height-l.Header.yMax-2*l.Unit),new Color(.95f,.89f,.75f));
            for(int i=0;i<4;i++){
                var k=(Kingdom)i;var r=l.Card(i);bool active=k==selected;float edge=(active?3:1.5f)*l.Unit;
                Fill(r,active?new Color(.54f,.34f,.10f):Ink[i]);Paper(Shrink(r,edge),Wash[i]);
                if(!l.Compact){
                    var art=l.Art(i);if(plates[i])GUI.DrawTexture(art,plates[i],ScaleMode.ScaleToFit,true);
                    else{ // Missing illustration can never make a kingdom unselectable.
                        var a=detail.normal.textColor;detail.normal.textColor=Ink[i];GUI.Label(art,RealmRules.Capital(k),detail);detail.normal.textColor=a;
                    }
                }
                GUI.Label(l.Name(i),RealmRules.Name(k),name);GUI.Label(l.Capital(i),RealmRules.Capital(k),capital);
                if(l.ShowRoles)GUI.Label(l.Roles(i),RealmSelectionLayout.NativeClasses(k),capital);
                if(active)Fill(new Rect(r.x+edge,r.y+edge,edge,r.height-2*edge),new Color(.98f,.77f,.31f));
                bind(r,k);
            }
            if(!l.Compact){
                Paper(l.Details,new Color(.99f,.94f,.82f));Fill(new Rect(l.Details.x,l.Details.y,3*l.Unit,l.Details.height),Ink[(int)selected]);
                GUI.Label(Shrink(l.Details,3*l.Unit),RealmRules.Capital(selected)+" · "+RealmRules.Traits(selected)+"\n+10 очков при выборе родного класса: "+RealmSelectionLayout.NativeClasses(selected),detail);
            }
        }
    }
}
