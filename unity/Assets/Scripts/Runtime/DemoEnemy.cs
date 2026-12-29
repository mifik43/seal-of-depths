using UnityEngine;

namespace SealUnity
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class DemoEnemy : MonoBehaviour
    {
        public string Title {get;private set;}
        public int MaxHp {get;private set;}
        public int Hp {get;private set;}
        public bool Boss {get;private set;}
        public bool Dead => Hp<=0;
        public bool Aggro {get;private set;}
        public bool WindingUp => windup>0;
        DemoBootstrap game;
        CharacterController body;
        Transform rig,arm,legA,legB;
        Vector3 home;
        float age,windup,cooldown,stagger,fall,gravity;
        public static DemoEnemy Create(DemoBootstrap game,DemoPalette p,Transform zone,Vector3 position,bool boss)
        {
            var n=Geometry.Group(boss?"Moonstone guardian":"Crypt sentinel",zone,position);
            var e=n.AddComponent<DemoEnemy>();e.game=game;e.Boss=boss;e.Title=boss?"Страж Лунного камня":"Проклятый часовой";
            e.Hp=e.MaxHp=boss?155:68;e.home=n.transform.position;
            e.body=n.GetComponent<CharacterController>();e.body.height=boss?2.36f:1.88f;e.body.radius=.32f;e.body.center=Vector3.up*(e.body.height*.5f);
            e.rig=Geometry.Group("Armoured enemy rig",n.transform,Vector3.zero).transform;
            if(boss)e.rig.localScale=Vector3.one*1.25f;
            var r=e.rig;
            Geometry.MeshObject("Overlapping armour cuirass",r,new Vector3(0,.84f,0),Geometry.Lathe("Forged torso",new[]{new Vector2(.18f,0),new Vector2(.26f,.12f),new Vector2(.23f,.25f),new Vector2(.32f,.52f),new Vector2(.23f,.62f)},24),p.steel);
            Geometry.Ball("Helmet",r,new Vector3(0,1.66f,0),new Vector3(.38f,.43f,.37f),p.steel);
            Geometry.Box("Visor slit",r,new Vector3(0,1.67f,.18f),new Vector3(.24f,.045f,.035f),p.dark);
            Geometry.Ball("Spectral eyes",r,new Vector3(0,1.67f,.205f),new Vector3(.19f,.032f,.018f),p.glow);
            Geometry.Cylinder("Belt",r,new Vector3(0,.96f,0),.24f,.11f,p.leather);
            Geometry.Box("Crest",r,new Vector3(0,1.23f,.245f),new Vector3(.16f,.19f,.045f),p.brass);
            for(int i=-1;i<=1;i+=2)
            {
                var leg=Geometry.Group("Articulated leg",r,new Vector3(i*.15f,.84f,0)).transform;
                Geometry.Ball("Greave",leg,new Vector3(0,-.39f,0),new Vector3(.22f,.72f,.24f),p.steel);
                Geometry.Ball("Boot",leg,new Vector3(0,-.73f,.075f),new Vector3(.22f,.20f,.34f),p.leather);
                var a=Geometry.Group("Articulated arm",r,new Vector3(i*.34f,1.37f,0)).transform;
                Geometry.Ball("Pauldron",a,Vector3.zero,new Vector3(.27f,.25f,.31f),p.steel);
                Geometry.Ball("Vambrace",a,new Vector3(0,-.32f,0),new Vector3(.19f,.50f,.20f),p.steel);
                Geometry.Ball("Gauntlet",a,new Vector3(0,-.59f,0),new Vector3(.16f,.20f,.18f),p.leather);
                if(i==1){
                    e.arm=a;
                    Geometry.Cylinder("Sword grip",a,new Vector3(0,-.57f,.12f),.035f,.25f,p.leather,new Vector3(90,0,0));
                    Geometry.Box("Sword guard",a,new Vector3(0,-.57f,.24f),new Vector3(.25f,.05f,.06f),p.brass);
                    Geometry.Box("Iron blade",a,new Vector3(0,-.57f,.56f),new Vector3(.07f,.045f,.63f),p.steel);
                }else Geometry.Ball("Round shield",a,new Vector3(-.05f,-.2f,.17f),new Vector3(.48f,.65f,.14f),p.oak);
                if(i<0)e.legA=leg;else e.legB=leg;
            }
            return e;
        }
        public void Hit(int damage)
        {
            if(Dead||damage<=0)return;
            Aggro=true;Hp=Mathf.Max(0,Hp-damage);stagger=.16f;
            if(Dead){body.enabled=false;game.EnemyDefeated(this);}
        }
        void Update()
        {
            if(!game||!game.Hero)return;
            float dt=Time.deltaTime;
            if(Dead){fall=Mathf.MoveTowards(fall,85,dt*230);rig.localRotation=Quaternion.Euler(0,0,fall);return;}
            var hero=game.Hero;
            age+=dt;cooldown=Mathf.Max(0,cooldown-dt);stagger=Mathf.Max(0,stagger-dt);
            Vector3 delta=hero.transform.position-transform.position;delta.y=0;
            float distance=delta.magnitude;bool visible=distance<9f&&game.ClearSight(transform.position+Vector3.up*1.3f,hero.Eyes.transform.position,transform,hero.transform);
            if(visible)Aggro=true;
            if(distance>15){Aggro=false;windup=0;}
            bool chasing=Aggro&&!game.Progress.Defeated;
            Vector3 goal=chasing?hero.transform.position:home+new Vector3(Mathf.Sin(age*.6f)*1.3f,0,Mathf.Cos(age*.6f)*.8f);
            Vector3 direction=goal-transform.position;direction.y=0;
            if(direction.sqrMagnitude>.04f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),dt*250);
            float walk=0;
            if(windup>0){
                windup-=dt;
                if(windup<=0){
                    if(chasing&&distance<2.25f&&game.ClearSight(transform.position+Vector3.up*1.3f,hero.Eyes.transform.position,transform,hero.transform))game.EnemyStrike(Boss?24:12);
                    if(!gameObject.activeInHierarchy)return;
                    cooldown=Boss?1.15f:1.45f;
                }
            }else if(chasing&&distance<1.85f&&cooldown<=0&&visible){windup=Boss?.8f:.62f;}
            else if(stagger<=0&&direction.magnitude>(chasing?1.5f:.25f)){walk=chasing?(Boss?2.1f:2.5f):.7f;}
            if(body.isGrounded&&gravity<0)gravity=-1.5f;gravity=Mathf.Max(-15,gravity-18*dt);
            body.Move((direction.normalized*walk+Vector3.up*gravity)*dt);
            float stride=Mathf.Sin(age*9)*30*(walk>0?1:0);
            legA.localRotation=Quaternion.Euler(stride,0,0);legB.localRotation=Quaternion.Euler(-stride,0,0);
            arm.localRotation=Quaternion.Euler(windup>0?-90:cooldown>1.0f?50:0,0,0);
            rig.localRotation=Quaternion.Euler(stagger>0?-9:0,0,0);
        }
    }
}
