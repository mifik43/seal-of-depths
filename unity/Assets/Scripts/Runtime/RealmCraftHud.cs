using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SealUnity
{
    // Mobile, fixed-size craft panels. All actual ledger mutations pass through
    // DemoProgress and PlayerCrafting; UI never manufactures an item.
    public sealed class RealmCraftHud:MonoBehaviour
    {
        public DemoBootstrap Game;
        public bool Open{get;private set;}
        float blockedUntil;
        public bool InputBlocked=>Open||Time.unscaledTime<blockedUntil;
        string npcId,selected;
        int tab,page;
        CraftTool tool;
        CraftElement element=CraftElement.Fire;
        Rect tapSafe;bool tapReady;
        readonly List<KeyValuePair<Rect,Action>> taps=new List<KeyValuePair<Rect,Action>>();
        GUIStyle title,text,button;
        Rect Safe=>Screen.safeArea.width>0&&Screen.safeArea.height>0?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
        float Scale=>DemoHud.LayoutScale(Safe.width,Safe.height,true);
        float W=>Safe.width/Scale;float H=>Safe.height/Scale;
        PlayerCrafting Craft=>Game.Progress.Crafting;
        public void Show(string id){InvalidateTapMap();npcId=id;tab=0;page=0;selected=null;Open=true;}
        public void Close(){InvalidateTapMap();Open=false;blockedUntil=Time.unscaledTime+.25f;}
        void InvalidateTapMap(){taps.Clear();tapReady=false;}
        void OnDisable(){InvalidateTapMap();}
        void OnApplicationPause(bool paused){if(paused)InvalidateTapMap();}
        public static string ToolName(CraftTool t)=>t==CraftTool.Hatchet?"Топор":t==CraftTool.Pickaxe?"Кирка":t==CraftTool.Knife?"Нож":t==CraftTool.Shears?"Ножницы":t==CraftTool.Sickle?"Серп":t==CraftTool.Net?"Сеть":t==CraftTool.Shovel?"Лопата":"Руки";
        public static string ProfessionName(RealmProfession p)=>p==RealmProfession.Smith?"Кузнец":p==RealmProfession.Tailor?"Швея":p==RealmProfession.Healer?"Лекарь":p==RealmProfession.Leatherworker?"Кожевник":p==RealmProfession.Carpenter?"Плотник":p==RealmProfession.Jeweler?"Ювелир":p==RealmProfession.Alchemist?"Алхимик":p==RealmProfession.Weaponsmith?"Оружейник":p==RealmProfession.Baker?"Пекарь":p==RealmProfession.Mason?"Каменщик":p==RealmProfession.Shipwright?"Корабел":p==RealmProfession.Glassblower?"Стеклодув":"Торговец";
        public static string QualityName(CraftQuality q)=>q==CraftQuality.Strong?"Крепкое":q==CraftQuality.Rare?"Редкое":q==CraftQuality.Crown?"Кронское":q==CraftQuality.Sky?"Небесное":"Обычное";
        static string ElementName(CraftElement e)=>e==CraftElement.Fire?"Огонь":e==CraftElement.Frost?"Лёд":e==CraftElement.Lightning?"Молния":e==CraftElement.Ward?"Свет":"Нет";
        static string ItemName(string id)=>id!=null&&RealmEconomy.Catalog.TryGetValue(id,out var item)?item.Name:id??"—";
        static string Need(IReadOnlyDictionary<string,int> values)=>values.Count==0?"—":string.Join(", ",values.Select(v=>ItemName(v.Key)+" ×"+v.Value));
        void Report(bool ok,string success)=>Game.SetMessage(ok?success:"Не хватает материалов, денег или навыка.");
        void Update()
        {
            if(!Open||!Game.Hero.TouchMode)return;
            Rect safe=Safe;float scale=Scale;
            foreach(Touch t in Input.touches)if(t.phase==TouchPhase.Began){
                var pos=new Vector2((t.position.x-safe.x)/scale,(safe.yMax-t.position.y)/scale);
                if(RealmInventoryLayout.TryConsumeTap(tapSafe,safe,ref tapReady,taps,pos))return;
            }
        }
        void Styles()
        {
            title=new GUIStyle(GUI.skin.label){fontSize=19,fontStyle=FontStyle.Bold,wordWrap=true};title.normal.textColor=new Color(.97f,.81f,.46f);
            text=new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true};text.normal.textColor=Color.white;
            button=new GUIStyle(GUI.skin.box){fontSize=15,fontStyle=FontStyle.Bold,wordWrap=true,alignment=TextAnchor.MiddleCenter};button.normal.textColor=Color.white;
        }
        void Btn(Rect r,string value,Action action,bool selected=false)
        {
            var c=GUI.backgroundColor;GUI.backgroundColor=selected?new Color(.74f,.52f,.25f):new Color(.2f,.37f,.46f);
            if(Game.Hero.TouchMode){GUI.Box(r,value,button);if(Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,action));}
            else if(GUI.Button(r,value,button))action();GUI.backgroundColor=c;
        }
        void List(string[] labels,Action<int> choose)
        {
            const int per=3;page=Mathf.Clamp(page,0,Mathf.Max(0,(labels.Length-1)/per));
            for(int i=page*per;i<Math.Min(labels.Length,page*per+per);i++){int row=i;Btn(new Rect(12,101+(i-page*per)*49,W*.49f-16,45),labels[i],()=>choose(row));}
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
            GUI.Label(new Rect(12,8,W-108,32),"МАСТЕРСКАЯ  ·  ◈ "+Game.Progress.Gold,title);Btn(new Rect(W-92,5,84,43),"Закрыть",Close);
            string[] tabs={"Ремесло","Инструменты","Качество/ремонт","Крылья/воздух"};
            for(int i=0;i<tabs.Length;i++){int j=i;float w=(W-20)/4;Btn(new Rect(10+i*w,43,w-3,45),tabs[i],()=>{tab=j;page=0;selected=null;},tab==i);}
            var npc=Game.Economy.GetNpc(npcId);
            if(npc==null||npc.Absent||npc.Location!=Game.LocalRealm){GUI.Label(new Rect(12,101,W-24,80),npc!=null&&!string.IsNullOrEmpty(npc.SupplyStatus)?npc.SupplyStatus:"Мастерская сейчас закрыта.",text);GUI.matrix=old;return;}
            float x0=W*.52f,rw=W-x0-12;
            if(tab==0){
                bool valid=PlayerCrafting.Professions.Contains(npc.Profession);
                var recipes=valid?Craft.RecipesFor(npc.Profession).ToArray():Array.Empty<RealmMarketRecipe>();
                List(recipes.Select(r=>ItemName(r.Output)+" · ур. "+r.Skill+(Craft.RecipeUnlocked(r.Id)?"":" · закрыто")).ToArray(),i=>selected=recipes[i].Id);
                GUI.Label(new Rect(x0,99,rw,42),npc.Name+" · "+ProfessionName(npc.Profession)+" "+Craft.ProfessionSkill(npc.Profession)+"/10",title);
                if(valid&&!Craft.Learned(npc.Profession))Btn(new Rect(x0,143,rw,45),"Обучиться · "+PlayerCrafting.Tuition+" марок",()=>Report(Game.Progress.LearnCraft(npc.Profession,Game.Economy,npc.Id,Game.LocalRealm),"Профессия изучена."),true);
                else{
                    var r=recipes.FirstOrDefault(v=>v.Id==selected);
                    if(r!=null){
                        GUI.Label(new Rect(x0,143,rw,100),Need(r.Need)+"\nКачество: "+QualityName(Craft.PreviewQuality(r.Id,Game.Progress.Inventory))+" · работа "+Craft.CraftFee(r.Id),text);
                        Btn(new Rect(x0,244,rw,45),"Создать ×"+r.Count,()=>{
                            if(Game.Progress.CraftItem(r.Id,out CraftResult result))Game.SetMessage(ItemName(result.Item)+" · "+QualityName(result.Quality)+" · опыт "+result.Experience);
                            else Game.SetMessage("Нет навыка, сырья или средств. Сними используемую экипировку.");
                        },true);
                    }
                }
            }else if(tab==1){
                var tools=PlayerCrafting.ToolPrices.Keys.ToArray();List(tools.Select(t=>ToolName(t)+" · "+Craft.ToolDurability(t)+"/40").ToArray(),i=>tool=tools[i]);
                if(tool!=CraftTool.None&&PlayerCrafting.ToolPrices.TryGetValue(tool,out int cost)){
                    GUI.Label(new Rect(x0,102,rw,70),ToolName(tool)+" · прочность "+Craft.ToolDurability(tool)+"/40",title);
                    if(!Craft.HasTool(tool))Btn(new Rect(x0,174,rw,46),"Купить · "+cost,()=>Report(Game.Progress.CraftBuyTool(tool),"Инструмент приобретён."),true);
                    else{
                        GUI.Label(new Rect(x0,174,rw,65),Need(Craft.ToolRepairNeed(tool))+" · "+Craft.ToolRepairFee(tool),text);
                        Btn(new Rect(x0,244,rw,45),"Починить",()=>Report(Game.Progress.CraftRepairTool(tool),"Инструмент восстановлен."),true);
                    }
                }
            }else if(tab==2){
                var items=Game.Progress.Inventory.Where(v=>Craft.Gear(v.Key,Game.Progress.Inventory)!=null).Select(v=>v.Key).ToArray();
                List(items.Select(id=>ItemName(id)).ToArray(),i=>selected=items[i]);
                var g=Craft.Gear(selected,Game.Progress.Inventory);
                if(g!=null){
                    GUI.Label(new Rect(x0,99,rw,48),ItemName(selected)+" · "+QualityName(g.Quality)+" +"+g.Upgrade+" · "+g.Durability+"%",title);
                    GUI.Label(new Rect(x0,148,rw,47),"Улучшение: "+Need(Craft.GearUpgradeNeed(selected,Game.Progress.Inventory))+" · "+Craft.GearUpgradeFee(selected,Game.Progress.Inventory),text);
                    Btn(new Rect(x0,196,rw*.48f,43),"Улучшить",()=>Report(Game.Progress.CraftUpgrade(selected),"Предмет усилен."));
                    Btn(new Rect(x0+rw*.52f,196,rw*.48f,43),"Ремонт "+Craft.GearRepairFee(selected,Game.Progress.Inventory),()=>Report(Game.Progress.CraftRepair(selected),"Предмет починен."));
                    Btn(new Rect(x0,243,rw*.48f,43),ElementName(element),()=>element=(CraftElement)(((int)element%4)+1));
                    Btn(new Rect(x0+rw*.52f,243,rw*.48f,43),"Зачаровать",()=>Report(Game.Progress.CraftEnchant(selected,element),"Руна закреплена."));
                    GUI.Label(new Rect(x0,288,rw,25),"Руна: "+ElementName(g.Element)+" · "+Need(Craft.EnchantNeed(element)),text);
                }
            }else{
                var wings=Game.Progress.Character.Wings;var g=Craft.WingGear(wings);float x=12,lw=W*.47f;
                bool innate=RealmRules.InnateFlight(Game.Progress.Character.Origin);
                string condition=g==null?"":" +"+g.Upgrade+(innate?(g.Broken?" · усиление повреждено":""):" · "+g.Durability+"%");
                GUI.Label(new Rect(x,101,lw,55),(innate?"Врождённый полёт: без истощения":"Крылья: "+RealmRules.WingName(wings))+condition+" · подъём "+Craft.WingLift(Game.Progress.Character.Origin,wings).ToString("0.00"),title);
                GUI.Label(new Rect(x,157,lw,76),Need(Craft.WingUpgradeNeed(wings))+" · "+Craft.WingUpgradeFee(wings),text);
                Btn(new Rect(x,236,lw*.49f,46),"Улучшить",()=>Report(Game.Progress.UpgradeWing(),"Крылья усилены."));
                Btn(new Rect(x+lw*.51f,236,lw*.49f,46),"Ремонт",()=>Report(Game.Progress.RepairWing(),"Крылья восстановлены."));
                GUI.Label(new Rect(x0,101,rw,55),"Дыхательное снаряжение +"+Craft.AirLevel+" · "+Craft.AirDurability+"% · +"+Craft.AirBreathBonus+" с",title);
                GUI.Label(new Rect(x0,157,rw,76),Need(Craft.AirUpgradeNeed)+" · "+Craft.AirUpgradeFee,text);
                Btn(new Rect(x0,236,rw*.49f,46),"Улучшить",()=>{bool ok=Game.Progress.UpgradeAir();if(ok)Game.Hero.RefillAir();Report(ok,"Дыхательный прибор улучшен.");});
                Btn(new Rect(x0+rw*.51f,236,rw*.49f,46),"Ремонт",()=>Report(Game.Progress.RepairAir(),"Прибор починен."));
            }
            GUI.Label(new Rect(tab==3?12:x0,H-48,tab==3?W-24:rw,44),Game.Message,text);GUI.matrix=old;
        }
    }
}
