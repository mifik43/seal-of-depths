using System;
using UnityEngine;
namespace SealUnity
{
    // Character creation's first choice only; existing class and stat rules remain authoritative.
    public readonly struct RealmSelectionLayout
    {
        public readonly Rect Header,Menu,Details,Back,Next;
        public readonly float Scale,Width,Height,Unit;
        public readonly bool Compact,Wide,ShowRoles;
        public readonly int Font,Small,Heading;
        readonly float top,margin,gap,cardW,cardH;
        public RealmSelectionLayout(float width,float height,float scale)
        {
            Width=width;Height=height;Scale=Mathf.Max(.2f,scale);Unit=Mathf.Max(1,1/Scale);
            float pxW=width*Scale,pxH=height*Scale;
            Compact=pxH<260||pxW<300;Wide=pxW>=pxH*1.1f;
            float target=44*Unit;
            margin=Mathf.Max(6,10*Unit);gap=Mathf.Max(4,6*Unit);
            Font=Mathf.CeilToInt((Compact?11:14)*Unit);Small=Mathf.CeilToInt((Compact?10:12)*Unit);Heading=Mathf.CeilToInt((Compact?13:18)*Unit);
            float menuW=Mathf.Max(60*Unit,target),headerH=target;
            Header=new Rect(margin,margin,Mathf.Max(1,width-3*margin-menuW),headerH);
            Menu=new Rect(width-margin-menuW,margin,menuW,headerH);
            top=Header.yMax+gap;
            float bY=height-margin-target;
            float backW=Mathf.Min(width*.28f,112*Unit),nextW=Mathf.Min(width*.39f,168*Unit);
            Back=new Rect(margin,bY,backW,target);Next=new Rect(width-margin-nextW,bY,nextW,target);
            int cols=Wide?4:2,rows=4/cols;
            float detailH=Compact?0:Mathf.Min(72*Unit,(bY-top)*.24f);
            Details=new Rect(margin,bY-gap-detailH,width-margin*2,detailH);
            float end=Compact?bY-gap:Details.y-gap;
            cardW=(width-2*margin-(cols-1)*gap)/cols;
            float available=Mathf.Max(1,(end-top-(rows-1)*gap)/rows);
            ShowRoles=!Compact&&!Wide&&available>205*Unit;
            cardH=ShowRoles?Mathf.Min(available,cardW*.75f+105*Unit):available;
            if(ShowRoles)top+=(available-cardH)*rows*.5f;
        }
        public Rect Card(int i){if(i<0||i>3)throw new ArgumentOutOfRangeException(nameof(i));int cols=Wide?4:2;return new Rect(margin+i%cols*(cardW+gap),top+i/cols*(cardH+gap),cardW,cardH);}
        public Rect Art(int i){var c=Card(i);float pad=5*Unit;return Compact?new Rect(c.x,c.y,0,0):new Rect(c.x+pad,c.y+pad,c.width-2*pad,Mathf.Max(0,c.height-2*pad-(ShowRoles?84:57)*Unit));}
        public Rect Name(int i){var c=Card(i);float pad=3*Unit;float y=Compact?c.y+pad:Art(i).yMax;return new Rect(c.x+pad,y,c.width-2*pad,Compact?Mathf.Min(c.height*.52f,30*Unit):23*Unit);}
        public Rect Capital(int i){var c=Card(i);var n=Name(i);return new Rect(n.x,n.yMax,n.width,Compact?Mathf.Max(1,c.yMax-n.yMax-3*Unit):25*Unit);}
        public Rect Roles(int i){var c=Capital(i);return new Rect(c.x,c.yMax,c.width,ShowRoles?25*Unit:0);}
        public static string NativeClasses(Kingdom k){string classes="";for(int i=0;i<7;i++){var c=(RealmClass)i;if(RealmRules.Native(k,c))classes+=(classes.Length==0?"":", ")+RealmRules.ClassName(c);}return classes;}
    }
}
