using UnityEngine;

namespace SealUnity
{
    // One screen, no scroll or overlapping hero controls; each choice remains
    // accessible on a small landscape phone. Tap and desktop test share hitboxes.
    public sealed class RealmCreationHud:MonoBehaviour
    {
        public DemoBootstrap Game;
        Kingdom realm=Kingdom.Earth;
        RealmClass cls=RealmClass.Warrior;
        int[] points=new int[4];
        bool lore=true;
        GUIStyle title,label,button;
        Rect Safe=>Screen.safeArea.width>0?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
        float Scale=>DemoHud.LayoutScale(Safe.width,Safe.height,true);
        float W=>Safe.width/Scale;
        float H=>Safe.height/Scale;
        int Left=>RealmRules.Bonus(realm,cls)-points[0]-points[1]-points[2]-points[3];
        Rect RealmRect(int i)=>new Rect(10,H*.295f+i*47,W*.27f-14,43);
        Rect ClassRect(int i)=>new Rect(W*.285f+(i%2)*(W*.146f),H*.295f+(i/2)*47,W*.14f-2,43);
        Rect MinusRect(int i)=>new Rect(W*.78f,H*.295f+i*47,43,43);
        Rect PlusRect(int i)=>new Rect(W-51,H*.295f+i*47,43,43);
        Rect Start=>new Rect(W*.28f,H-53,W*.44f,45);
        Rect Intro=>new Rect(W*.26f,H-68,W*.48f,52);
        void Change(Kingdom k,RealmClass c){if(realm==k&&cls==c)return;realm=k;cls=c;points=new int[4];}
        void Click(Vector2 p)
        {
            if(lore){if(Intro.Contains(p))lore=false;return;}
            for(int i=0;i<4;i++)if(RealmRect(i).Contains(p)){Change((Kingdom)i,cls);return;}
            for(int i=0;i<7;i++)if(ClassRect(i).Contains(p)){Change(realm,(RealmClass)i);return;}
            for(int i=0;i<4;i++){
                if(MinusRect(i).Contains(p)){if(points[i]>0)points[i]--;return;}
                if(PlusRect(i).Contains(p)){if(Left>0)points[i]++;return;}
            }
            if(Start.Contains(p)&&Left==0)Game.CreateCharacter(new RealmCharacter(realm,cls,points));
        }
        void Update()
        {
            if(Game==null||!Game.CreationOpen)return;
            foreach(Touch t in Input.touches)
                if(t.phase==TouchPhase.Began)Click(new Vector2((t.position.x-Safe.x)/Scale,(Safe.yMax-t.position.y)/Scale));
            if(!Game.Hero.TouchMode&&Input.GetMouseButtonDown(0))Click(new Vector2((Input.mousePosition.x-Safe.x)/Scale,(Safe.yMax-Input.mousePosition.y)/Scale));
        }
        void Styles()
        {
            title=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            title.normal.textColor=new Color(.97f,.81f,.46f);
            label=new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true};label.normal.textColor=Color.white;
            button=new GUIStyle(GUI.skin.box){fontSize=15,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};button.normal.textColor=Color.white;
        }
        void Box(Rect r,string value,bool selected=false)
        {
            var c=GUI.backgroundColor;GUI.backgroundColor=selected?new Color(.83f,.65f,.30f):new Color(.18f,.31f,.43f);
            GUI.Box(r,value,button);GUI.backgroundColor=c;
        }
        void OnGUI()
        {
            if(Game==null||!Game.CreationOpen)return;
            if(title==null)Styles();
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(Safe.x,Screen.height-Safe.yMax,0),Quaternion.identity,new Vector3(Scale,Scale,1))*old;
            var color=GUI.color;GUI.color=new Color(.025f,.055f,.095f,.965f);GUI.DrawTexture(new Rect(0,0,W,H),Texture2D.whiteTexture);GUI.color=color;
            GUI.Label(new Rect(0,8,W,34),lore?"ПЕЧАТЬ ГЛУБИН · ВЕК ПЕРЕМИРИЯ":"ПРОИСХОЖДЕНИЕ И ПРИЗВАНИЕ",title);
            if(lore){
                GUI.Label(new Rect(W*.10f,H*.20f,W*.80f,H*.55f),"Много веков назад исчез король Земного царства. Царь Подземного царства попытался покорить опустевший престол; война охватила Небо, Воды и Глубины. Когда иссякли армии, четыре царства заключили перемирие. Теперь они снова собирают войска. Ты можешь родиться в любой столице и выбрать любое призвание. Судьба пропавшего короля остаётся тайной.",label);
                Box(Intro,"СОЗДАТЬ ГЕРОЯ",true);
            }else{
                GUI.Label(new Rect(10,43,W-20,58),RealmRules.Capital(realm)+" · "+RealmRules.Traits(realm)+"\n"+RealmRules.Specialty(cls)+(RealmRules.Native(realm,cls)?" · родное призвание +10":" · свободное призвание, без бонуса"),label);
                for(int i=0;i<4;i++)Box(RealmRect(i),RealmRules.Name((Kingdom)i),realm==(Kingdom)i);
                for(int i=0;i<7;i++)Box(ClassRect(i),RealmRules.ClassName((RealmClass)i)+(RealmRules.Native(realm,(RealmClass)i)?" +":""),cls==(RealmClass)i);
                string[] names={"Сила","Ловкость","Интеллект","Зоркость"};
                for(int i=0;i<4;i++){
                    var r=PlusRect(i);GUI.Label(new Rect(W*.59f,r.y,W*.185f,43),names[i]+"\n"+(RealmRules.BaseStat+RealmRules.ClassStatBonus(cls,i)+points[i]),label);
                    Box(MinusRect(i),"−");Box(r,"+",Left>0);
                }
                Box(Start,Left==0?"НАЧАТЬ В "+RealmRules.Capital(realm).ToUpperInvariant():"Распредели ещё "+Left,Left==0);
            }
            GUI.matrix=old;
        }
    }
}
