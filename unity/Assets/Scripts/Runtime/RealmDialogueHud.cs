using UnityEngine;
using System.Collections.Generic;

namespace SealUnity
{
    // Layout in the same safe-area logical canvas as the mobile HUD. Physical
    // target sizes and font sizes are independent of device density/aspect.
    public readonly struct RealmDialogueLayout
    {
        public readonly Rect Footer,Speaker,Subtitle,Reply,Back,Close,Air;
        public readonly float BodyFont,HeadingFont,ButtonFont;
        public RealmDialogueLayout(float w,float h,float scale)
        {
            float s=Mathf.Max(.2f,scale),width=w*s,height=h*s,shortSide=Mathf.Min(width,height);
            float margin=Mathf.Max(6,shortSide*.023f),gap=Mathf.Max(5,shortSide*.014f);
            float actionH=Mathf.Max(44,shortSide*.071f),topH=actionH;
            BodyFont=Mathf.Clamp(shortSide*.023f,15,23)/s;
            HeadingFont=Mathf.Clamp(shortSide*.027f,18,28)/s;
            ButtonFont=Mathf.Clamp(shortSide*.023f,15,22)/s;
            float headerH=Mathf.Max(27,HeadingFont*s+10);
            bool stacked=width<height*.98f||width<480;
            float footerH=Mathf.Max(stacked?headerH+actionH+100+3*gap:headerH+90+2*gap,height*(stacked?.30f:.27f));
            footerH=Mathf.Min(footerH,height-margin-topH-2*gap);
            float y=height-footerH;
            Rect R(float x,float b,float a,float d)=>new Rect(x/s,b/s,a/s,d/s);
            Footer=R(0,y,width,footerH);
            Close=R(width-margin-Mathf.Max(92,actionH*1.65f),margin,Mathf.Max(92,actionH*1.65f),topH);
            Air=R(margin,margin,Mathf.Max(86,actionH*1.8f),topH);
            float replyW=stacked?Mathf.Max(112,width-margin*2-44-gap):Mathf.Clamp(width*.265f,145,310);
            float textW=stacked?width-margin*2:width-margin*2-replyW-gap;
            Speaker=R(margin,y+gap,textW,headerH);
            float replyY=height-margin-actionH;
            float subtitleHeight=(stacked?replyY-gap:height-margin)-(Speaker.yMax*s+gap);
            Subtitle=R(margin,Speaker.yMax*s+gap,textW,Mathf.Max(1,subtitleHeight));
            Reply=R(width-margin-replyW,replyY,replyW,actionH);
            Back=stacked?R(margin,replyY,44,actionH):R(Reply.x*s,replyY-actionH-gap,replyW,actionH);
        }
        public HudAction Hit(Vector2 p,bool back)
        {
            if(Close.Contains(p))return HudAction.DialogueClose;
            if(Reply.Contains(p))return HudAction.DialogueNext;
            if(back&&Back.Contains(p))return HudAction.DialogueBack;
            return HudAction.Blocked;
        }
    }

