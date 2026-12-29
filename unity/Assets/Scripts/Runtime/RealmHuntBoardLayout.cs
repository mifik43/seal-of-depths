using System;

namespace SealUnity
{
    // Shared presentation geometry; standalone host tests and preview renderer
    // use exactly these screen-safe coordinates, without Unity dependencies.
    public readonly struct HuntRect
    {
        public readonly float X,Y,W,H;
        public float Right=>X+W;
        public float Bottom=>Y+H;
        public HuntRect(float x,float y,float w,float h){X=x;Y=y;W=w;H=h;}
        public bool Contains(HuntRect r)=>r.W>0&&r.H>0&&r.X>=X-.01f&&r.Y>=Y-.01f&&r.Right<=Right+.01f&&r.Bottom<=Bottom+.01f;
        public bool Overlaps(HuntRect r)=>X<r.Right&&Right>r.X&&Y<r.Bottom&&Bottom>r.Y;
    }
    public readonly struct RealmHuntBoardLayout
    {
        public readonly HuntRect Screen,Header,HeaderTitle,HeaderSubtitle,Close,Art,ArtLabel,Card,Title,Status,Objective,ProgressLabel,ProgressTrack,RewardXp,RewardGold,Note,Action;
        public readonly float Scale,Touch;
        public readonly int HeaderFont,TitleFont,BodyFont,SmallFont,ButtonFont;
        public readonly bool Tall;
        public static float MobileScale(float w,float h)=>Math.Max(.2f,Math.Min(w/620f,h/360f));
        public RealmHuntBoardLayout(float w,float h,float scale)
        {
            Scale=Math.Max(.2f,scale);Tall=h>w*1.12f;Screen=new HuntRect(0,0,w,h);
            Touch=Math.Max(44f,(float)Math.Ceiling(44/Scale));
            float margin=Math.Max(9,Touch*.13f),gap=Math.Max(7,Touch*.10f);
            HeaderFont=Math.Max(20,Math.Min(34,(int)Math.Ceiling(15/Scale)));
            TitleFont=Math.Max(20,Math.Min(32,(int)Math.Ceiling(15/Scale)));
            BodyFont=Math.Max(14,Math.Min(25,(int)Math.Ceiling(12/Scale)));
            SmallFont=Math.Max(12,Math.Min(22,(int)Math.Ceiling(10.5f/Scale)));
            ButtonFont=Math.Max(16,Math.Min(28,(int)Math.Ceiling(13/Scale)));
            float hh=Math.Max(Touch,HeaderFont+SmallFont+8),cw=Math.Max(110,Touch*1.70f);
            Header=new HuntRect(margin,margin,w-cw-3*margin,hh);
            HeaderTitle=new HuntRect(Header.X,Header.Y,Header.W,hh*.58f);
            HeaderSubtitle=new HuntRect(Header.X,HeaderTitle.Bottom,Header.W,hh*.42f);
            Close=new HuntRect(w-margin-cw,margin,cw,hh);
            float top=Header.Bottom+gap,height=h-top-margin;
            if(Tall){
                float ah=Math.Min(520,Math.Max(180,height*.43f));
                Art=new HuntRect(margin,top,w-2*margin,ah);
                Card=new HuntRect(margin,Art.Bottom+gap,w-2*margin,h-Art.Bottom-gap-margin);
            }else{
                float aw=Math.Min((w-2*margin-gap)*.39f,Math.Max(175,height*1.10f));
                Art=new HuntRect(margin,top,aw,height);
                Card=new HuntRect(Art.Right+gap,top,w-Art.Right-gap-margin,height);
            }
            float labelH=Math.Max(28,SmallFont*2);
            ArtLabel=new HuntRect(Art.X+3,Art.Bottom-labelH-3,Art.W-6,labelH);
            float pad=Math.Max(10,Touch*.14f),x=Card.X+pad,y=Card.Y+pad,width=Card.W-2*pad;
            float available=Card.H-2*pad;
            Action=new HuntRect(x,Card.Bottom-pad-Touch,width,Touch);
            float content=available-Touch-5*gap;
            float titleH=content*.185f,objectiveH=content*.225f,progressH=content*.18f,rewardH=content*.255f,noteH=content*.155f;
            float statusW=Math.Min(width*.36f,Math.Max(112,SmallFont*8.6f));
            Title=new HuntRect(x,y,width-statusW-gap,titleH);
            float statusH=Math.Min(titleH,Math.Max(30,SmallFont*2.1f));
            Status=new HuntRect(Title.Right+gap,y+(titleH-statusH)*.5f,statusW,statusH);
            y+=titleH+gap;
            Objective=new HuntRect(x,y,width,objectiveH);
            y+=objectiveH+gap;
            float trackH=Math.Max(7,Math.Min(18,progressH*.28f));
            ProgressLabel=new HuntRect(x,y,width,progressH-trackH-2);
            ProgressTrack=new HuntRect(x,ProgressLabel.Bottom+2,width,trackH);
            y+=progressH+gap;
            RewardXp=new HuntRect(x,y,(width-gap)*.5f,rewardH);
            RewardGold=new HuntRect(RewardXp.Right+gap,y,RewardXp.W,rewardH);
            y+=rewardH+gap;
            Note=new HuntRect(x,y,width,noteH);
        }
        public HuntRect Segment(int index,int total)
        {
            if(index<0||total<1||index>=total)throw new ArgumentOutOfRangeException(nameof(index));
            float gap=Math.Max(3,ProgressTrack.H*.35f),w=(ProgressTrack.W-gap*(total-1))/total;
            return new HuntRect(ProgressTrack.X+index*(w+gap),ProgressTrack.Y,w,ProgressTrack.H);
        }
    }
}
