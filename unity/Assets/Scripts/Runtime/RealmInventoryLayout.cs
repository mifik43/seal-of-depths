using UnityEngine;
using System;
using System.Collections.Generic;
namespace SealUnity
{
    // Real inventory layout. Coordinates are safe-area logical units, not
    // raw pixels. Wide view shows bag + character; tall view stacks them.
    // Scale is required for physical rather than purely logical tap targets.
    public readonly struct RealmInventoryLayout
    {
        public readonly Rect Header,Close,Filters,Grid,Hero,Model,Stats,Slots,Detail,Pager,Equip,Prev,Next,PagerInfo,RotateLeft,RotateRight;
        public readonly Rect ItemIcon,ItemName,ItemEffect,ItemCondition;
        public readonly int Columns,Rows,FilterColumns,StatFont,CellFont,CountFont;
        public int PerPage=>Columns*Rows;
        public readonly float CellSize,LabelHeight,CountHeight,Touch,ControlFont;
        public readonly bool Tall,LargeTargets;
        public RealmInventoryLayout(float w,float h,float scale=1)
        {
            Tall=h>w*1.12f;LargeTargets=Tall||h>w*.85f;
            scale=Mathf.Max(.2f,scale);Touch=Mathf.Max(40,Mathf.CeilToInt((LargeTargets?44:40)/scale));
            // Tall narrow screens have room to enlarge text and stack filters.
            StatFont=LargeTargets?Mathf.Clamp(Mathf.CeilToInt(11/scale),15,23):12;
            CellFont=LargeTargets?Mathf.Clamp(StatFont-1,14,22):11;
            CountFont=LargeTargets?StatFont:12;
            ControlFont=LargeTargets?Mathf.Max(18,StatFont):15;
            LabelHeight=LargeTargets?CellFont*2.35f:26;
            CountHeight=LargeTargets?CountFont+5:16;
            float closeW=LargeTargets?Mathf.Max(110,Touch*1.35f):84,closeH=Mathf.Max(43,Touch);
            Header=new Rect(10,6,w-closeW-30,closeH);Close=new Rect(w-closeW-8,5,closeW,closeH);
            FilterColumns=LargeTargets?3:6;float filterGap=4;
            int filterRows=6/FilterColumns;float filterY=Close.yMax+4;
            Filters=new Rect(10,filterY,w-20,filterRows*Touch+(filterRows-1)*filterGap);
            float top=Filters.yMax+5;
            if(Tall){
                // Preserve an open inventory row even at 320x568, while the
                // paper doll, stats and fingertip controls remain usable.
                float detailH=Mathf.Max(182,Touch+3*(StatFont+5)+22);
                Detail=new Rect(10,h-detailH-8,w-20,detailH);
                Pager=new Rect(10,Detail.y-Touch-5,w-20,Touch);
                float minHero=Touch+9*(StatFont+2)+12;
                float maxHero=Pager.y-top-78;
                float heroH=Mathf.Min(Mathf.Max(minHero,Mathf.Min(334,h*.27f)),maxHero);
                Hero=new Rect(10,top,w-20,Mathf.Max(110,heroH));
                Grid=new Rect(10,Hero.yMax+7,w-20,Pager.y-Hero.yMax-12);
            }else{
                float left=Mathf.Round(w*(LargeTargets?.45f:.545f))-14;
                Pager=new Rect(10,h-Touch-8,left,Touch);
                Grid=new Rect(10,top,left,Pager.y-top-6);
                float right=w-Grid.xMax-18;
                float minDetail=Touch+3*(LargeTargets?StatFont+2:13)+8;
                float heroH=Mathf.Max(110,LargeTargets?h-top-minDetail-13:Mathf.Min(Mathf.Max(164,(h-top)*.56f),h-top-minDetail-13));
                Hero=new Rect(Grid.xMax+8,top,right,heroH);
                Detail=new Rect(Hero.x,Hero.yMax+5,right,h-Hero.yMax-13);
            }
            float slotH=Touch,modelW=Hero.width*(Tall?.48f:.46f);
            Model=new Rect(Hero.x+4,Hero.y+4,modelW-8,Hero.height-slotH-10);
            Stats=new Rect(Hero.x+modelW,Hero.y+4,Hero.width-modelW-4,Hero.height-slotH-9);
            Slots=new Rect(Hero.x+4,Hero.yMax-slotH-3,Hero.width-8,slotH);
            Columns=Tall?(w>=760?6:5):LargeTargets?2:w>=760?5:4;
            float desiredCell=Grid.width/Columns;
            // Fit to available height; do not make a short row by drawing a
            // full square across pager or detail. Keep cell touch width.
            CellSize=Mathf.Min(desiredCell,Grid.height);
            Rows=Mathf.Clamp(Mathf.FloorToInt(Grid.height/CellSize),1,12);
            Equip=new Rect(Detail.x+4,Detail.yMax-Touch-3,Detail.width-8,Touch);
            float pagerButton=Mathf.Max(53,Touch);
            Prev=new Rect(Pager.x,Pager.y,pagerButton,Touch);
            Next=new Rect(Prev.xMax+5,Pager.y,pagerButton,Touch);
            PagerInfo=new Rect(Next.xMax+6,Pager.y+2,Pager.xMax-Next.xMax-6,Pager.height-4);
            RotateLeft=new Rect(Model.x+2,Model.yMax-Touch-2,Touch,Touch);
            RotateRight=new Rect(Model.xMax-Touch-2,Model.width>=2*Touch+6?Model.yMax-Touch-2:Model.y+2,Touch,Touch);
            // Three lines always fit above the primary action: full name,
            // comparison, quality/durability/enchantment. Resources use the
            // same region; hidden actions cannot consume a touch target.
            float infoHeight=Equip.y-Detail.y-5,line=infoHeight/3;
            // Full-width name first (important even for long Cyrillic gear
            // names), then artwork beside comparison and condition.
            ItemName=new Rect(Detail.x+6,Detail.y+2,Detail.width-10,line);
            float iconSize=Mathf.Min(Tall?76:36,line*2-2);
            ItemIcon=new Rect(Detail.x+6,ItemName.yMax,iconSize,iconSize);
            float textX=ItemIcon.xMax+5,textW=Detail.xMax-textX-4;
            ItemEffect=new Rect(textX,ItemName.yMax,textW,line);
            ItemCondition=new Rect(textX,ItemEffect.yMax,textW,line);

        }
        // A selected item's full catalog name remains visible in Details.
        // Compact inventory captions are deliberately human-readable aliases
        // rather than clipping long Cyrillic words across adjacent tiles.
        public static string TileName(string id,string name){switch(id){
            case "wood":return "Дерево";case "iron_ore":return "Железн.\nруда";case "web":return "Паутин.\nволокно";
            case "pearl":return "Жемчуг";case "iron_ingot":return "Железн.\nслиток";case "nails":return "Заклёпки";
            case "reinforced_armor":return "Усилен.\nдоспех";case "wooden_armor":return "Дерев.\nброня";case "iron_armor":return "Железн.\nпанцирь";
            case "wing_lining":return "Подклад.\nкрыльев";case "scale_cape":return "Чешуйч.\nплащ";case "pearl_ring":return "Жемчуж.\nкольцо";
            case "pearl_infusion":return "Жемчуж.\nнастой";case "ash_smoke":return "Дым\nпечати";case "glass_lens":return "Стекл.\nлинза";
            case "ship_plank":return "Кораб.\nдоска";case "sword":return "Клинок";case "travel_bread":return "Походн.\nхлеб";
            case "stone_arch":return "Камен.\nарка";case "cut_crystal":return "Гранён.\nкристалл";case "realm_relic":return "Царская\nреликвия";
            case "seal_fragment":return "Часть\nпечати";default:return name??"—";
        }}
        public static bool TapMapMatches(Rect painted,Rect current,bool ready)=>ready&&painted.Equals(current);
        // Consume a painted map at most once: callbacks may change page, buy,
        // open a keyboard, close or reopen the overlay.
        public static bool TryConsumeTap(Rect painted,Rect current,ref bool ready,List<KeyValuePair<Rect,Action>> taps,Vector2 logical)
        {
            if(!TapMapMatches(painted,current,ready))return false;
            for(int i=0;i<taps.Count;i++){
                var hit=taps[i];
                if(!hit.Key.Contains(logical))continue;
                ready=false;taps.Clear();
                hit.Value();return true;
            }
            return false;
        }
        public Rect Filter(int i){float gap=4;float w=(Filters.width-gap*(FilterColumns-1))/FilterColumns;return new Rect(Filters.x+(i%FilterColumns)*(w+gap),Filters.y+(i/FilterColumns)*(Touch+gap),w,Touch);}
        public Rect Cell(int i)=>new Rect(Grid.x+(i%Columns)*CellSize,Grid.y+(i/Columns)*CellSize,CellSize-4,CellSize-4);
        public Rect Slot(int i){float w=Slots.width/3;return new Rect(Slots.x+i*w,Slots.y,w-3,Slots.height);}
        public Rect CellLabel(Rect cell)=>new Rect(cell.x+4,cell.yMax-LabelHeight-2,cell.width-8,LabelHeight);
        public Rect CellArt(Rect cell)=>new Rect(cell.x+5,cell.y+4,cell.width-10,cell.height-LabelHeight-8);
        public Rect CellCount(Rect cell)=>new Rect(cell.x+4,cell.y+3,cell.width-8,CountHeight);
    }
}
