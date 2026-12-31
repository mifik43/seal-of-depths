using System;
using System.Collections.Generic;
using UnityEngine;
namespace SealUnity
{
    // Presentation-only atlas. Map taps never enter zones, buy, reveal loot
    // or invoke travel. Each view is explicitly geographic or schematic.
    public sealed class RealmWorldMap
    {
        public RealmAtlasMode Mode {get;private set;}
        public RealmAtlasView View {get;private set;}
        Texture2D province,realms,local,castle,house,peak,arch,arrow,diamond;
        GameObject localRoot;DemoArea localArea;bool wideRealms,textureWide;
        readonly List<Bounds> walls=new List<Bounds>(180);
        readonly List<Rect> labelRects=new List<Rect>(32),markerRects=new List<Rect>(32);
        DemoInteractable[] localMarkers=Array.Empty<DemoInteractable>();
        GUIStyle text,heading,label,button,muted;
        int a=-1,b=-1;Vector2 lastA,lastB;bool waitRelease=true,mouseDragging;
        Vector2 mouseLast;
        Rect Domain(RealmAtlasMode mode,DemoArea area)=>mode==RealmAtlasMode.Province?RealmAtlasData.ProvinceDomain:mode==RealmAtlasMode.Realms?(wideRealms?RealmAtlasData.WideRealmsDomain:RealmAtlasData.RealmsDomain):RealmAtlasData.LocalDomain(area);
        static bool ProvinceAvailable(DemoBootstrap game)=>game.Stream&&game.Stream.Active;
        public void Open(DemoBootstrap game){SetMode(game.Area==DemoArea.EarthCapital?RealmAtlasMode.Local:ProvinceAvailable(game)?RealmAtlasMode.Province:RealmAtlasMode.Realms,game.Area);}
        void SetMode(RealmAtlasMode mode,DemoArea area){Mode=mode;View=new RealmAtlasView(Domain(mode,area));ResetContacts();}
        public void ResetContacts(){a=b=-1;waitRelease=true;mouseDragging=false;}
        public void Cycle(DemoBootstrap game){SetMode(NextMode(game),game.Area);}
        RealmAtlasMode NextMode(DemoBootstrap game)=>Mode==RealmAtlasMode.Realms?(ProvinceAvailable(game)?RealmAtlasMode.Province:RealmAtlasData.LocalAllowed(game.Area)?RealmAtlasMode.Local:RealmAtlasMode.Realms):Mode==RealmAtlasMode.Province&&RealmAtlasData.LocalAllowed(game.Area)?RealmAtlasMode.Local:RealmAtlasMode.Realms;
        string NextName(DemoBootstrap game){var next=NextMode(game);return next==RealmAtlasMode.Province?"Просторы":next==RealmAtlasMode.Local?"Местность":"Царства";}
        Vector2 HeroPoint(DemoBootstrap game,GameObject root){
            var p=game.Hero.transform.position;
            if(Mode==RealmAtlasMode.Province)return new Vector2(p.x,p.z);
            if(Mode==RealmAtlasMode.Local){if(root)p=root.transform.InverseTransformPoint(p);return new Vector2(p.x,p.z);}
            if(RealmAtlasData.TryNode(game.Area,out var n))return RealmAtlasData.Point(n,wideRealms);
            // Earth's roaming province is an area, not another city on the
            // route graph. The exact coordinate is shown in Province mode.
            return RealmAtlasData.Island(0,wideRealms);
        }
        public void Zoom(RealmAtlasLayout l,float factor){View?.ZoomAt(l.Canvas,l.Canvas.center,factor);}
        public void Center(RealmAtlasLayout l,DemoBootstrap game,GameObject root){if(View!=null){if(View.Zoom<2)View.ZoomAt(l.Canvas,l.Canvas.center,2);View.Center(l.Canvas,HeroPoint(game,root));}}
        static bool Live(Touch t)=>t.phase!=TouchPhase.Ended&&t.phase!=TouchPhase.Canceled;
        static Vector2 Logical(Vector2 p,Rect safe,float scale)=>new Vector2((p.x-safe.x)/scale,(safe.yMax-p.y)/scale);
        public void TouchFrame(Touch[] frame,Rect safe,float scale,RealmAtlasLayout layout)
        {
            if(View==null)return;if(waitRelease){if(frame.Length==0)waitRelease=false;return;}
            bool Find(int id,out Vector2 pos){foreach(var t in frame)if(t.fingerId==id&&Live(t)&&t.phase!=TouchPhase.Began){pos=Logical(t.position,safe,scale);return true;}pos=Vector2.zero;return false;}
            int oldCount=(a>=0?1:0)+(b>=0?1:0);
            if(!Find(a,out var posA))a=-1;if(!Find(b,out var posB))b=-1;
            bool began=false;
            foreach(var t in frame){if(t.phase!=TouchPhase.Began)continue;var p=Logical(t.position,safe,scale);if(!layout.Canvas.Contains(p))continue;
                if(a<0){a=t.fingerId;posA=lastA=p;began=true;}else if(b<0){b=t.fingerId;posB=lastB=p;began=true;}
            }
            int n=(a>=0?1:0)+(b>=0?1:0);
            if(!began&&n==oldCount){
                if(n==2){var old=(lastA+lastB)*.5f;var now=(posA+posB)*.5f;float d0=Vector2.Distance(lastA,lastB),d1=Vector2.Distance(posA,posB);View.Pan(layout.Canvas,now-old);if(d0>8&&d1>8)View.ZoomAt(layout.Canvas,now,d1/d0);}
                else if(a>=0)View.Pan(layout.Canvas,posA-lastA);else if(b>=0)View.Pan(layout.Canvas,posB-lastB);
            }
            if(a>=0)lastA=posA;if(b>=0)lastB=posB;
        }
        void DesktopInput(Rect canvas)
        {
            var e=Event.current;if(e==null||View==null)return;var p=e.mousePosition;
            if(e.type==EventType.ScrollWheel&&canvas.Contains(p)){View.ZoomAt(canvas,p,e.delta.y<0?1.18f:1/1.18f);e.Use();}
            else if(e.type==EventType.MouseDown&&e.button==0&&canvas.Contains(p)){mouseDragging=true;mouseLast=p;e.Use();}
            else if(e.type==EventType.MouseDrag&&mouseDragging){View.Pan(canvas,p-mouseLast);mouseLast=p;e.Use();}
            else if(e.type==EventType.MouseUp&&mouseDragging){mouseDragging=false;e.Use();}
            else if(e.type==EventType.MouseLeaveWindow)mouseDragging=false;
        }
        static void Destroy(Texture2D t){if(t)UnityEngine.Object.Destroy(t);}
        public void Dispose(){Destroy(province);Destroy(realms);Destroy(local);Destroy(castle);Destroy(house);Destroy(peak);Destroy(arch);Destroy(arrow);Destroy(diamond);}
        Texture2D Bake(RealmAtlasMode mode,DemoArea area,Kingdom kingdom){var pixels=RealmAtlasRaster.Bake(mode,area,kingdom,out int w,out int h,mode==RealmAtlasMode.Realms&&wideRealms);var t=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Original atlas "+mode,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};t.SetPixels32(pixels);t.Apply(false,true);return t;}
        Texture2D Background(DemoBootstrap game,GameObject root){
            if(Mode==RealmAtlasMode.Province){if(!province)province=Bake(Mode,game.Area,game.LocalRealm);return province;}
            if(Mode==RealmAtlasMode.Realms){if(!realms||textureWide!=wideRealms){Destroy(realms);realms=Bake(Mode,game.Area,game.LocalRealm);textureWide=wideRealms;}return realms;}
            if(!local||localArea!=game.Area||localRoot!=root){Destroy(local);local=Bake(Mode,game.Area,game.LocalRealm);localArea=game.Area;localRoot=root;walls.Clear();localMarkers=Array.Empty<DemoInteractable>();
                if(root){localMarkers=root.GetComponentsInChildren<DemoInteractable>();foreach(var c in root.GetComponentsInChildren<BoxCollider>()){
                    if(c.isTrigger||c.GetComponentInParent<DemoEnemy>()||c.GetComponentInParent<DemoInteractable>())continue;var bb=c.bounds;
                    if(bb.size.y<1.1f||Mathf.Max(bb.size.x,bb.size.z)>60||Mathf.Min(bb.size.x,bb.size.z)<.25f)continue;
                    if(walls.Count<180){bb.center=root.transform.InverseTransformPoint(bb.center);walls.Add(bb);}
                }}
            }return local;
        }
        static Texture2D Icon(string name,int kind){const int n=24;var data=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=(x+.5f)/n,v=(y+.5f)/n;bool ink=kind==0?(u>.16f&&u<.84f&&v>.16f&&v<.67f)||(v>.62f&&v<.90f&&(u>.12f&&u<.30f||u>.41f&&u<.59f||u>.70f&&u<.88f)):
                kind==1?(u>.22f&&u<.78f&&v>.13f&&v<.53f)||(v>=.47f&&v<=.89f&&Mathf.Abs(u-.5f)<(.90f-v)*.94f):
                kind==2?v>.14f&&v<.87f&&Mathf.Abs(u-.5f)<(.90f-v)*.65f:
                kind==3?u>.14f&&u<.86f&&v>.10f&&v<.62f&&!(u>.34f&&u<.66f&&v<.49f)||Vector2.Distance(new Vector2(u,v),new Vector2(.5f,.62f))<.36f&&v>.52f:
                kind==4?v>.12f&&v<.93f&&Mathf.Abs(u-.5f)<(.96f-v)*.43f&&!(v<.36f&&Mathf.Abs(u-.5f)<(.36f-v)*.36f):
                Mathf.Abs(u-.5f)+Mathf.Abs(v-.5f)<.42f;
            data[y*n+x]=new Color32(255,255,255,ink?(byte)255:(byte)0);
        }var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};t.SetPixels32(data);t.Apply(false,true);return t;}
        void Styles(float font,float mapFont){if(text==null){text=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft};heading=new GUIStyle(text){fontStyle=FontStyle.Bold};label=new GUIStyle(text){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};button=new GUIStyle(label);muted=new GUIStyle(text);}
            text.fontSize=muted.fontSize=button.fontSize=Mathf.RoundToInt(font);label.fontSize=Mathf.RoundToInt(mapFont);heading.fontSize=Mathf.RoundToInt(font*1.25f);
            text.normal.textColor=new Color(.91f,.86f,.72f);heading.normal.textColor=new Color(.97f,.84f,.47f);label.normal.textColor=Color.white;button.normal.textColor=new Color(.98f,.90f,.67f);muted.normal.textColor=new Color(.69f,.79f,.75f);
            if(!castle){castle=Icon("Atlas capital",0);house=Icon("Atlas town",1);peak=Icon("Atlas relief",2);arch=Icon("Atlas dungeon",3);arrow=Icon("Atlas hero",4);diamond=Icon("Atlas quest",5);}
        }
        static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        static void Line(Vector2 a,Vector2 b,float width,Color color){var d=b-a;if(d.sqrMagnitude<.001f)return;var old=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);Fill(new Rect(a.x,a.y-width*.5f,d.magnitude,width),color);GUI.matrix=old;}
        static string Fit(string s,GUIStyle style,float width){if(style.CalcSize(new GUIContent(s)).x<=width)return s;int n=s.Length;while(n>1&&style.CalcSize(new GUIContent(s.Substring(0,n)+"…")).x>width)n--;return s.Substring(0,n)+"…";}
        void Label(Rect r,string value,GUIStyle style){GUI.Label(r,Fit(value,style,r.width),style);}
        void Button(Rect r,string value,HudAction action,bool touch,Action<HudAction> dispatch){Fill(r,new Color(.12f,.25f,.28f,.98f));Fill(new Rect(r.x,r.y,r.width,2),new Color(.74f,.60f,.32f));Label(r,value,button);if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))dispatch(action);}
        Texture2D MarkerTexture(RealmAtlasKind k)=>k==RealmAtlasKind.Capital?castle:k==RealmAtlasKind.Town?house:k==RealmAtlasKind.Region?peak:k==RealmAtlasKind.Dungeon?arch:diamond;
        static Color StatusColor(RealmAtlasStatus s)=>s==RealmAtlasStatus.Locked?new Color(.55f,.57f,.55f):s==RealmAtlasStatus.Complete?new Color(.52f,.94f,.57f):s==RealmAtlasStatus.Current?new Color(.30f,.98f,1):new Color(1,.83f,.43f);
        void Mark(Rect canvas,Vector2 p,RealmAtlasKind k,RealmAtlasStatus s,float size){
            if(!canvas.Contains(p))return;var old=GUI.color;var marker=new Rect(p.x-size*.62f,p.y-size*.62f,size*1.24f,size*1.24f);markerRects.Add(marker);Fill(marker,new Color(.07f,.12f,.12f,.88f));GUI.color=StatusColor(s);GUI.DrawTexture(new Rect(p.x-size*.5f,p.y-size*.5f,size,size),MarkerTexture(k));GUI.color=old;
            if(s==RealmAtlasStatus.Locked){Line(p+new Vector2(-size*.37f,size*.39f),p+new Vector2(size*.37f,-size*.39f),2,new Color(.96f,.72f,.55f));}
        }
        void Name(Rect canvas,Vector2 p,string name,float size,bool above=false,bool force=false){
            if(!canvas.Contains(p))return;float h=label.fontSize*1.42f,w=Mathf.Min(canvas.width-4,label.CalcSize(new GUIContent(name)).x+10);var r=new Rect(Mathf.Clamp(p.x-w*.5f,2,canvas.width-w-2),Mathf.Clamp(above?p.y-size*.72f-h:p.y+size*.72f,2,canvas.height-h-2),w,h);
            if(!force){bool Overlap(Rect candidate){foreach(var prior in labelRects)if(candidate.Overlaps(prior))return true;foreach(var marker in markerRects)if(candidate.Overlaps(marker))return true;return false;}
                if(Overlap(r)){r.y=Mathf.Clamp(above?p.y+size*.72f:p.y-size*.72f-h,2,canvas.height-h-2);if(Overlap(r))return;}}
            labelRects.Add(r);Fill(r,new Color(.07f,.12f,.12f,.82f));Label(r,name,label);
        }
        void Hero(Rect canvas,Vector2 p,float size,float yaw,string name){if(!canvas.Contains(p))return;var old=GUI.matrix;var c=GUI.color;GUIUtility.RotateAroundPivot(yaw,p);GUI.color=new Color(.39f,1,.96f);GUI.DrawTexture(new Rect(p.x-size*.58f,p.y-size*.58f,size*1.16f,size*1.16f),arrow);GUI.matrix=old;GUI.color=c;if(!string.IsNullOrEmpty(name))Name(canvas,p,name,size,true,true);}
        void DrawProvince(Rect canvas,DemoBootstrap game,float size){
            foreach(var s in RealmOpenWorldLayout.Sites){var pos=View.Project(canvas,new Vector2(s.X,0));var kind=s.Area==DemoArea.EarthCapital?RealmAtlasKind.Capital:s.Area==DemoArea.AshSteppe?RealmAtlasKind.Region:RealmAtlasKind.Town;var status=game.Area==s.Area?RealmAtlasStatus.Current:RealmAtlasStatus.Known;Mark(canvas,pos,kind,status,size);Name(canvas,pos,s.Name,size,s.Area==DemoArea.HoneyOutpost||s.Area==DemoArea.EarthCapital);}
        }
        RealmAtlasStatus Status(RealmAtlasNode n,DemoBootstrap g){int briefed=0,fragments=0,evidence=0;for(int i=0;i<4;i++){var k=(Kingdom)i;if(g.Campaign.Briefed(k))briefed|=1<<i;if(g.Campaign.HasFragment(k))fragments|=1<<i;if(g.Campaign.HasEvidence(k))evidence|=1<<i;}var p=g.Progress;return RealmAtlasData.Status(n,g.Area,p.Enlisted,briefed,fragments,evidence,p.Accepted,p.SealFound,p.Completed,p.VaultUnlocked,p.AmberFound);}
        void DrawRealms(Rect canvas,DemoBootstrap game,float size){
            bool Show(RealmAtlasNode n)=>View.Zoom>=1.35f||n.Kind!=RealmAtlasKind.Town||n.Realm<0||n.Area==game.Area;
            foreach(var e in RealmAtlasData.Edges)if(RealmAtlasData.TryNode(e.A,out var aNode)&&RealmAtlasData.TryNode(e.B,out var bNode)&&Show(aNode)&&Show(bNode)){
                var pa=View.Project(canvas,RealmAtlasData.Point(aNode,wideRealms));var pb=View.Project(canvas,RealmAtlasData.Point(bNode,wideRealms));var s=Status(bNode,game);Line(pa,pb,Mathf.Max(1.3f,size*.10f),s==RealmAtlasStatus.Locked?new Color(.49f,.49f,.44f,.65f):new Color(.93f,.77f,.43f,.85f));}
            foreach(var n in RealmAtlasData.Nodes)if(Show(n)){var pos=View.Project(canvas,RealmAtlasData.Point(n,wideRealms));Mark(canvas,pos,n.Kind,Status(n,game),size);}
            for(int i=0;i<4;i++){Vector2 pos=View.Project(canvas,RealmAtlasData.Island(i,wideRealms)+new Vector2(0,135));if(canvas.Contains(pos))Name(canvas,pos,RealmRules.Name((Kingdom)i),0,true);}
            foreach(var n in RealmAtlasData.Nodes)if(Show(n)){var pos=View.Project(canvas,RealmAtlasData.Point(n,wideRealms));var s=Status(n,game);if(n.Area==game.Area||n.Realm<0||View.Zoom>=1.55f||n.Kind==RealmAtlasKind.Capital||n.Kind==RealmAtlasKind.Route||n.Kind==RealmAtlasKind.Region||n.Kind==RealmAtlasKind.Dungeon&&s!=RealmAtlasStatus.Locked)Name(canvas,pos,n.Name,size,false,n.Area==game.Area);}
        }
        bool IsGate(DemoInteraction a)=>a==DemoInteraction.ToCapital||a==DemoInteraction.ToTown||a==DemoInteraction.ToRegion||a==DemoInteraction.ToMinorTown||a==DemoInteraction.ToRealmDungeon||a==DemoInteraction.ToRuins||a==DemoInteraction.ToForest||a==DemoInteraction.ToVault||a==DemoInteraction.ToEarthProvince;
        static bool GateOpen(DemoInteractable m,DemoBootstrap g){var p=g.Progress;switch(m.action){case DemoInteraction.ToRuins:return p.Accepted;case DemoInteraction.ToForest:return p.Completed;case DemoInteraction.ToVault:return p.VaultUnlocked;case DemoInteraction.ToRealmDungeon:return p.Enlisted&&g.Campaign.Briefed(m.targetRealm);case DemoInteraction.ToEarthProvince:case DemoInteraction.ToCapital:case DemoInteraction.ToRegion:case DemoInteraction.ToMinorTown:return p.Enlisted;default:return true;}}
        void DrawLocal(Rect canvas,DemoBootstrap game,GameObject root,float size){
            foreach(var b in walls){var r=View.ScreenRect(canvas,new Rect(b.center.x-b.size.x*.5f,b.center.z-b.size.z*.5f,b.size.x,b.size.z));Fill(r,new Color(.20f,.19f,.15f,.9f));Fill(new Rect(r.x+1,r.y+1,Mathf.Max(0,r.width-2),Mathf.Max(0,r.height-2)),new Color(.68f,.53f,.34f,.93f));}
            if(root)foreach(var m in localMarkers){if(!m||!m.gameObject.activeInHierarchy||m.Opened)continue;bool gate=IsGate(m.action),quest=m.action==DemoInteraction.Guide||m.action==DemoInteraction.Recruit||m.action==DemoInteraction.HuntingBoard||m.action==DemoInteraction.TownErrand;
                // Only publicly visible doors and known quest-givers. Hidden
                // evidence, treasure, secret traps and resources remain absent.
                if(!gate&&!quest)continue;var p=root.transform.InverseTransformPoint(m.transform.position);var pos=View.Project(canvas,new Vector2(p.x,p.z));Mark(canvas,pos,gate?RealmAtlasKind.Dungeon:RealmAtlasKind.Quest,gate&&!GateOpen(m,game)?RealmAtlasStatus.Locked:RealmAtlasStatus.Available,size*.8f);if(View.Zoom>=2.1f){
                    string caption=gate&&game.Area!=DemoArea.EarthCapital?"Врата":m.caption;
                    if(game.Area==DemoArea.EarthCapital){
                        if(m.action==DemoInteraction.ToRealmDungeon)caption="ПРВ-1 · "+m.caption;
                        else if(m.action==DemoInteraction.ToRegion)caption=(m.regionIndex==1?"ПРТ-2 · ":"ПРТ-3 · ")+m.caption;
                        else if(m.action==DemoInteraction.ToTown)caption="ПРТ-4 · "+m.caption;
                        else if(m.action==DemoInteraction.ToCapital)caption="Ц"+(int)m.targetRealm+" · "+m.caption;
                    }
                    Name(canvas,pos,caption,size*.8f);
                }}
            // Reserved Earth sites are public planning labels, not extra
            // interactables, discovered secrets, or fabricated portals.
            if(game.Area==DemoArea.EarthCapital&&View.Zoom>=2.1f){
                foreach(var plot in RealmEarthCapitalLayout.Plots){
                    switch(plot.Id){
                        case "АРХ":case "ПОР":case "ПАК":case "МД":case "МД-В":case "СК-1":case "СК-2":case "ПЩ-1":case "ПЩ-2":case "ВОД-П":case "ПЗ-1":case "ПЛ-1":case "ПРВ-ПЛ":case "СТРАХ":case "ОП":
                            var pos=View.Project(canvas,new Vector2(plot.X,plot.Z));if(canvas.Contains(pos))Name(canvas,pos,plot.Id+" · "+plot.Name+(plot.Id=="ПЛ-1"||plot.Id=="ПРВ-ПЛ"?"":" (план)"),size*.65f);break;
                    }
                }
                // At high zoom show the individual reserved water/guard markers,
                // not additional interaction dots or gameplay targets.
                if(View.Zoom>=3f)foreach(var mark in RealmEarthCapitalLayout.PlannedMarkers){var at=View.Project(canvas,new Vector2(mark.X,mark.Z));if(canvas.Contains(at))Name(canvas,at,mark.Id+" · "+mark.Name+" (план)",size*.65f);}
                for(int j=0;j<RealmEarthCapitalLayout.RiverGates.Length;j++){
                    var q=RealmEarthCapitalLayout.RiverGates[j];var pos=View.Project(canvas,new Vector2(q.X,q.Z));if(canvas.Contains(pos))Name(canvas,pos,"РСТ-"+(j+1)+" · речной створ",size*.65f);
                }
            }
            if(root)foreach(var e in game.VisibleEnemies())if(e.Boss){var p=root.transform.InverseTransformPoint(e.transform.position);var at=View.Project(canvas,new Vector2(p.x,p.z));Mark(canvas,at,RealmAtlasKind.Quest,RealmAtlasStatus.Available,size);Name(canvas,at,e.Title,size);}
        }
        public void Draw(RealmAtlasLayout layout,DemoBootstrap game,GameObject root,float width,float height,bool touch,Action<HudAction> dispatch){
            if(View==null)Open(game);
            if(Mode==RealmAtlasMode.Realms){bool want=layout.Canvas.width/layout.Canvas.height>1.8f;if(wideRealms!=want){wideRealms=want;View.Reset(Domain(Mode,game.Area));ResetContacts();}}
            Styles(layout.Font,layout.MapFont);View.Constrain(layout.Canvas);if(!touch)DesktopInput(layout.Canvas);
            Fill(new Rect(0,0,width,height),new Color(.035f,.09f,.105f,.99f));
            Label(layout.Header,Mode==RealmAtlasMode.Province?"ЗЕМНЫЕ ПРОСТОРЫ":Mode==RealmAtlasMode.Realms?"СХЕМА ЦАРСТВ":game.AreaName,heading);
            Button(layout.Close,"×",HudAction.Map,touch,dispatch);Button(layout.Mode,NextName(game),HudAction.AtlasMode,touch,dispatch);Button(layout.Minus,"−",HudAction.AtlasZoomOut,touch,dispatch);Button(layout.Plus,"+",HudAction.AtlasZoomIn,touch,dispatch);Button(layout.Center,"К герою",HudAction.AtlasCenter,touch,dispatch);
            Fill(layout.Canvas,new Color(.08f,.16f,.19f));GUI.BeginGroup(layout.Canvas);var canvas=new Rect(0,0,layout.Canvas.width,layout.Canvas.height);labelRects.Clear();markerRects.Clear();
            GUI.DrawTexture(View.ScreenRect(canvas),Background(game,root));float size=Mathf.Max(12,layout.MapFont*1.16f);
            if(Mode==RealmAtlasMode.Province)DrawProvince(canvas,game,size);else if(Mode==RealmAtlasMode.Realms)DrawRealms(canvas,game,size);else DrawLocal(canvas,game,root,size);
            var hero=View.Project(canvas,HeroPoint(game,root));Hero(canvas,hero,size,Mode==RealmAtlasMode.Realms?0:game.Hero.transform.eulerAngles.y,Mode==RealmAtlasMode.Realms?null:"Ты здесь");
            GUI.EndGroup();Line(new Vector2(layout.Canvas.xMin,layout.Canvas.yMin),new Vector2(layout.Canvas.xMax,layout.Canvas.yMin),2,new Color(.79f,.70f,.46f));
            if(!layout.Compact)Label(layout.Info,Mode==RealmAtlasMode.Province?"1,66 × 0,51 км · рельеф и дороги":Mode==RealmAtlasMode.Realms?"Схема связей · "+game.AreaName+" · Печать "+game.Campaign.Parts+"/4":game.Area==DemoArea.EarthCapital?"Златовенец · 460 × 380 м · известные входы":"План местности · известные входы",text);
            Label(layout.StatusLegend,"Бирюза: ты · серый: закрыто · зелёный: выполнено",muted);
            var legend=layout.Legend;float lw=legend.width/4,ls=Mathf.Min(legend.height*.82f,layout.Font*1.3f);
            void LegendItem(int i,Texture2D icon,string value){var old=GUI.color;GUI.color=StatusColor(RealmAtlasStatus.Known);GUI.DrawTexture(new Rect(legend.x+i*lw,legend.center.y-ls*.5f,ls,ls),icon);GUI.color=old;Label(new Rect(legend.x+i*lw+ls+3,legend.y,lw-ls-5,legend.height),value,muted);}
            LegendItem(0,castle,"Город");LegendItem(1,peak,"Область");LegendItem(2,arch,"Врата");LegendItem(3,diamond,"Задание");
            var zoomRect=new Rect(layout.Center.xMax+6,layout.Center.y,Mathf.Max(1,width-layout.Center.xMax-14),layout.Center.height);if(!layout.Compact)Label(zoomRect,"×"+View.Zoom.ToString("0.0"),muted);
        }
    }
}
