using System;
namespace SealUnity
{
    public enum RealmMenuShortcut { Hero, Inventory, Atlas, Journal, Characters, Controls, Graphics, Update, Exit, Coop, Feedback }
    public readonly struct MenuRect
    {
        public readonly float X,Y,W,H;
        public float Right=>X+W; public float Bottom=>Y+H;
        public float CenterX=>X+W*.5f; public float CenterY=>Y+H*.5f;
        public MenuRect(float x,float y,float w,float h){X=x;Y=y;W=w;H=h;}
        public MenuRect Inset(float n)=>new MenuRect(X+n,Y+n,W-2*n,H-2*n);
        public bool Contains(float x,float y)=>x>=X&&x<Right&&y>=Y&&y<Bottom;
        public bool Contains(MenuRect r)=>r.W>0&&r.H>0&&r.X>=X-.01f&&r.Y>=Y-.01f&&r.Right<=Right+.01f&&r.Bottom<=Bottom+.01f;
        public bool Overlaps(MenuRect r)=>X<r.Right-.01f&&Right>r.X+.01f&&Y<r.Bottom-.01f&&Bottom>r.Y+.01f;
    }
    // Safe-area relative geometry for right drawer and the existing full sheets.
    public readonly struct RealmMenuLayout
    {
        public const int ShortcutCount=8, SettingCount=10;
        public static RealmMenuShortcut ShortcutAction(int i)=>i<6?(RealmMenuShortcut)i:(RealmMenuShortcut)(i+1);
        public readonly MenuRect Screen,Drawer,DrawerHeading,DrawerClose,DrawerGrid,DrawerNote,Header,Subtitle,FullNote,FullRows,SlotGrid,SlotBack,SlotNote,ConfirmPrompt,ConfirmActions,SettingsGrid;
        public readonly float Scale,Touch,Gap;
        public readonly int DrawerColumns,DrawerRows,TitleFont,BodyFont,SmallFont,ButtonFont,SettingsColumns,SettingsRows;
        public readonly bool Tall;
        public RealmMenuLayout(float w,float h,float scale)
        {
            Scale=Math.Max(.2f,scale);Screen=new MenuRect(0,0,w,h);Tall=h>w*1.12f;
            Touch=Math.Max(44,(float)Math.Ceiling(44/Scale));Gap=Math.Max(5,Touch*.08f);
            float margin=Math.Max(8,Touch*.12f);
            TitleFont=Math.Max(20,Math.Min(30,(int)Math.Ceiling(16/Scale)));
            BodyFont=Math.Max(15,Math.Min(25,(int)Math.Ceiling(12/Scale)));
            SmallFont=Math.Max(13,Math.Min(22,(int)Math.Ceiling(11/Scale)));
            ButtonFont=Math.Max(16,Math.Min(26,(int)Math.Ceiling(13/Scale)));
            float drawerW=Tall?w*.68f:Math.Min(w*.53f,Math.Max(310,w*.37f));
            // Right pane preserves a large visible portion of the paused world.
            float noteH=Math.Max(SmallFont*3.3f,Touch);
            float maxGrid=h-4*margin-Touch-noteH-2*Gap;
            DrawerColumns=maxGrid>=5*Touch+4*Gap?2:3;
            DrawerRows=(ShortcutCount+DrawerColumns-1)/DrawerColumns;
            float gridH=Math.Min(maxGrid,DrawerRows*Touch*1.42f+(DrawerRows-1)*Gap);
            float drawerH=2*margin+Touch+noteH+2*Gap+gridH;
            Drawer=new MenuRect(w-margin-drawerW,(h-drawerH)*.5f,drawerW,drawerH);
            var d=Drawer.Inset(margin);
            float closeW=Math.Min(d.W*.46f,Math.Max(Touch*1.5f,92));
            DrawerHeading=new MenuRect(d.X,d.Y,d.W-closeW-Gap,Touch);
            DrawerClose=new MenuRect(d.Right-closeW,d.Y,closeW,Touch);
            DrawerNote=new MenuRect(d.X,d.Bottom-noteH,d.W,noteH);
            DrawerGrid=new MenuRect(d.X,DrawerHeading.Bottom+Gap,d.W,gridH);
            float headerH=Math.Max(TitleFont+5,Touch*.60f),subH=Math.Max(SmallFont+5,Touch*.38f);
            Header=new MenuRect(margin,margin,w-2*margin,headerH);
            Subtitle=new MenuRect(margin,Header.Bottom+Gap,w-2*margin,subH);
            float width=Math.Min(w-2*margin,Math.Max(472,Touch*6)),x=(w-width)*.5f;
            float footerH=Math.Max(SmallFont*2.7f,Touch*.55f);
            FullNote=new MenuRect(margin,h-margin-footerH,w-2*margin,footerH);
            float fullTop=Subtitle.Bottom+Gap;
            float rowH=Math.Min(Touch*1.30f,(FullNote.Y-Gap-fullTop-3*Gap)/4);
            FullRows=new MenuRect(x,fullTop,width,4*rowH+3*Gap);
            // Seven controls + connection + graphics + back. On short landscape screens
            // three columns keep full physical touch height; tall views prefer
            // two columns with the familiar wider labels.
            SettingsGrid=FullRows;
            SettingsColumns=(SettingsGrid.H-4*Gap)/5>=Touch?2:3;
            SettingsRows=(SettingCount+SettingsColumns-1)/SettingsColumns;

            SlotBack=new MenuRect(margin,h-margin-Touch,Math.Max(Touch*1.9f,130),Touch);
            SlotNote=new MenuRect(margin,SlotBack.Y-Gap-footerH,w-2*margin,footerH);
            float slotTop=Header.Bottom+Gap;
            SlotGrid=new MenuRect(margin,slotTop,w-2*margin,SlotNote.Y-slotTop-Gap);
            ConfirmActions=new MenuRect(x,FullNote.Y-Gap-Touch,width,Touch);
            ConfirmPrompt=new MenuRect(x,Header.Bottom+Gap,width,ConfirmActions.Y-Header.Bottom-2*Gap);
        }
        static MenuRect Cell(MenuRect box,int index,int columns,int rows,float gap)
        {
            float w=(box.W-(columns-1)*gap)/columns,h=(box.H-(rows-1)*gap)/rows;
            return new MenuRect(box.X+index%columns*(w+gap),box.Y+index/columns*(h+gap),w,h);
        }
        public MenuRect DrawerFeedback=>DrawerNote;
        public MenuRect Shortcut(int i)=>Cell(DrawerGrid,i,DrawerColumns,DrawerRows,Gap);
        public MenuRect Row(int i)=>Cell(FullRows,i,1,4,Gap);
        public MenuRect HalfRow(int row,int column)=>Cell(Row(row),column,2,1,Gap);
        public MenuRect Setting(int i)=>Cell(SettingsGrid,i,SettingsColumns,SettingsRows,Gap);
        public MenuRect Slot(int i)=>Cell(SlotGrid,i,2,2,Gap);
        public MenuRect SlotSelect(int i,bool occupied){var r=Slot(i);return new MenuRect(r.X,r.Y,occupied?r.W-Touch-Gap:r.W,r.H);}
        public MenuRect SlotActions(int i){var r=Slot(i);return new MenuRect(r.Right-Touch,r.Y,Touch,Touch);}
        public MenuRect Confirm(int i)=>Cell(ConfirmActions,i,2,1,Gap);
    }
}
