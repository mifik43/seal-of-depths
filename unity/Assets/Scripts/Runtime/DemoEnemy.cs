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
        public Kingdom? RealmBoss {get;private set;}
        public bool Armoured=>RealmBoss==Kingdom.Underground&&armour>0;
        float armour,armourCycle=3,slow;
        public void SlowFor(float seconds){slow=Mathf.Max(slow,seconds);}
        public bool Dead => Hp<=0;
        public bool Aggro {get;private set;}
        public bool WindingUp => windup>0;
        DemoBootstrap game;
        CharacterController body;
        Transform rig,arm,offArm,legA,legB,kneeA,kneeB,coat;
        GameObject warning;
        Vector3 home;
        float age,windup,cooldown,stagger,fall,gravity,stridePhase,walkBlend,strikePose;
        public static DemoEnemy Create(DemoBootstrap game,DemoPalette p,Transform zone,Vector3 position,bool boss,bool amber=false,Kingdom? realmBoss=null)
        {
            var n=Geometry.Group(boss?"Moonstone guardian":"Crypt sentinel",zone,position);
            var e=n.AddComponent<DemoEnemy>();e.game=game;e.Boss=boss;e.RealmBoss=realmBoss;e.Title=realmBoss.HasValue?RealmLore.Boss(realmBoss.Value):amber?"Янтарный колосс":boss?"Страж Лунного камня":"Проклятый часовой";
            e.Hp=e.MaxHp=realmBoss.HasValue?195+(int)realmBoss.Value*12:amber?235:boss?155:68;e.home=n.transform.position;
            e.body=n.GetComponent<CharacterController>();e.body.height=boss?2.36f:1.88f;e.body.radius=.32f;e.body.center=Vector3.up*(e.body.height*.5f);
            e.rig=Geometry.Group("Armoured enemy rig",n.transform,Vector3.zero).transform;
            if(boss)e.rig.localScale=Vector3.one*(realmBoss.HasValue?1.45f:amber?1.38f:1.25f);
            var r=e.rig;
            e.coat=ImperialArt.Coat(r,p,boss);
            ImperialArt.UniformDetails(r,p,boss);
            ImperialArt.Helmet(r,p,boss);
            if(realmBoss==Kingdom.Sky)RealmWings.Create(r,p,true).Flying=true;
            if(realmBoss==Kingdom.Water){
                ImperialFrontier.Crystal(r,new Vector3(-.25f,1.18f,-.2f),.61f,p);ImperialFrontier.Crystal(r,new Vector3(.25f,1.15f,-.2f),.61f,p);
            }
            if(realmBoss==Kingdom.Underground){
                Geometry.Ball("Crown forge plate",r,new Vector3(0,1.16f,.24f),new Vector3(.69f,.52f,.30f),p.steel);
                Geometry.Ball("Heavy reinforced shoulders",r,new Vector3(0,1.42f,0),new Vector3(.85f,.29f,.42f),p.steel);
            }
            if(realmBoss==Kingdom.Earth)Geometry.Ball("Regent's seal",r,new Vector3(0,1.28f,.23f),new Vector3(.27f,.32f,.11f),p.glow);
            if(amber){
                ImperialFrontier.Crystal(r,new Vector3(0,1.05f,-.27f),.95f,p);
                Geometry.Ball("Obsidian crystal breastplate",r,new Vector3(0,1.20f,.22f),new Vector3(.66f,.55f,.34f),p.steel);
                ImperialFrontier.Crystal(r,new Vector3(0,1.21f,.4f),.27f,p);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var leg=Geometry.Group("Articulated leg",r,new Vector3(i*.15f,.84f,0)).transform;
                Geometry.Ball("Tapered thigh",leg,new Vector3(0,-.17f,0),new Vector3(.23f,.40f,.24f),p.uniformBlue);
                var knee=Geometry.Group("Knee joint",leg,new Vector3(0,-.36f,0)).transform;
                Geometry.Ball("Shaped leather gaiter",knee,new Vector3(0,-.19f,0),new Vector3(.18f,.41f,.21f),p.leather);
                Geometry.Ball("Boot",knee,new Vector3(0,-.39f,.075f),new Vector3(.22f,.17f,.34f),p.leather);
                if(i<0)e.kneeA=knee;else e.kneeB=knee;
                var a=Geometry.Group("Articulated arm",r,new Vector3(i*.34f,1.37f,0)).transform;
                ImperialArt.Sleeve(a,p,boss);
                Geometry.Ball("Gauntlet",a,new Vector3(0,-.59f,0),new Vector3(.16f,.20f,.18f),p.leather);
                if(i==1){
                    e.arm=a;
                    Geometry.Cylinder("Sword grip",a,new Vector3(0,-.57f,.12f),.035f,.25f,p.leather,new Vector3(90,0,0));
                    Geometry.Box("Sword guard",a,new Vector3(0,-.57f,.24f),new Vector3(.25f,.05f,.06f),p.brass);
                    if(realmBoss==Kingdom.Underground){
                        Geometry.Cylinder("Forgemaster hammer handle",a,new Vector3(0,-.57f,.48f),.055f,.82f,p.dark,new Vector3(90,0,0));
                        Geometry.Ball("Forged rounded hammer",a,new Vector3(0,-.57f,.90f),new Vector3(.59f,.29f,.36f),p.steel);
                    }else{
                        var blade=Geometry.MeshObject("Curved cavalry blade",a,new Vector3(0,-.57f,.12f),ImperialArt.Sabre(),p.steel);
                        blade.transform.localRotation=Quaternion.Euler(90,0,0);
                    }
                }else {e.offArm=a;Geometry.Ball("Rounded shield",a,new Vector3(-.05f,-.2f,.17f),new Vector3(.48f,.65f,.14f),p.oak);}
                if(i<0)e.legA=leg;else e.legB=leg;
            }
            e.warning=Geometry.MeshObject("Attack warning ring",n.transform,new Vector3(0,.035f,0),
                Geometry.Lathe("Ground attack warning",new[]{new Vector2(1.95f,0),new Vector2(1.95f,.035f),new Vector2(1.78f,.035f),new Vector2(1.78f,0)},48),p.glow);
            e.warning.SetActive(false);
            return e;
        }
        public int Hit(int damage)
        {
            if(Dead||damage<=0)return 0;
            if(Armoured)damage=Mathf.Max(1,damage/3);damage=Mathf.Min(Hp,damage);Aggro=true;Hp=Mathf.Max(0,Hp-damage);stagger=.16f;
            if(Dead){body.enabled=false;game.EnemyDefeated(this);}
            return damage;
        }
        void Update()
        {
            if(!game||!game.Hero||game.MainMenu!=null&&game.MainMenu.Open)return;
            float dt=Time.deltaTime;
            if(Dead){if(warning.activeSelf)warning.SetActive(false);fall=Mathf.MoveTowards(fall,85,dt*230);rig.localRotation=Quaternion.Euler(0,0,fall);return;}
            var hero=game.Hero;
            age+=dt;slow=Mathf.Max(0,slow-dt);cooldown=Mathf.Max(0,cooldown-dt);stagger=Mathf.Max(0,stagger-dt);
            if(RealmBoss==Kingdom.Underground){armour=Mathf.Max(0,armour-dt);armourCycle-=dt;if(armourCycle<=0){armourCycle=8;armour=2.7f;}}
            Vector3 delta=hero.transform.position-transform.position;float altitude=Mathf.Abs(delta.y);delta.y=0;
            float distance=delta.magnitude;float reach=RealmBoss==Kingdom.Earth?3.2f:RealmBoss==Kingdom.Water?2.8f:2.25f;bool visible=distance<9f&&game.ClearSight(transform.position+Vector3.up*1.3f,hero.AimOrigin,transform,hero.transform);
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
                    if(chasing&&distance<reach&&altitude<(RealmBoss==Kingdom.Water?3.5f:2.0f)&&game.ClearSight(transform.position+Vector3.up*1.3f,hero.AimOrigin,transform,hero.transform))game.EnemyStrike(RealmBoss.HasValue?(RealmBoss==Kingdom.Sky?19:RealmBoss==Kingdom.Underground?29:23):Boss?24:12);
                    if(!gameObject.activeInHierarchy)return;
                    cooldown=RealmBoss==Kingdom.Sky?.78f:Boss?1.15f:1.45f;
                }
            }else if(chasing&&distance<reach-.38f&&altitude<(RealmBoss==Kingdom.Water?3.5f:2.0f)&&cooldown<=0&&visible){windup=RealmBoss==Kingdom.Sky?.46f:RealmBoss==Kingdom.Earth?1.1f:Boss?.8f:.62f;}
            else if(stagger<=0&&direction.magnitude>(chasing?1.5f:.25f)){walk=chasing?(Boss?2.1f:2.5f):.7f;}
            if(body.isGrounded&&gravity<0)gravity=-1.5f;gravity=Mathf.Max(-15,gravity-18*dt);
            if(slow>0)walk*=.55f;
            body.Move((direction.normalized*walk+Vector3.up*gravity)*dt);
            walkBlend=Mathf.MoveTowards(walkBlend,walk>0?1:0,dt*5);
            stridePhase+=dt*Mathf.Lerp(3,10,Mathf.Clamp01(walk/2.5f));
            float stride=Mathf.Sin(stridePhase)*31*walkBlend;
            legA.localRotation=Quaternion.Euler(stride,0,0);legB.localRotation=Quaternion.Euler(-stride,0,0);
            kneeA.localRotation=Quaternion.Euler(Mathf.Max(0,-stride)*.95f,0,0);
            kneeB.localRotation=Quaternion.Euler(Mathf.Max(0,stride)*.95f,0,0);
            if(warning.activeSelf!=(windup>0))warning.SetActive(windup>0);
            warning.transform.localScale=Vector3.one*(reach/1.95f);
            float desired=windup>0?-105:cooldown>(Boss?.92f:1.22f)?64:-stride*.48f;
            strikePose=Mathf.Lerp(strikePose,desired,1-Mathf.Exp(-dt*(windup>0?9:18)));
            arm.localRotation=Quaternion.Euler(strikePose,0,-8);
            offArm.localRotation=Quaternion.Euler(stride*.54f,0,8);
            coat.localRotation=Quaternion.Euler(-stride*.028f,0,Mathf.Sin(stridePhase)*1.5f*walkBlend);
            rig.localRotation=Quaternion.Slerp(rig.localRotation,Quaternion.Euler(stagger>0?-9:0,0,Mathf.Sin(stridePhase)*2*walkBlend),1-Mathf.Exp(-dt*12));
        }
    }
}
