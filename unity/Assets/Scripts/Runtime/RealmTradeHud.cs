using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SealUnity
{
    // Full-screen safe-area market panel. Local demo and server account are
    // deliberately separated: local gold never funds an online trade.
    public sealed class RealmTradeHud:MonoBehaviour
    {
        public DemoBootstrap Game;
        public RealmMarketClient Client;
        public bool Open{get;private set;}
        bool online,selling,inventoryOnly,contractCreate,auction=true,huntOnly;
        DemoInteractable huntBoard;
        readonly RealmHuntBoardView huntView=new RealmHuntBoardView();
        public bool HuntBoardOpen=>Open&&huntOnly;
        float blockedUntil;
        public bool InputBlocked=>Open||Time.unscaledTime<blockedUntil;
        string npcId,selected,endpoint="",username="",password="",number="1",price="20",buyout="0";
        string giveGold="0",wantGold="0",giveQty="1",wantQty="1";
        int inventoryFilter;
        readonly Dictionary<string,Texture2D> inventoryArt=new Dictionary<string,Texture2D>();
        GUIStyle cellName,cellCount,inventorySmall,inventoryHeading,inventoryButton,inventoryItemTitle,inventoryCondition;
        readonly GUIContent itemTitleContent=new GUIContent(),itemConditionContent=new GUIContent();
        float fittedTitleWidth,fittedConditionWidth;int fittedTitleBase,fittedTitleFont,fittedConditionBase,fittedConditionFont;
        Rect tapSafe;bool tapReady;
        RealmInventoryPreview preview;DemoPalette inventoryPalette;float nextPreviewSync;
        public RealmInventoryPreview InventoryPreview=>preview;
        static readonly string[] InventoryFilters={"Все","Надето","Оружие","Броня","Припасы","Ресурсы"};
        int page,tab,qty=1,duration=24,targetIndex,giveIndex,wantIndex;
        TouchScreenKeyboard keyboard;
        Action<string> keyboardResult;
        GUIStyle title,text,button;
        readonly List<KeyValuePair<Rect,Action>> taps=new List<KeyValuePair<Rect,Action>>();
        Rect Safe=>Screen.safeArea.width>0&&Screen.safeArea.height>0?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
        float Scale=>DemoHud.LayoutScale(Safe.width,Safe.height,true);
        float W=>Safe.width/Scale;float H=>Safe.height/Scale;
        int Num(string s,int min,int max){return int.TryParse(s,out int n)?Mathf.Clamp(n,min,max):min;}
        public void ShowLocal(string id){LeaveHunt();ReleasePreview();InvalidateTapMap();Open=true;inventoryOnly=false;online=false;npcId=id;selected=null;selling=false;page=0;qty=1;}
        public void ShowOnline(){LeaveHunt();ReleasePreview();InvalidateTapMap();Open=true;inventoryOnly=false;online=true;tab=0;page=0;selected=null;if(string.IsNullOrEmpty(endpoint))endpoint=PlayerPrefs.GetString("realm_market_endpoint","");}
        public void ShowInventory(){LeaveHunt();InvalidateTapMap();Open=true;online=false;inventoryOnly=true;page=0;inventoryFilter=0;selected=null;RefreshInventoryPreview();}
        void LeaveHunt(){huntOnly=false;huntBoard=null;}
        bool AtHuntBoard()=>Game!=null&&Game.Hero&&Game.Progress.Character!=null&&Game.Progress.Enlisted&&huntBoard&&
            huntBoard.isActiveAndEnabled&&huntBoard.action==DemoInteraction.HuntingBoard&&Game.LocalRealm==Kingdom.Earth&&
            (Game.IsCapital||Game.IsMinorTown)&&Vector3.Distance(Game.Hero.AimOrigin,huntBoard.transform.position)<=4.4f;
        public bool ShowHuntBoard(DemoInteractable board){
            if(board==null||Game==null||Game.Economy==null)return false;
            var prior=huntBoard;huntBoard=board;
            if(!AtHuntBoard()){huntBoard=prior;return false;}
            ReleasePreview();InvalidateTapMap();Open=true;huntOnly=true;inventoryOnly=false;online=false;selected=null;
            Game.Hero.ClearInput();return true;
        }
        public RealmHuntBoardState HuntState=>RealmHuntBoardRules.Read(Game?.Progress,Game?.Economy?.GameMinutes??-1,HuntBoardOpen&&AtHuntBoard());
        public bool TryHuntAction(HuntBoardAction expected){
            if(!HuntBoardOpen||Game==null||Game.Economy==null)return false;
            InvalidateTapMap();
            if(!RealmHuntBoardRules.Apply(Game.Progress,Game.Economy.GameMinutes,AtHuntBoard(),expected))return false;
            string result=expected==HuntBoardAction.Accept?"Охота начата. Найди трёх волков в Земных просторах.":
                "Приказ исполнен · "+DemoProgress.HuntRewardXp+" XP, "+DemoProgress.HuntRewardGold+" монет.";
            Game.SetMessage(Game.SaveCharacter()?result:result+" Сохранение пока не записано; оно будет повторено.");
            return true;
        }
        void HuntTap(Rect rect,Action action){
            if(Game.Hero.TouchMode){if(Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(rect,action));}
            else if(GUI.Button(rect,GUIContent.none,GUIStyle.none))action();
        }
        public void RefreshInventoryPreview(){if(!Open||!inventoryOnly||Game==null)return;if(preview==null)preview=new RealmInventoryPreview();if(!inventoryPalette)inventoryPalette=Resources.Load<DemoPalette>("Generated/DemoPalette");preview.Sync(Game.Progress,inventoryPalette);}
        void InvalidateTapMap(){taps.Clear();tapReady=false;}
        void ReleasePreview(){if(preview!=null){preview.Dispose();preview=null;}}
        void OnDisable(){InvalidateTapMap();ReleasePreview();}
        void OnDestroy(){InvalidateTapMap();ReleasePreview();}
        void OnApplicationPause(bool paused){if(paused){InvalidateTapMap();ReleasePreview();}}
        public void Close(){LeaveHunt();ReleasePreview();InvalidateTapMap();Open=false;blockedUntil=Time.unscaledTime+.25f;password="";if(keyboard!=null)keyboard.active=false;keyboard=null;keyboardResult=null;}
        void Update()
        {
            if(!Open)return;
            if(inventoryOnly){if(Time.unscaledTime>=nextPreviewSync){nextPreviewSync=Time.unscaledTime+.20f;RefreshInventoryPreview();}if(preview!=null)preview.Tick(Time.unscaledDeltaTime);}
            if(keyboard!=null){
                if(keyboard.status==TouchScreenKeyboard.Status.Done){InvalidateTapMap();keyboardResult?.Invoke(keyboard.text);keyboard=null;keyboardResult=null;}
                else if(keyboard.status==TouchScreenKeyboard.Status.Canceled||keyboard.status==TouchScreenKeyboard.Status.LostFocus){InvalidateTapMap();keyboard=null;keyboardResult=null;}
                return;
            }
            if(!Game.Hero.TouchMode)return;
            // A rotation or safe-area change must not invoke a control from
            // the old inventory, local trade or authenticated market view.
            Rect safe=Safe;float scale=Scale;
            foreach(Touch t in Input.touches){
                if(t.phase!=TouchPhase.Began)continue;
                var p=new Vector2((t.position.x-safe.x)/scale,(safe.yMax-t.position.y)/scale);
                if(RealmInventoryLayout.TryConsumeTap(tapSafe,safe,ref tapReady,taps,p))return;
            }
        }
        void Styles()
        {
            title=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold,wordWrap=true};title.normal.textColor=new Color(.97f,.80f,.48f);
            text=new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true};text.normal.textColor=Color.white;
            button=new GUIStyle(GUI.skin.box){fontSize=15,fontStyle=FontStyle.Bold,wordWrap=true,alignment=TextAnchor.MiddleCenter};button.normal.textColor=Color.white;
            cellName=new GUIStyle(text){fontSize=11,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            cellCount=new GUIStyle(text){fontSize=12,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleRight,wordWrap=false};
            inventorySmall=new GUIStyle(text){fontSize=12,wordWrap=false,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
            inventoryHeading=new GUIStyle(title){fontSize=13,wordWrap=false,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
            inventoryButton=new GUIStyle(button);inventoryItemTitle=new GUIStyle(inventoryHeading);inventoryCondition=new GUIStyle(inventorySmall);
        }
        void Btn(Rect r,string value,Action action,bool selected=false)
        {
            var style=inventoryOnly?inventoryButton:button;
            var col=GUI.backgroundColor;GUI.backgroundColor=selected?new Color(.72f,.55f,.26f):new Color(.20f,.38f,.46f);
            if(Game.Hero.TouchMode){GUI.Box(r,value,style);if(Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,action));}
            else if(GUI.Button(r,value,style))action();
            GUI.backgroundColor=col;
        }
        void Field(Rect r,string label,string value,Action<string> set,bool secret=false,bool numeric=false)
        {
            if(Game.Hero.TouchMode){
                Btn(r,label+": "+(secret?new string('•',Math.Min(value.Length,12)):value),()=>{
                    keyboardResult=set;keyboard=TouchScreenKeyboard.Open(value,numeric?TouchScreenKeyboardType.NumberPad:TouchScreenKeyboardType.Default,false,false,secret);
                });
            }else{
                GUI.Label(new Rect(r.x,r.y,r.width,19),label,text);
                string edited=secret?GUI.PasswordField(new Rect(r.x,r.y+19,r.width,r.height-19),value,'•',128):GUI.TextField(new Rect(r.x,r.y+19,r.width,r.height-19),value,256);
                if(edited!=value)set(edited);
            }
        }
        string NameOf(string id)=>id!=null&&RealmEconomy.Catalog.TryGetValue(id,out var item)?item.Name:id??"—";
        RealmMarketClient.Stack[] PlayerStacks=>Client.Me?.stacks??Array.Empty<RealmMarketClient.Stack>();
        string StackList(RealmMarketClient.Stack[] a)=>a==null||a.Length==0?"—":string.Join(", ",a.Take(4).Select(s=>NameOf(s.item)+" ×"+s.qty));
        void List(string[] labels,Action<int> choose)
        {
            const int per=3;page=Mathf.Clamp(page,0,Mathf.Max(0,(labels.Length-1)/per));
            for(int i=page*per;i<Math.Min(labels.Length,page*per+per);i++){
                int k=i;Btn(new Rect(12,101+(i-page*per)*49,W*.49f-16,45),labels[i],()=>choose(k));
            }
            Btn(new Rect(12,H-54,64,43),"◀",()=>page=Mathf.Max(0,page-1));
            Btn(new Rect(81,H-54,64,43),"▶",()=>page=Mathf.Min(Mathf.Max(0,(labels.Length-1)/per),page+1));
            GUI.Label(new Rect(150,H-50,W*.24f,35),(page+1)+"/"+Mathf.Max(1,(labels.Length+per-1)/per),text);
        }
        void OnGUI()
        {
            if(!Open||Game==null)return;if(title==null)Styles();
            if(Event.current.type==EventType.Repaint){taps.Clear();tapSafe=Safe;tapReady=true;}
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(Safe.x,Screen.height-Safe.yMax,0),Quaternion.identity,new Vector3(Scale,Scale,1))*old;
            var col=GUI.color;GUI.color=new Color(.025f,.045f,.075f,.975f);GUI.DrawTexture(new Rect(0,0,W,H),Texture2D.whiteTexture);GUI.color=col;
            if(huntOnly){
                huntView.Draw(new RealmHuntBoardLayout(W,H,Scale),HuntState,Close,a=>TryHuntAction(a),HuntTap);
            }else if(inventoryOnly){
                var l=new RealmInventoryLayout(W,H,Scale);
                inventoryButton.fontSize=Mathf.RoundToInt(l.ControlFont);
                cellName.fontSize=l.CellFont;cellCount.fontSize=l.CountFont;
                inventoryHeading.fontSize=l.LargeTargets?l.StatFont+1:13;inventorySmall.fontSize=l.StatFont;
                GUI.Label(l.Header,l.LargeTargets?"РЮКЗАК · экипировка":"РЮКЗАК · локальная кампания",title);
                Btn(l.Close,"Закрыть",Close);DrawInventory(l);
            }else{
                GUI.Label(new Rect(12,8,W-108,32),online?"ОБЩИЙ РЫНОК · сервер":"ЛАВКА РЕМЕСЛЕННИКА · локальный мир",title);
                Btn(new Rect(W-92,5,84,43),"Закрыть",Close);
                if(online)DrawOnline();else DrawLocal();
            }
            GUI.matrix=old;
        }
        Texture2D ItemArt(RealmMarketItem item){
            string key=RealmInventoryArt.Key(item.Id);
            if(!inventoryArt.TryGetValue(key,out var texture)){texture=Resources.Load<Texture2D>("Textures/ui_item_"+key);inventoryArt[key]=texture;}return texture;
        }
        void Paint(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        void ItemTile(RealmInventoryLayout l,Rect r,string id,int count){
            var item=RealmEconomy.Catalog[id];bool equipped=Game.Progress.IsEquipped(id);
            Color tint=RealmInventoryArt.Rarity(item,Game.Progress.Crafting.Gear(id,Game.Progress.Inventory));
            Paint(r,selected==id?new Color(1,.79f,.39f):tint);var inner=new Rect(r.x+2,r.y+2,r.width-4,r.height-4);
            Paint(inner,new Color(.075f,.13f,.20f));
            var art=ItemArt(item);
            if(art)GUI.DrawTexture(l.CellArt(r),art,ScaleMode.ScaleToFit,true);
            GUI.Label(l.CellLabel(r),RealmInventoryLayout.TileName(id,item.Name),cellName);
            var countRect=l.CellCount(r);Paint(new Rect(countRect.xMax-Mathf.Min(countRect.width,l.CountHeight*2.6f),countRect.y,Mathf.Min(countRect.width,l.CountHeight*2.6f),countRect.height),new Color(.025f,.055f,.085f,.84f));
            GUI.Label(countRect,(equipped?"✓ ":"")+"×"+count,cellCount);
            if(Game.Hero.TouchMode){if(Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,()=>selected=id));}
            else if(GUI.Button(r,GUIContent.none,GUIStyle.none))selected=id;
        }
        public static Rect InventoryCell(float width,float height,int cell)=>new RealmInventoryLayout(width,height).Cell(cell);
        void DrawInventory(RealmInventoryLayout l)
        {
            var p=Game.Progress;
            for(int i=0;i<InventoryFilters.Length;i++){
                int f=i;Btn(l.Filter(i),InventoryFilters[i],()=>{inventoryFilter=f;page=0;selected=null;},inventoryFilter==i);
            }
            var bag=p.Inventory.Where(v=>v.Value>0&&RealmEconomy.Catalog.ContainsKey(v.Key)).Where(v=>{
                var item=RealmEconomy.Catalog[v.Key];return inventoryFilter==0||inventoryFilter==1&&p.IsEquipped(v.Key)||inventoryFilter==2&&item.Attack>0||inventoryFilter==3&&item.Defense>0&&item.Attack<=0||inventoryFilter==4&&item.Category=="supply"||inventoryFilter==5&&item.Category=="material";
            }).OrderByDescending(v=>p.IsEquipped(v.Key)).ThenByDescending(v=>RealmEconomy.Catalog[v.Key].BasePrice).ThenBy(v=>v.Key,StringComparer.Ordinal).ToArray();
            int per=l.PerPage;page=Mathf.Clamp(page,0,Mathf.Max(0,(bag.Length-1)/per));
            for(int i=0;i<per;i++){var r=l.Cell(i);int idx=page*per+i;if(idx<bag.Length)ItemTile(l,r,bag[idx].Key,bag[idx].Value);else Paint(r,new Color(.11f,.17f,.23f,.55f));}
            Btn(l.Prev,"◀",()=>page=Mathf.Max(0,page-1));Btn(l.Next,"▶",()=>page=Mathf.Min(Mathf.Max(0,(bag.Length-1)/per),page+1));
            GUI.Label(l.PagerInfo,(page+1)+"/"+Mathf.Max(1,(bag.Length+per-1)/per)+" · "+bag.Length+" видов",inventorySmall);
            DrawHero(l,p);DrawItemDetails(l,p);
        }
        void DrawHero(RealmInventoryLayout l,DemoProgress p)
        {
            Paint(l.Hero,new Color(.075f,.12f,.18f));Paint(l.Model,new Color(.041f,.076f,.121f));
            if(preview!=null&&preview.Texture)GUI.DrawTexture(l.Model,preview.Texture,ScaleMode.ScaleToFit,false);
            else GUI.Label(l.Model,"Предпросмотр героя",inventorySmall);
            Btn(l.RotateLeft,"‹",()=>preview?.Rotate(-35));Btn(l.RotateRight,"›",()=>preview?.Rotate(35));
            if(p.Character!=null){var c=p.Character;var s=l.Stats;float row=Mathf.Min(l.LargeTargets?l.StatFont+3:15f,s.height/9);
                string[] lines={Game.ActiveName??"Герой",RealmRules.ClassName(c.Class)+" · ур. "+p.Level,
                    "Сила "+c.Strength+" · Ловк "+c.Agility+"", "Разум "+c.Intellect+" · Чутьё "+c.Awareness,
                    "HP "+p.Hp+"/"+p.MaxHp+"  MP "+p.Mana+"/"+p.MaxMana,
                    "Урон "+RealmInventoryArt.HitPower(p,false)+"  "+(c.Class==RealmClass.Healer?"Леч. ":"Маг. ")+RealmInventoryArt.HitPower(p,true),
                    "Защ. "+(p.EquipmentDefense+p.TalentDefense)+"  Крит. "+Mathf.RoundToInt(Mathf.Min(.32f,.03f+(c.Awareness-5)*.012f+p.TalentCritical)*100)+"%",
                    "Опыт "+p.Xp+"/"+p.XpGoal+"  ◈ "+p.Gold,"Тал. "+p.SkillPoints+"  Трен. +"+p.Strength};
                for(int i=0;i<lines.Length;i++)GUI.Label(new Rect(s.x+3,s.y+i*row,s.width-6,row),lines[i],i==0?inventoryHeading:inventorySmall);
            }
            DrawEquippedSlot(l.Slot(0),"Оружие",p.EquippedWeapon);
            DrawEquippedSlot(l.Slot(1),"Броня",p.EquippedArmor);
            var wing=l.Slot(2);Paint(wing,new Color(.12f,.22f,.30f));var wg=p.Character==null?WingKind.None:p.Character.Wings;
            GUI.Label(new Rect(wing.x+3,wing.y+2,wing.width-6,wing.height-4),"Крылья · "+RealmRules.WingName(wg),cellName);
        }
        void DrawEquippedSlot(Rect r,string slot,string id)
        {
            Paint(r,new Color(.12f,.22f,.30f));
            if(id!=null&&RealmEconomy.Catalog.TryGetValue(id,out var item)){
                var art=ItemArt(item);float d=Mathf.Min(r.height-4,38);if(art)GUI.DrawTexture(new Rect(r.x+2,r.y+2,d,d),art,ScaleMode.ScaleToFit,true);
                GUI.Label(new Rect(r.x+d+4,r.y+1,r.width-d-5,r.height-2),RealmInventoryLayout.TileName(id,item.Name),cellName);
                if(Game.Hero.TouchMode){if(Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,()=>selected=id));}else if(GUI.Button(r,GUIContent.none,GUIStyle.none))selected=id;
            }else GUI.Label(r,slot+" · пусто",cellName);
        }
        static void DrawFittedInventoryLabel(Rect r,string value,int baseSize,GUIStyle style,GUIContent content,ref float fittedWidth,ref int fittedBase,ref int fittedFont)
        {
            // Fit only when the item, condition/count or orientation changes.
            // No per-frame new style or text object, no clipping long names.
            if(content.text!=value||fittedWidth!=r.width||fittedBase!=baseSize){
                content.text=value;fittedWidth=r.width;fittedBase=baseSize;
                fittedFont=baseSize;style.fontSize=fittedFont;
                while(fittedFont>10&&style.CalcSize(content).x>r.width){style.fontSize=--fittedFont;}
            }
            style.fontSize=fittedFont;GUI.Label(r,content,style);
        }
        void DrawItemDetails(RealmInventoryLayout l,DemoProgress p)
        {
            var d=l.Detail;Paint(d,new Color(.075f,.12f,.18f));
            if(selected==null||!p.Inventory.TryGetValue(selected,out int n)||n<=0||!RealmEconomy.Catalog.TryGetValue(selected,out var item)){
                GUI.Label(new Rect(d.x+5,d.y+4,d.width-10,d.height-8),"Выберите предмет в рюкзаке или в слоте героя: свойства, сравнение и действие.",text);return;
            }
            var gear=p.Crafting.Gear(selected,p.Inventory);var rarity=RealmInventoryArt.Rarity(item,gear);Paint(new Rect(d.x+3,d.y+3,3,d.height-6),rarity);
            bool usable=item.Attack>0||item.Defense>0||item.Healing>0;
            var art=ItemArt(item);if(art)GUI.DrawTexture(l.ItemIcon,art,ScaleMode.ScaleToFit,true);
            DrawFittedInventoryLabel(l.ItemName,item.Name+" ×"+n,inventoryHeading.fontSize,inventoryItemTitle,itemTitleContent,ref fittedTitleWidth,ref fittedTitleBase,ref fittedTitleFont);
            string quality=RealmInventoryArt.Quality(item,gear)+(gear!=null?" +"+gear.Upgrade+" · "+gear.Durability+"%":"");
            int delta=item.Attack>0?(p.IsEquipped(selected)?-p.EquipmentAttack:p.Crafting.EffectiveAttack(selected,p.Inventory)-p.EquipmentAttack):item.Defense>0?(p.IsEquipped(selected)?-p.EquipmentDefense:p.Crafting.EffectiveDefense(selected,p.Inventory)-p.EquipmentDefense):0;
            string effect=item.Healing>0?"Лечение +"+item.Healing+" HP":item.Attack>0?"Атака "+(delta>=0?"+":"")+delta:item.Defense>0?"Защита "+(delta>=0?"+":"")+delta:item.Category=="supply"?"Припас · "+item.BasePrice+" марок":"Ресурс · "+item.BasePrice+" марок";
            var oldColor=GUI.color;if(delta!=0)GUI.color=delta>0?new Color(.60f,1,.65f):new Color(1,.58f,.52f);
            GUI.Label(l.ItemEffect,effect,inventorySmall);GUI.color=oldColor;
            if(gear!=null){
                // Condition/enchantment must be visible in landscape too.
                quality=gear.Broken?"Сломано · нужен ремонт":quality+(gear.Element!=CraftElement.None?" · "+RuneLabel(gear.Element):"");
            }
            DrawFittedInventoryLabel(l.ItemCondition,quality,inventorySmall.fontSize,inventoryCondition,itemConditionContent,ref fittedConditionWidth,ref fittedConditionBase,ref fittedConditionFont);
            if(usable){string id=selected;Btn(l.Equip,p.IsEquipped(id)?"Снять":item.Healing>0?"Использовать":"Экипировать",()=>{
                    if(p.ApplyItem(id)){Game.SetMessage("Предмет применён.");Game.SaveCharacter();RefreshInventoryPreview();if(!p.Inventory.TryGetValue(id,out int leftCount)||leftCount<=0)selected=null;}
                    else Game.SetMessage("Предмет сейчас не нужен.");
                },true);}
        }
        void ReadMerchantDialogue(RealmEconomyNpc npc){
            string reply=npc.Name+": "+(npc.SupplyMinutes>0?npc.SupplyStatus:"Моя специальность — "+npc.Specialty+". "+(npc.Stock.Count==0?"Пока товары закончились.":"Можешь посмотреть мои запасы.")+" "+npc.Research)+" "+npc.LastEvent;
            if(npc.Absent)reply+=" Покупки и обучение возобновятся после возвращения.";
            Game.SetMessage(reply);Game.Hud.RecordDialogue(reply);Close();Game.Hud.Dispatch(HudAction.ChatDialogue);
        }
        static string RuneLabel(CraftElement e)=>e==CraftElement.Fire?"Огонь":e==CraftElement.Frost?"Лёд":e==CraftElement.Lightning?"Молния":"Оберег";
        void DrawLocal()
        {
            var npc=Game.Economy.GetNpc(npcId);
            if(npc==null||npc.Travelling||npc.Location!=Game.LocalRealm){GUI.Label(new Rect(12,58,W-24,80),"Этот ремесленник сейчас в пути.",text);return;}
            if(npc.Absent){
                GUI.Label(new Rect(12,58,W-24,45),npc.Name+" · записка на мастерской",title);
                GUI.Label(new Rect(12,105,W-24,90),npc.SupplyStatus,text);
                GUI.Label(new Rect(12,202,W-24,94),"Покупки и обучение возобновятся после возвращения. "+npc.LastEvent,text);
                Btn(new Rect(12,H-54,160,43),"Читать записку",()=>ReadMerchantDialogue(npc),true);return;
            }
            Btn(new Rect(12,47,W*.18f,45),"Купить",()=>{selling=false;selected=null;page=0;},!selling);
            Btn(new Rect(17+W*.18f,47,W*.18f,45),"Продать",()=>{selling=true;selected=null;page=0;},selling);
            Btn(new Rect(W*.40f,47,W*.22f,45),"Мастерская",()=>{Close();Game.CraftHud.Show(npcId);});
            Btn(new Rect(W*.63f,47,W*.19f,45),"Диалог",()=>ReadMerchantDialogue(npc));
            GUI.Label(new Rect(W*.83f,55,W*.16f,36),"◈ "+Game.Progress.Gold,text);
            var stock=selling?Game.Progress.Inventory.Where(x=>x.Value>0).ToArray():npc.Stock.Where(x=>x.Value>0).ToArray();
            List(stock.Select(x=>NameOf(x.Key)+" ×"+x.Value).ToArray(),k=>{selected=stock[k].Key;qty=1;});
            float x0=W*.52f,rw=W-x0-12;
            GUI.Label(new Rect(x0,102,rw,45),npc.Name+" · "+npc.Specialty+" · навык "+npc.Skill,title);
            GUI.Label(new Rect(x0,146,rw,49),npc.SupplyMinutes>0?npc.SupplyStatus:npc.Research+" · "+npc.LastEvent,text);
            if(!string.IsNullOrEmpty(selected)){
                int quote=selling?Game.Economy.QuoteSell(npcId,Game.LocalRealm,selected,qty):Game.Economy.QuoteBuy(npcId,Game.LocalRealm,selected,qty,Game.Campaign.Reputation(Game.LocalRealm));
                GUI.Label(new Rect(x0,196,rw,43),NameOf(selected)+" ×"+qty+" · "+quote+" марок",title);
                Btn(new Rect(x0,239,60,43),"−",()=>qty=Mathf.Max(1,qty-1));
                Btn(new Rect(x0+65,239,60,43),"+",()=>qty=Mathf.Min(100,qty+1));
                bool usable=selling&&RealmEconomy.Catalog.TryGetValue(selected,out var item)&&(item.Attack>0||item.Defense>0||item.Healing>0);
                float tradeWidth=usable?(rw-135)*.50f:rw-130;
                Btn(new Rect(x0+130,239,tradeWidth,43),selling?"Продать":"Купить",()=>{
                    bool ok=selling?Game.Progress.Sell(Game.Economy,npcId,Game.LocalRealm,selected,qty):Game.Progress.Buy(Game.Economy,npcId,Game.LocalRealm,selected,qty,Game.Campaign.Reputation(Game.LocalRealm));
                    Game.SetMessage(ok?"Сделка совершена.":"Недостаточно запасов, средств или предмет экипирован.");
                },true);
                if(usable)Btn(new Rect(x0+135+tradeWidth,239,rw-135-tradeWidth,43),Game.Progress.IsEquipped(selected)?"Снять":"Применить",()=>Game.SetMessage(Game.Progress.ApplyItem(selected)?"Экипировка/предмет применены.":"Предмет сейчас не нужен."));
            }else GUI.Label(new Rect(x0,196,rw,80),(stock.Length==0?"Пока нет товаров. Можно поговорить или открыть мастерскую.\n":"Журнал озарений: ")+string.Join(" · ",npc.Journal.Reverse().Take(2)),text);
            GUI.Label(new Rect(x0,H-48,rw,44),Game.Message,text);
        }
        void DrawOnline()
        {
            if(!Client.Connected){
                float x=W*.12f,loginWidth=W*.76f;
                Field(new Rect(x,62,loginWidth,48),"HTTPS сервера",endpoint,v=>endpoint=v);
                Field(new Rect(x,116,loginWidth,48),"Логин",username,v=>username=v);
                Field(new Rect(x,170,loginWidth,48),"Пароль",password,v=>password=v,true);
                Btn(new Rect(x,226,loginWidth*.48f,48),"Войти",()=>{Client.Connect(endpoint,username,password,false);password="";},true);
                Btn(new Rect(x+loginWidth*.52f,226,loginWidth*.48f,48),"Регистрация",()=>{Client.Connect(endpoint,username,password,true);password="";});
                GUI.Label(new Rect(x,280,loginWidth,60),Client.Status,text);return;
            }
            string[] tabs={"Лоты","Выставить","Обмен","Предложить","Лавки","Цены","Мир","Заказы"};
            float tw=(W-20)/tabs.Length;
            for(int i=0;i<tabs.Length;i++){int j=i;Btn(new Rect(10+i*tw,43,tw-3,45),tabs[i],()=>{tab=j;page=0;selected=null;},tab==i);}
            GUI.Label(new Rect(10,H-111,W*.49f,54),"Серверные марки: "+(Client.Me?.gold??0)+"\n"+Client.Status,text);
            float x0=W*.52f,rw=W-x0-12;
            // Each view has fixed touch targets; list pagination avoids scroll/keyboard conflicts.
            if(tab==0){
                var data=Client.Listings;
                List(data.Select(row=>NameOf(row.item)+" ×"+row.qty+" · "+(row.high_bid>0?row.high_bid:row.price)).ToArray(),i=>{selected=data[i].id;price=data[i].minimum_bid.ToString();});
                Btn(new Rect(x0,99,rw,43),RealmMarketClient.HouseNames[Client.House],()=>{Client.SelectHouse((Client.House+1)%4);selected=null;page=0;});
                var l=data.FirstOrDefault(v=>v.id==selected);
                if(l!=null){
                    GUI.Label(new Rect(x0,145,rw,53),NameOf(l.item)+" ×"+l.qty+" · "+(l.kind=="auction"?"ставка от "+l.minimum_bid:"цена "+l.price)+" · выкуп "+l.buyout,text);
                    if(l.seller==Client.Me?.id)Btn(new Rect(x0,200,rw,43),"Снять лот",()=>Client.ListingAction(l.id,"cancel"));
                    else {
                        if(l.kind=="auction"){Field(new Rect(x0,199,rw*.55f,43),"Ставка",price,v=>price=v,false,true);Btn(new Rect(x0+rw*.57f,199,rw*.43f,43),"Поставить",()=>Client.ListingAction(l.id,"bid",Num(price,1,1000000000)));}
                        if(l.kind=="fixed"||l.buyout>0)Btn(new Rect(x0,245,rw,43),"Купить · "+(l.kind=="fixed"?l.price:l.buyout)+" + 2%",()=>Client.ListingAction(l.id,"buy"),true);
                    }
                }
            }else if(tab==1){
                var data=PlayerStacks;List(data.Select(s=>NameOf(s.item)+" ×"+s.qty).ToArray(),i=>selected=data[i].item);
                GUI.Label(new Rect(x0,99,rw,24),NameOf(selected),title);
                Btn(new Rect(x0,123,rw*.48f,40),auction?"Аукцион":"Фикс.",()=>auction=!auction);
                Btn(new Rect(x0+rw*.52f,123,rw*.48f,40),duration+" игр.ч",()=>duration=duration==12?24:duration==24?48:12);
                Field(new Rect(x0,166,rw*.48f,43),"Кол-во",number,v=>number=v,false,true);
                Field(new Rect(x0+rw*.52f,166,rw*.48f,43),"Цена",price,v=>price=v,false,true);
                Field(new Rect(x0,212,rw,39),"Выкуп (0 — нет)",buyout,v=>buyout=v,false,true);
                Btn(new Rect(x0,254,rw,43),"Выставить · комиссия 5%",()=>{if(selected!=null)Client.CreateListing(selected,Num(number,1,1000),Num(price,1,1000000000),auction,Num(buyout,0,1000000000),duration);},true);
            }else if(tab==2){
                var data=Client.Offers;List(data.Select(row=>row.status+" · "+StackList(row.offered_stacks)).ToArray(),i=>selected=data[i].id);
                var o=data.FirstOrDefault(v=>v.id==selected);
                if(o!=null){
                    string Who(string id)=>id==Client.Me?.id?"Ты":Client.Players.FirstOrDefault(p=>p.id==id)?.username??"Игрок";
                    GUI.Label(new Rect(x0,100,rw,96),Who(o.sender)+" даёт "+StackList(o.offered_stacks)+" + "+o.offered_gold+"\n"+Who(o.target)+" даёт "+StackList(o.requested_stacks)+" + "+o.requested_gold,text);
                    if(o.status=="open"){
                        if(o.target==Client.Me?.id)Btn(new Rect(x0,200,rw,43),"Подтвердить точные условия",()=>Client.OfferAction(o.id,true),true);
                        Btn(new Rect(x0,247,rw,43),"Отказ / отмена",()=>Client.OfferAction(o.id,false));
                    }
                }
            }else if(tab==3){
                var players=Client.Players;var own=PlayerStacks;var catalog=Client.Catalog.Select(i=>i.id).OrderBy(i=>i).ToArray();
                string user=players.Length>0?players[targetIndex%players.Length].username:"Нет игроков";
                string give=own.Length>0?own[giveIndex%own.Length].item:null;string want=catalog.Length>0?catalog[wantIndex%catalog.Length]:null;
                Btn(new Rect(12,99,W*.46f,43),"Кому: "+user,()=>targetIndex++);
                Btn(new Rect(12,146,W*.46f,43),"Отдаю: "+NameOf(give),()=>giveIndex++);
                Btn(new Rect(12,193,W*.46f,43),"Запрашиваю: "+NameOf(want),()=>wantIndex++);
                Field(new Rect(x0,99,rw*.48f,43),"Кол-во отдаю",giveQty,v=>giveQty=v,false,true);Field(new Rect(x0+rw*.52f,99,rw*.48f,43),"Марок отдаю",giveGold,v=>giveGold=v,false,true);
                Field(new Rect(x0,146,rw*.48f,43),"Кол-во хочу",wantQty,v=>wantQty=v,false,true);Field(new Rect(x0+rw*.52f,146,rw*.48f,43),"Марок хочу",wantGold,v=>wantGold=v,false,true);
                GUI.Label(new Rect(x0,192,rw,44),"Подтверждённое предложение блокирует отдаваемые активы.",text);
                Btn(new Rect(x0,239,rw,43),"Отправить предложение",()=>{
                    if(players.Length>0)Client.CreateOffer(players[targetIndex%players.Length].id,give,Num(giveQty,0,1000),Num(giveGold,0,1000000000),want,Num(wantQty,0,1000),Num(wantGold,0,1000000000));
                },true);
            }else if(tab==4){
                var m=Client.Markets.FirstOrDefault(v=>v.id==RealmMarketClient.Merchants[Client.House]);
                var data=selling?PlayerStacks:m?.stacks??Array.Empty<RealmMarketClient.Stack>();
                List(data.Select(s=>NameOf(s.item)+" ×"+s.qty).ToArray(),i=>selected=data[i].item);
                Btn(new Rect(x0,99,rw,43),RealmMarketClient.HouseNames[Client.House],()=>{Client.SelectHouse((Client.House+1)%4);selected=null;});
                Btn(new Rect(x0,146,rw,43),selling?"Продать из онлайн-рюкзака":"Купить у продавца",()=>{selling=!selling;selected=null;});
                var rate=m?.price_table?.FirstOrDefault(s=>s.item==selected);
                GUI.Label(new Rect(x0,193,rw,42),NameOf(selected)+" · "+(selling?rate?.sell_price:rate?.buy_price)+" за шт.",text);
                Field(new Rect(x0,235,rw*.48f,43),"Кол-во",number,v=>number=v,false,true);
                Btn(new Rect(x0+rw*.52f,235,rw*.48f,43),selling?"Продать":"Купить",()=>{if(m!=null&&selected!=null)Client.StockAction(m.id,selected,Num(number,1,1000),!selling);},true);
            }else if(tab==5){
                var data=Client.Prices;
                List(data.Select(v=>NameOf(v.item)+" ×"+v.qty+" · "+v.price).ToArray(),i=>selected=data[i].item);
                var prices=data.Where(v=>v.item==selected).Take(20).Reverse().ToArray();
                GUI.Label(new Rect(x0,100,rw,35),"История · "+NameOf(selected),title);
                int max=prices.Length>0?prices.Max(v=>v.price):1;
                for(int i=0;i<prices.Length;i++){
                    var previous=GUI.color;GUI.color=new Color(.27f,.75f,.63f);
                    float bh=120f*prices[i].price/Mathf.Max(1,max);float bw=(rw-4)/prices.Length;
                    GUI.DrawTexture(new Rect(x0+i*bw,264-bh,bw-2,bh),Texture2D.whiteTexture);GUI.color=previous;
                }
            }else if(tab==6){
                var e=Client.Events;List(e.Select(v=>v.actor+" · "+v.action).ToArray(),i=>selected=i.ToString());
                int idx=Num(selected,0,Mathf.Max(0,e.Length-1));if(e.Length>0)GUI.Label(new Rect(x0,104,rw,145),e[idx].detail,text);
            }
            if(tab==7){
                var orders=Client.Contracts;
                if(!contractCreate){
                    List(orders.Select(o=>NameOf(o.item)+" ×"+o.qty+" · "+o.reward+" · "+o.status).ToArray(),i=>selected=orders[i].id);
                    Btn(new Rect(x0,99,rw,43),"Создать заказ",()=>{contractCreate=true;selected=null;page=0;});
                    var contract=orders.FirstOrDefault(v=>v.id==selected);
                    if(contract!=null){
                        GUI.Label(new Rect(x0,146,rw,75),contract.requester_name+" · "+NameOf(contract.item)+" ×"+contract.qty+" · награда "+contract.reward,text);
                        if(contract.status=="open")Btn(new Rect(x0,223,rw,47),contract.mine?"Отменить заказ":"Сдать материалы",()=>Client.ContractAction(contract.id,!contract.mine),true);
                    }
                }else{
                    var catalog=Client.Catalog;List(catalog.Select(v=>NameOf(v.id)).ToArray(),i=>selected=catalog[i].id);
                    Btn(new Rect(x0,99,rw,43),"К списку заказов",()=>{contractCreate=false;selected=null;page=0;});
                    GUI.Label(new Rect(x0,146,rw,30),NameOf(selected),title);
                    Field(new Rect(x0,178,rw*.48f,43),"Кол-во",number,v=>number=v,false,true);
                    Field(new Rect(x0+rw*.52f,178,rw*.48f,43),"Награда",price,v=>price=v,false,true);
                    Btn(new Rect(x0,225,rw,47),"Выдать заказ · резерв награды",()=>{if(selected!=null)Client.CreateContract(selected,Num(number,1,1000),Num(price,1,1000000000),24);},true);
                }
            }
            Btn(new Rect(x0,H-47,rw*.49f,42),Client.Uncertain?"Повторить запрос":"Обновить",()=>{if(Client.Uncertain)Client.Retry();else Client.Refresh();});
            Btn(new Rect(x0+rw*.51f,H-47,rw*.49f,42),"Выйти",Client.Logout);
        }
    }
}
