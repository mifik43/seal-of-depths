using System;
using System.Collections.Generic;
using UnityEngine;
namespace SealUnity
{
    public enum RealmAtlasMode { Province, Realms, Local }
    public enum RealmAtlasKind { Capital, Region, Town, Dungeon, Route, Player, Quest, Locked }
    public enum RealmAtlasStatus { Known, Available, Locked, Complete, Current }
    public readonly struct RealmAtlasLayout
    {
        public readonly Rect Header,Close,Mode,Canvas,Minus,Plus,Center,Legend,StatusLegend,Info;
        public readonly float Font,MapFont;public readonly bool Compact;
        public RealmAtlasLayout(float w,float h,float scale)
        {
            float d=Mathf.Max(48,44/Mathf.Max(.20f,scale)),p=8,g=5;
            Font=Mathf.Max(15,11/Mathf.Max(.20f,scale));MapFont=Mathf.Max(10,11/Mathf.Max(.20f,scale));
            // Top and bottom rows remain in the logical safe area even when
            // the screen is narrow, portrait, notched or high DPI.
            float modeW=Mathf.Max(95,d*1.65f);Close=new Rect(w-p-d,p,d,d);Mode=new Rect(Close.x-g-modeW,p,modeW,d);
            Header=new Rect(p,p,Mathf.Max(1,Mode.x-2*p),d);
            float legendH=Mathf.Max(20,Font*1.45f);Compact=h*scale<300&&w>h;
            if(Compact){
                // Short landscape screens put zoom/recenter beside the map,
                // so 44px buttons do not consume nearly the entire height.
                float side=w-p-2*d-g,top=p+d+g;
                Minus=new Rect(side,top,d,d);Plus=new Rect(side+d+g,top,d,d);Center=new Rect(side,top+d+g,2*d+g,d);
                Legend=new Rect(p,h-p-legendH,w-2*p,legendH);StatusLegend=new Rect(p,Legend.y-legendH-2,w-2*p,legendH);Info=new Rect(0,0,0,0);
                Canvas=new Rect(p,top,Mathf.Max(1,side-p-g),Mathf.Max(1,StatusLegend.y-top-4));
            }else{
                float footer=h-p-d;Minus=new Rect(p,footer,d,d);Plus=new Rect(Minus.xMax+g,footer,d,d);Center=new Rect(Plus.xMax+g,footer,Mathf.Max(d*2,108),d);
                Legend=new Rect(p,footer-legendH-4,w-2*p,legendH);StatusLegend=new Rect(p,Legend.y-legendH-2,w-2*p,legendH);Info=new Rect(p,StatusLegend.y-legendH-2,w-2*p,legendH);
                Canvas=new Rect(p,p+d+g,w-2*p,Mathf.Max(1,Info.y-p-d-g-4));
            }
        }
        public HudAction Hit(Vector2 p)=>Close.Contains(p)?HudAction.Map:Mode.Contains(p)?HudAction.AtlasMode:Minus.Contains(p)?HudAction.AtlasZoomOut:Plus.Contains(p)?HudAction.AtlasZoomIn:Center.Contains(p)?HudAction.AtlasCenter:HudAction.Blocked;
    }
    // North-up uniform scale, preserving physical proportions. Focus is world
    // coordinates, never a screen-space offset tied to one orientation.
    public sealed class RealmAtlasView
    {
        public Rect Domain {get;private set;}
        public Vector2 Focus {get;private set;}
        public float Zoom {get;private set;}=1;
        public RealmAtlasView(Rect domain){Reset(domain);}
        public void Reset(Rect domain){Domain=domain;Focus=domain.center;Zoom=1;}
        public float Scale(Rect canvas)=>Mathf.Min(canvas.width/Domain.width,canvas.height/Domain.height)*Zoom;
        public Vector2 Project(Rect canvas,Vector2 p){float s=Scale(canvas);return canvas.center+new Vector2((p.x-Focus.x)*s,-(p.y-Focus.y)*s);}
        public Vector2 Unproject(Rect canvas,Vector2 p){float s=Scale(canvas);return Focus+new Vector2((p.x-canvas.center.x)/s,-(p.y-canvas.center.y)/s);}
        public Rect ScreenRect(Rect canvas,Rect domain){var a=Project(canvas,new Vector2(domain.xMin,domain.yMax));var b=Project(canvas,new Vector2(domain.xMax,domain.yMin));return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
        public Rect ScreenRect(Rect canvas)=>ScreenRect(canvas,Domain);
        public void Constrain(Rect canvas)
        {
            float s=Scale(canvas),hx=canvas.width/(2*s),hy=canvas.height/(2*s);
            Focus=new Vector2(hx*2>=Domain.width?Domain.center.x:Mathf.Clamp(Focus.x,Domain.xMin+hx,Domain.xMax-hx),hy*2>=Domain.height?Domain.center.y:Mathf.Clamp(Focus.y,Domain.yMin+hy,Domain.yMax-hy));
        }
        public void Pan(Rect canvas,Vector2 delta){if(!Finite(delta.x)||!Finite(delta.y))return;float s=Scale(canvas);Focus+=new Vector2(-delta.x/s,delta.y/s);Constrain(canvas);}
        public void ZoomAt(Rect canvas,Vector2 anchor,float factor){if(!Finite(factor)||factor<=0)return;Vector2 world=Unproject(canvas,anchor);Zoom=Mathf.Clamp(Zoom*factor,1,16);float s=Scale(canvas);Focus=world-new Vector2((anchor.x-canvas.center.x)/s,-(anchor.y-canvas.center.y)/s);Constrain(canvas);}
        public void Center(Rect canvas,Vector2 at){if(!Finite(at.x)||!Finite(at.y))return;Focus=at;Constrain(canvas);}
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
    }
    public readonly struct RealmAtlasNode
    {
        public readonly DemoArea Area;public readonly Vector2 Point;public readonly RealmAtlasKind Kind;public readonly string Name;public readonly int Realm;
        public RealmAtlasNode(DemoArea area,Vector2 point,RealmAtlasKind kind,string name,int realm=-1){Area=area;Point=point;Kind=kind;Name=name;Realm=realm;}
    }
    public readonly struct RealmAtlasEdge
    {
        public readonly DemoArea A,B;
        public RealmAtlasEdge(DemoArea a,DemoArea b){A=a;B=b;}
    }
    // The four non-contiguous kingdoms are schematic travel links, never
    // invented geographic coordinates. Only the continuous province has
    // real world metres. Unknown secrets/resources are absent from this data.
    public static class RealmAtlasData
    {
        public static Rect ProvinceDomain=>new Rect(RealmOpenWorldLayout.MinX,RealmOpenWorldLayout.MinZ,RealmOpenWorldLayout.MaxX-RealmOpenWorldLayout.MinX,RealmOpenWorldLayout.MaxZ-RealmOpenWorldLayout.MinZ);
        public static Rect RealmsDomain=>new Rect(0,0,1200,1000);
        public static Rect WideRealmsDomain=>new Rect(0,0,2400,800);
        public static Vector2 Island(int i,bool wide=false)=>wide?new Vector2(300+i*600,500):new Vector2(i%2==0?285:915,i<2?795:425);
        public static Vector2 Point(RealmAtlasNode n,bool wide){
            if(!wide)return n.Point;if(n.Realm>=0)return n.Point-Island(n.Realm)+Island(n.Realm,true);
            if(n.Area==DemoArea.Crossroads)return new Vector2(1200,735);
            return new Vector2(n.Point.x*2,130);
        }
        public static readonly RealmAtlasNode[] Nodes;
        public static readonly RealmAtlasEdge[] Edges;
        static RealmAtlasData(){
            var nodes=new List<RealmAtlasNode>(25);var edges=new List<RealmAtlasEdge>(24);
            void N(DemoArea a,Vector2 p,RealmAtlasKind k,string name,int realm=-1)=>nodes.Add(new RealmAtlasNode(a,p,k,name,realm));
            void E(DemoArea a,DemoArea b)=>edges.Add(new RealmAtlasEdge(a,b));
            N(DemoArea.Crossroads,new Vector2(600,610),RealmAtlasKind.Route,RealmLore.Region(0));
            for(int i=0;i<4;i++){
                var k=(Kingdom)i;Vector2 c=Island(i);var capital=(DemoArea)((int)DemoArea.EarthCapital+i);var region=(DemoArea)((int)DemoArea.AshSteppe+i);var dungeon=(DemoArea)((int)DemoArea.EarthDungeon+i);var first=(DemoArea)((int)DemoArea.SaltFord+i*2);var second=(DemoArea)((int)first+1);
                N(capital,c+new Vector2(-38,65),RealmAtlasKind.Capital,RealmRules.Capital(k),i);N(dungeon,c+new Vector2(142,62),RealmAtlasKind.Dungeon,RealmLore.Dungeon(k),i);
                N(region,c+new Vector2(0,-35),RealmAtlasKind.Region,RealmLore.Region(i+1),i);N(first,c+new Vector2(-132,-115),RealmAtlasKind.Town,RealmTowns.Names[i*2],i);N(second,c+new Vector2(132,-115),RealmAtlasKind.Town,RealmTowns.Names[i*2+1],i);
                E(DemoArea.Crossroads,capital);E(capital,region);E(capital,dungeon);E(region,first);E(region,second);E(first,second);
            }
            N(DemoArea.Town,new Vector2(180,105),RealmAtlasKind.Town,"Речная Гавань");N(DemoArea.Ruins,new Vector2(435,105),RealmAtlasKind.Dungeon,"Лунные руины");N(DemoArea.Forest,new Vector2(760,105),RealmAtlasKind.Region,"Берёзовая слобода");N(DemoArea.Vault,new Vector2(1020,105),RealmAtlasKind.Dungeon,"Янтарная обитель");E(DemoArea.Town,DemoArea.Ruins);E(DemoArea.Town,DemoArea.Forest);E(DemoArea.Forest,DemoArea.Vault);
            Nodes=nodes.ToArray();Edges=edges.ToArray();
        }
        public static bool TryNode(DemoArea area,out RealmAtlasNode node){foreach(var n in Nodes)if(n.Area==area){node=n;return true;}node=default;return false;}
        public static bool LocalAllowed(DemoArea area)=>area==DemoArea.Town||area==DemoArea.Forest||area==DemoArea.Crossroads||(int)area>=(int)DemoArea.EarthCapital&&(int)area<=(int)DemoArea.UndergroundCapital||(int)area>=(int)DemoArea.AshSteppe&&(int)area<=(int)DemoArea.RootMines||(int)area>=(int)DemoArea.SaltFord&&(int)area<=(int)DemoArea.HammerGarrison;
        public static Rect LocalDomain(DemoArea area){
            if(area==DemoArea.EarthCapital)return new Rect(-RealmEarthCapitalLayout.OuterHalfX,RealmEarthCapitalLayout.OuterSouth,RealmEarthCapitalLayout.OuterHalfX*2,RealmEarthCapitalLayout.OuterNorth-RealmEarthCapitalLayout.OuterSouth);
            if((int)area>=(int)DemoArea.EarthCapital&&(int)area<=(int)DemoArea.UndergroundCapital)return new Rect(-33,-31,66,62);
            if(RealmEarthMinorTownLayout.Applies(area))return new Rect(RealmEarthMinorTownLayout.West,RealmEarthMinorTownLayout.South,RealmEarthMinorTownLayout.Width,RealmEarthMinorTownLayout.Depth);
            if((int)area>=(int)DemoArea.SaltFord&&(int)area<=(int)DemoArea.HammerGarrison)return new Rect(-19,-21,38,42);
            if((int)area>=(int)DemoArea.Crossroads&&(int)area<=(int)DemoArea.RootMines)return new Rect(-24,-23,48,46);
            if(area==DemoArea.Forest)return new Rect(-21,-22,42,44);
            return new Rect(-35,-31,70,62);
        }
        public static RealmAtlasStatus Status(RealmAtlasNode n,DemoArea current,bool enlisted,int briefed,int fragments,int evidence,bool accepted,bool seal,bool completed,bool vaultUnlocked,bool amber)
        {
            if(n.Area==current)return RealmAtlasStatus.Current;
            if(n.Realm>=0){int bit=1<<n.Realm;
                if(n.Kind==RealmAtlasKind.Dungeon)return (fragments&bit)!=0?RealmAtlasStatus.Complete:(briefed&bit)!=0&&enlisted?RealmAtlasStatus.Available:RealmAtlasStatus.Locked;
                if(n.Kind==RealmAtlasKind.Region&&(evidence&bit)!=0)return RealmAtlasStatus.Complete;
                return enlisted?RealmAtlasStatus.Available:RealmAtlasStatus.Locked;
            }
            if(n.Area==DemoArea.Ruins)return seal?RealmAtlasStatus.Complete:accepted?RealmAtlasStatus.Available:RealmAtlasStatus.Locked;
            if(n.Area==DemoArea.Forest)return completed?RealmAtlasStatus.Available:RealmAtlasStatus.Locked;
            if(n.Area==DemoArea.Vault)return amber?RealmAtlasStatus.Complete:vaultUnlocked?RealmAtlasStatus.Available:RealmAtlasStatus.Locked;
            return RealmAtlasStatus.Known;
        }
    }
}
