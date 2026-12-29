using UnityEngine;
namespace SealUnity
{
    // Real inventory layout. Coordinates are safe-area logical units, not
    // raw pixels. Wide view shows bag + character; tall view stacks them.
    public readonly struct RealmInventoryLayout
    {
        public readonly Rect Grid,Hero,Model,Stats,Slots,Detail,Pager,Equip;
        public readonly int Columns,Rows;
        public int PerPage=>Columns*Rows;
        public readonly float CellSize;
        public readonly bool Tall;
        public RealmInventoryLayout(float w,float h)
        {
            Tall=h>w*1.12f;
            if(Tall){
                float heroH=Mathf.Min(304,Mathf.Max(205,h*.27f));
                Hero=new Rect(10,91,w-20,heroH);float detailH=Mathf.Clamp(h*.20f,154,220);
                Detail=new Rect(10,h-detailH-8,w-20,detailH);
                Grid=new Rect(10,Hero.yMax+9,w-20,Mathf.Max(65,Detail.y-Hero.yMax-58));
                Pager=new Rect(10,Detail.y-45,w-20,40);
            }else{
                float left=Mathf.Round(w*.545f)-14;
                Grid=new Rect(10,91,left,h-147);
                Pager=new Rect(10,h-50,left,43);
                float right=w-Grid.xMax-18;float heroH=Mathf.Clamp((h-98)*.62f,164,Mathf.Max(164,h-185));
                Hero=new Rect(Grid.xMax+8,91,right,heroH);
                Detail=new Rect(Hero.x,Hero.yMax+5,right,Mathf.Max(82,h-Hero.yMax-13));
            }
            float slotH=Tall?46:37;float modelW=Hero.width*(Tall?.48f:.46f);
            Model=new Rect(Hero.x+4,Hero.y+4,modelW-8,Hero.height-slotH-10);
            Stats=new Rect(Hero.x+modelW,Hero.y+4,Hero.width-modelW-4,Hero.height-slotH-9);
            Slots=new Rect(Hero.x+4,Hero.yMax-slotH-3,Hero.width-8,slotH);
            Columns=Tall?(w>=760?6:5):w>=760?5:4;
            CellSize=Mathf.Min(Grid.width/Columns,Mathf.Max(42,Grid.height/2));
            Rows=Mathf.Clamp(Mathf.FloorToInt(Grid.height/CellSize),1,12);
            float actionH=Tall?42:36;
            Equip=new Rect(Detail.x+4,Detail.yMax-actionH-3,Detail.width-8,actionH);
        }
        public Rect Cell(int i)=>new Rect(Grid.x+(i%Columns)*CellSize,Grid.y+(i/Columns)*CellSize,CellSize-4,CellSize-4);
        public Rect Slot(int i){float w=Slots.width/3;return new Rect(Slots.x+i*w,Slots.y,w-3,Slots.height);}
    }
}