    // One local conversation, no new quest state. Only the original NPC
    // interaction commits rewards/acceptance; the initial offer is read-only.
    public sealed class RealmDialogueHud
    {
        DemoInteractable target;
        DemoArea area;
        int slot;
        string speaker,text,reply;
        bool committed,painted;
        float readyAt,oldWidth,oldHeight,oldScale;
        int page;
        List<string> pages;
        Texture2D fade;
        GUIStyle nameStyle,textStyle,buttonStyle,smallStyle;
        public bool Open=>target!=null;
        public static bool Handles(DemoInteraction type)=>type==DemoInteraction.Guide||type==DemoInteraction.Recruit||type==DemoInteraction.TownErrand||type==DemoInteraction.SenateChoice||type==DemoInteraction.CitizenTalk;
        public static bool Safe(bool combat,bool defeated,bool flying,bool swimming,bool grounded,bool submerged,float air)
            =>!combat&&!defeated&&!flying&&!swimming&&grounded&&(!submerged||air>5);
        static bool Legal(DemoBootstrap g,DemoInteractable item)
        {
            if(!g||!g.Hero||!item||!item.gameObject.activeInHierarchy||g.CreationOpen||!Handles(item.action))return false;
            var hero=g.Hero;
            if(!Safe(g.InCombatZone,g.Progress.Defeated,hero.Flying,hero.Swimming,hero.Body.isGrounded,g.InWater&&hero.transform.position.y<4.2f,hero.Air))return false;
            Vector3 delta=hero.transform.position-item.transform.position;
            if(new Vector2(delta.x,delta.z).magnitude>2.8f||Vector3.Distance(hero.AimOrigin,item.transform.position)>4.4f||
                !g.ClearSight(hero.AimOrigin,item.transform.position+Vector3.up*.8f,hero.transform,item.transform))return false;
            switch(item.action){
                case DemoInteraction.Guide:return g.Area==DemoArea.Town;
                case DemoInteraction.CitizenTalk:return RealmEarthNewResidents.KnownInArea(item.npcId,g.Area);
                case DemoInteraction.Recruit:return (int)item.targetRealm>=0&&(int)item.targetRealm<=3&&(g.Area==DemoArea.Crossroads||g.IsCapital&&g.LocalRealm==item.targetRealm);
                case DemoInteraction.TownErrand:return g.IsMinorTown&&g.CurrentTown==item.townIndex&&item.npcIndex>=0&&item.npcIndex<RealmTowns.Population(item.townIndex);
                case DemoInteraction.SenateChoice:return g.Area==DemoArea.EarthCapital&&(int)item.senateParty>=(int)SenateParty.PeaceWithKron&&(int)item.senateParty<=(int)SenateParty.ReturnEmperor;
                default:return false;
            }
        }
        public static void Describe(DemoProgress p,RealmCampaign campaign,TownErrands errands,DemoArea area,DemoInteractable item,out string speaker,out string text,out string reply)
        {
            speaker="";text="";reply="Продолжить";
            switch(item.action){
                case DemoInteraction.Guide:
                    speaker="Арина";
                    if(p.AmberFound&&!p.AmberDelivered){text="Янтарная реликвия найдена. Верни её Арине.";reply="Вернуть янтарь";}
                    else if(p.Accepted&&p.SealFound&&!p.Completed){text="Древняя печать найдена. Награда — 30 монет.";reply="Передать печать";}
                    else if(!p.Accepted){text="За мостом древние руины. Найди печать в реликварии.";reply="Принять поручение";}
                    else text=p.Completed?"Исследуй Берёзовую слободу. За южной аркой новый путь.":"Ищи реликварий в конце руин.";
                    break;
                case DemoInteraction.Recruit:
                    var realm=item.targetRealm;speaker=RealmLore.Recruiter(realm);
                    if(area==DemoArea.Crossroads){
                        if(realm!=p.Character.Origin)text="Ты уже выбрал другое царство. Ищи своего посланца.";
                        else{ text="Твоя столица — "+RealmRules.Capital(realm)+". "+(!p.Enlisted?"Присяга и 15 монет на дорогу.":"Отправляйся в столицу.");reply=p.Enlisted?"В столицу":"Принять присягу";}
                    }else if(!p.Enlisted)text="Сначала прими присягу на Перекрёстке.";
                    else if(campaign.HasFragment(realm))text="Фрагмент у тебя. Печать "+campaign.Parts+"/4.";
                    else{ text=RealmLore.Briefing(realm);if(!campaign.Briefed(realm))reply="Принять приказ";}
                    break;
                case DemoInteraction.TownErrand:
                    var resident=RealmTowns.Resident(item.townIndex,item.npcIndex);
                    speaker=resident.Name;
                    int status=errands.Status(item.townIndex,item.npcIndex);
                    if(status==2)text="Доброе дело не забудется.";
                    else{
                        text=resident.Story+" Принеси "+RealmEconomy.Catalog[resident.Material].Name+" ×"+resident.Amount+".";
                        if(status==0)reply="Принять поручение";
                        else if(p.Inventory.TryGetValue(resident.Material,out int amount)&&amount>=resident.Amount){reply="Передать материалы";text+=" Награда "+resident.Reward+" марок.";}
                    }
                    break;
                case DemoInteraction.CitizenTalk:
                    if(RealmEarthNewResidents.KnownInArea(item.npcId,area))RealmEarthNewResidents.Describe(item.npcId,out speaker,out text);
                    break;
                case DemoInteraction.SenateChoice:
                    speaker=RealmEarthNpcRoster.EnvoyName((int)item.senateParty);
                    string party=item.senateParty==SenateParty.PeaceWithKron?"Мир с Кроном":item.senateParty==SenateParty.Victory?"Война до конца":"Вернуть Императора";
                    if(!campaign.SealComplete)text="Сначала собери четыре законных фрагмента Печати.";
                    else if(campaign.Party!=SenateParty.None)text="Сторона уже выбрана.";
                    else{text="Сторона: "+party+". Выбор окончательный.";reply="Поддержать сторону";}
                    break;
            }
        }
        public bool TryOpen(DemoBootstrap g,DemoInteractable item)
        {
            if(!item||!Handles(item.action))return false;
            if(!Legal(g,item)){g.SetMessage("Подойди ближе и остановись в безопасном месте с достаточным запасом воздуха.");return true;}
            target=item;area=g.Area;slot=g.ActiveSlot;committed=false;
            Describe(g.Progress,g.Campaign,g.Errands,area,item,out speaker,out text,out reply);
            ResetPages();g.Hero.ClearInput();Cursor.lockState=CursorLockMode.None;
            return true;
        }
        public bool Validate(DemoBootstrap g)=>Open&&g.ActiveSlot==slot&&g.Area==area&&Legal(g,target);
        void ResetPages(){pages=null;page=0;painted=false;readyAt=Time.unscaledTime+.20f;}
        public void Close(){target=null;pages=null;page=0;painted=false;committed=false;}
        public void Destroy(){if(fade)UnityEngine.Object.Destroy(fade);}
        public void Dispatch(DemoBootstrap g,HudAction action)
        {
            if(!Open)return;
            if(action==HudAction.DialogueClose){Close();g.Hero.ClearInput();return;}
            if(!Validate(g)){Close();g.Hero.ClearInput();return;}
            if(!painted||Time.unscaledTime<readyAt)return;
            if(action==HudAction.DialogueBack&&page>0){page--;readyAt=Time.unscaledTime+.12f;return;}
            if(action!=HudAction.DialogueNext)return;
            if(page+1<pages.Count){page++;readyAt=Time.unscaledTime+.12f;return;}
            if(committed){Close();g.Hero.ClearInput();return;}
            Describe(g.Progress,g.Campaign,g.Errands,area,target,out var nowSpeaker,out var nowText,out var nowReply);
            if(nowSpeaker!=speaker||nowText!=text||nowReply!=reply){speaker=nowSpeaker;text=nowText;reply=nowReply;ResetPages();return;}
            // One callback only; existing Interact owns all state checks,
            // rewards, saving and transitions. Do not retry on close/next.
            committed=true;string before=g.Message;
            g.Interact(target);
            if(g.Message!=before)g.Hud.RecordDialogue(g.Message);
            if(g.Area!=area||!Validate(g)){Close();g.Hero.ClearInput();return;}
            string prefix=speaker+": ";
            text=(g.Message??"").StartsWith(prefix,System.StringComparison.Ordinal)?g.Message.Substring(prefix.Length):g.Message;
            if(string.IsNullOrWhiteSpace(text))text=nowText;
            reply="Продолжить";ResetPages();
        }
        void Styles()
        {
            if(nameStyle!=null)return;
            nameStyle=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft,wordWrap=true};
            textStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.UpperLeft,wordWrap=true,richText=false};
            buttonStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,fontStyle=FontStyle.Bold};
            smallStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            nameStyle.normal.textColor=new Color(.97f,.78f,.43f);
            textStyle.normal.textColor=new Color(.97f,.96f,.93f);
            buttonStyle.normal.textColor=new Color(1,.93f,.77f);
            smallStyle.normal.textColor=new Color(.87f,.95f,1);
            fade=new Texture2D(1,32,TextureFormat.RGBA32,false){name="Dialogue shade",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            for(int i=0;i<32;i++)fade.SetPixel(0,i,new Color(.025f,.045f,.06f,Mathf.Lerp(.91f,.40f,i/31f)));
            fade.Apply(false,true);
        }
        static void Fill(Rect r,Color color){Color before=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=before;}
        public HudAction Hit(Vector2 p,float w,float h,float scale)
        {
            // Never activate a control at a stale orientation or before the
            // corresponding text/page is actually painted.
            var l=new RealmDialogueLayout(w,h,scale);
            if(l.Close.Contains(p))return HudAction.DialogueClose;
            if(!painted||oldWidth!=w||oldHeight!=h||oldScale!=scale)return HudAction.Blocked;
            return l.Hit(p,page>0);
        }
        void Button(DemoBootstrap g,Rect r,string caption,HudAction action,bool touch)
        {
            Fill(r,new Color(.075f,.13f,.17f,.82f));
            Fill(new Rect(r.x,r.y,r.width,2),new Color(.83f,.65f,.34f,.9f));
            GUI.Label(r,caption,buttonStyle);
            if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))Dispatch(g,action);
        }
        public void Draw(DemoBootstrap g,float w,float h,float scale,bool touch)
        {
            if(!Open)return;Styles();var l=new RealmDialogueLayout(w,h,scale);
            nameStyle.fontSize=Mathf.RoundToInt(l.HeadingFont);textStyle.fontSize=Mathf.RoundToInt(l.BodyFont);
            buttonStyle.fontSize=smallStyle.fontSize=Mathf.RoundToInt(l.ButtonFont);
            if(pages==null||oldWidth!=w||oldHeight!=h||oldScale!=scale){
                oldWidth=w;oldHeight=h;oldScale=scale;page=0;
                pages=RealmDialogueJournal.Pages(text,x=>textStyle.CalcHeight(new GUIContent(x),l.Subtitle.width)<=l.Subtitle.height);
                painted=false;
            }
            GUI.DrawTexture(l.Footer,fade);
            GUI.Label(l.Speaker,speaker,nameStyle);
            GUI.Label(l.Subtitle,pages[page],textStyle);
            if(g.InWater&&g.Hero.transform.position.y<4.2f){
                Fill(l.Air,new Color(.035f,.09f,.15f,.84f));GUI.Label(l.Air,"Воздух "+Mathf.CeilToInt(g.Hero.Air)+"с",smallStyle);
            }
            bool back=page>0;string label=page+1<pages.Count?"Далее "+(page+1)+"/"+pages.Count:reply;
            // Compute all state before GUI.Button callbacks, which can close
            // or replace the current page mid-event.
            if(back)Button(g,l.Back,w*scale<480||h>w?"‹":"Назад",HudAction.DialogueBack,touch);
            if(Open)Button(g,l.Reply,label,HudAction.DialogueNext,touch);
            if(Open)Button(g,l.Close,"Закрыть",HudAction.DialogueClose,touch);
            if(Open&&Event.current.type==EventType.Repaint&&pages!=null)painted=true;
        }
    }
}
