using UnityEngine;
namespace SealUnity
{
    /// A single safe-area-relative layout shared by rendering and touch hit tests.
    /// Portrait puts all four branches across the screen, with details below;
    /// landscape preserves the familiar tree and detail column. Value type,
    /// no frame allocations, no scroll or manually maintained hit rectangles.
    public readonly struct RealmTalentLayout
    {
        public readonly bool Tall,LargeTargets;
        public readonly Rect Header,Subtitle,Close,Tree,Detail,Name,Effect,Requirement,Learn;
        readonly float gap,cardW,cardH,labelH,iconSize;
        public int LabelSize=>LargeTargets?19:13;
        public int HeadingSize=>LargeTargets?24:19;
        public int TextSize=>LargeTargets?20:16;
        public int RequirementSize=>LargeTargets?18:14;
        public int ButtonSize=>LargeTargets?21:17;
        public RealmTalentLayout(float w,float h)
        {
            Tall=h>w*1.15f;LargeTargets=Tall||h>w*.85f;gap=LargeTargets?9:6;
            float closeW=LargeTargets?112:88,closeH=LargeTargets?76:44;
            Close=new Rect(w-closeW-10,8,closeW,closeH);
            Header=new Rect(12,7,w-closeW-31,LargeTargets?40:28);
            Subtitle=new Rect(12,LargeTargets?47:35,w-closeW-31,LargeTargets?35:23);
            if(Tall){
                // Even a small phone retains at least ~44px interactive targets.
                cardH=Mathf.Clamp((h-414)/3,100,182);
                Tree=new Rect(10,91,w-20,cardH*3+gap*2);
                Detail=new Rect(10,Tree.yMax+11,w-20,h-Tree.yMax-22);
            }else{
                float left=Mathf.Min(w*.67f,w-195);
                float top=LargeTargets?91:61;
                cardH=Mathf.Min(110,(h-top-13-gap*2)/3);
                Tree=new Rect(10,top,left-10,cardH*3+gap*2);
                Detail=new Rect(left+9,top,w-left-19,h-top-10);
            }
            cardW=(Tree.width-3*gap)/4;labelH=LargeTargets?48:34;
            iconSize=Mathf.Min(Tall?92:55,Mathf.Min(cardW-12,cardH-labelH-10));
            float pad=LargeTargets?14:8,buttonH=LargeTargets?76:46;
            Learn=new Rect(Detail.x+pad,Detail.yMax-buttonH-pad,Detail.width-2*pad,buttonH);
            Name=new Rect(Detail.x+pad,Detail.y+pad,Detail.width-2*pad,LargeTargets?(Tall?46:60):37);
            Effect=new Rect(Name.x,Name.yMax+4,Name.width,LargeTargets?62:58);
            Requirement=new Rect(Name.x,Effect.yMax+4,Name.width,Mathf.Max(22,Learn.y-Effect.yMax-10));
        }
        public Rect Card(int node)=>new Rect(Tree.x+(node%4)*(cardW+gap),Tree.y+(node/4)*(cardH+gap),cardW,cardH);
        public Rect Icon(int node){var c=Card(node);return new Rect(c.center.x-iconSize*.5f,c.y+(c.height-labelH-iconSize)*.5f,iconSize,iconSize);}
        public Rect Label(int node){var c=Card(node);return new Rect(c.x+3,c.yMax-labelH-2,c.width-6,labelH);}
        // A single unbreakable Cyrillic word can exceed a narrow cell even
        // when its nominal rectangle fits. Deliberate syllable breaks retain
        // readable type, while details always show the complete skill name.
        public int LabelSizeFor(int node)=>node==9&&LargeTargets&&Label(node).width<LabelSize*4.8f?18:LabelSize;
        public string DetailNameText(int node,string name)=>node==9&&Name.width<HeadingSize*8.6f?"Несокру-\nшимый":name;
        public string LabelText(int node,string name){
            float width=Label(node).width;
            if(node==9&&width<LabelSize*8.6f)return "Несокру-\nшимый";
            if(width<LabelSize*6.2f)switch(node){
                case 1:return "Стой-\nкость";case 3:return "Лов-\nкость";case 4:return "Оружей-\nник";
                case 6:return "Чаро-\nдей";case 7:return "Точ-\nность";case 10:return "Архи-\nмаг";
            }
            return name;
        }
        public int Hit(Vector2 p){for(int i=0;i<DemoProgress.TalentCount;i++)if(Card(i).Contains(p))return i;return -1;}
        public Rect Connector(int node){var c=Card(node);return new Rect(c.center.x-2,c.y-gap,4,gap);}
    }
}
