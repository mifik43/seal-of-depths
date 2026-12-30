using System;

namespace SealUnity
{
    public enum HeroProfileHit { Blocked, Close, Overview, Talents, Journey, RotateLeft, RotateRight }
    public readonly struct ProfileRect
    {
        public readonly float X,Y,W,H;
        public float Right=>X+W;
        public float Bottom=>Y+H;
        public float CenterX=>X+W*.5f;
        public float CenterY=>Y+H*.5f;
        public ProfileRect(float x,float y,float w,float h){X=x;Y=y;W=w;H=h;}
        public ProfileRect Inset(float n)=>new ProfileRect(X+n,Y+n,W-2*n,H-2*n);
        public bool Contains(float x,float y)=>x>=X&&x<Right&&y>=Y&&y<Bottom;
        public bool Contains(ProfileRect r)=>r.W>0&&r.H>0&&r.X>=X-.01f&&r.Y>=Y-.01f&&r.Right<=Right+.01f&&r.Bottom<=Bottom+.01f;
        public bool Overlaps(ProfileRect r)=>X<r.Right-.01f&&Right>r.X+.01f&&Y<r.Bottom-.01f&&Bottom>r.Y+.01f;
    }

    /// One safe-area-relative layout for the drawing and touch hit test.
    /// Dimensions are logical; minimum targets are at least 44 physical px
    /// at every supported mobile orientation and screen scale.
    public readonly struct RealmProfileLayout
    {
        public readonly ProfileRect Screen,Header,HeaderTitle,HeaderSubtitle,Close,Tabs,Body,Portrait,PortraitArt,PortraitTitle,
            PortraitGear,RotateLeft,RotateRight,Stats,StatsBars,Attributes,Combat,JourneyGrid;
        public readonly float Scale,Touch,Gap;
        public readonly bool Tall;
        public readonly int TitleFont,BodyFont,SmallFont,ButtonFont;
        readonly float inset;
        public RealmProfileLayout(float w,float h,float scale)
        {
            Scale=Math.Max(.2f,scale);Screen=new ProfileRect(0,0,w,h);Tall=h>w*1.12f;
            Touch=Math.Max(42f,(float)Math.Ceiling(44/Scale));Gap=Math.Max(5,Touch*.09f);inset=Math.Max(7,Touch*.10f);
            float margin=Math.Max(8,Touch*.12f),closeW=Math.Max(82,Touch*1.5f);
            TitleFont=Math.Max(19,Math.Min(30,(int)Math.Ceiling(16/Scale)));
            BodyFont=Math.Max(15,Math.Min(26,(int)Math.Ceiling(13/Scale)));
            SmallFont=Math.Max(13,Math.Min(22,(int)Math.Ceiling(11/Scale)));
            ButtonFont=Math.Max(16,Math.Min(27,(int)Math.Ceiling(13/Scale)));
            float hh=Math.Max(Touch,TitleFont+SmallFont+6);
            Header=new ProfileRect(margin,margin,w-closeW-3*margin,hh);
            HeaderTitle=new ProfileRect(Header.X,Header.Y,Header.W,hh*.55f);
            HeaderSubtitle=new ProfileRect(Header.X,HeaderTitle.Bottom,Header.W,hh*.45f);
            Close=new ProfileRect(w-closeW-margin,margin,closeW,hh);
            Tabs=new ProfileRect(margin,Header.Bottom+Gap,w-2*margin,Touch);
            float top=Tabs.Bottom+Gap;Body=new ProfileRect(margin,top,w-2*margin,h-top-margin);
            if(Tall){
                float height=Body.H*.49f;
                Portrait=new ProfileRect(Body.X,Body.Y,Body.W,height);
                Stats=new ProfileRect(Body.X,Portrait.Bottom+Gap,Body.W,Body.Bottom-Portrait.Bottom-Gap);
            }else{
                float width=Math.Min(Body.W*.43f,Body.H*1.25f);
                Portrait=new ProfileRect(Body.X,Body.Y,width,Body.H);
                Stats=new ProfileRect(Portrait.Right+Gap,Body.Y,Body.Right-Portrait.Right-Gap,Body.H);
            }
            var pr=Portrait.Inset(inset);
            // Tall paper doll is central; fixed button row never covers gear text.
            PortraitTitle=new ProfileRect(pr.X,pr.Y,pr.W,Math.Max(SmallFont*1.45f,Touch*.45f));
            float gh=Tall?Math.Max(3*SmallFont*1.35f,Touch*.90f):Math.Max(3*SmallFont*1.20f,Touch*.88f);
            PortraitGear=new ProfileRect(pr.X,pr.Bottom-gh,pr.W,gh);
            float buttonW=Math.Max(Touch,Math.Min(pr.W*.25f,Touch*1.35f));
            RotateLeft=new ProfileRect(pr.X,PortraitGear.Y-Gap-Touch,buttonW,Touch);
            RotateRight=new ProfileRect(pr.Right-buttonW,RotateLeft.Y,buttonW,Touch);
            // The arrows occupy the sides of the model's lower region, so no
            // vertical row is wasted in landscape. The image remains disjoint.
            PortraitArt=new ProfileRect(RotateLeft.Right+Gap,PortraitTitle.Bottom+Gap,
                Math.Max(1,RotateRight.X-RotateLeft.Right-2*Gap),PortraitGear.Y-PortraitTitle.Bottom-2*Gap);
            var sr=Stats.Inset(inset);float bands=sr.H-2*Gap;
            float barHeight=bands*.34f,attributeHeight=bands*.31f;
            StatsBars=new ProfileRect(sr.X,sr.Y,sr.W,barHeight);
            Attributes=new ProfileRect(sr.X,StatsBars.Bottom+Gap,sr.W,attributeHeight);
            Combat=new ProfileRect(sr.X,Attributes.Bottom+Gap,sr.W,sr.Bottom-Attributes.Bottom-Gap);
            JourneyGrid=Body;
        }
        public ProfileRect Tab(int i)=>Cell(Tabs,i,3,1,Gap);
        public ProfileRect Bar(int i)=>Cell(StatsBars,i,1,3,Gap*.45f);
        public ProfileRect Attribute(int i)=>Cell(Attributes,i,2,2,Gap*.62f);
        public ProfileRect CombatStat(int i)=>Cell(Combat,i,2,2,Gap*.62f);
        public ProfileRect Milestone(int i)=>Cell(JourneyGrid,i,2,4,Gap);
        public ProfileRect GearLine(int i)=>Cell(PortraitGear,i,1,3,0);
        static ProfileRect Cell(ProfileRect box,int index,int columns,int rows,float gap)
        {
            float w=(box.W-(columns-1)*gap)/columns,h=(box.H-(rows-1)*gap)/rows;
            return new ProfileRect(box.X+index%columns*(w+gap),box.Y+index/columns*(h+gap),w,h);
        }
        public HeroProfileHit Hit(HeroProfilePage page,float x,float y)
        {
            if(Close.Contains(x,y))return HeroProfileHit.Close;
            if(Tab(0).Contains(x,y))return HeroProfileHit.Overview;
            if(Tab(1).Contains(x,y))return HeroProfileHit.Talents;
            if(Tab(2).Contains(x,y))return HeroProfileHit.Journey;
            if(page==HeroProfilePage.Overview){if(RotateLeft.Contains(x,y))return HeroProfileHit.RotateLeft;if(RotateRight.Contains(x,y))return HeroProfileHit.RotateRight;}
            return HeroProfileHit.Blocked;
        }
    }
}
