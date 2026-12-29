using UnityEngine;

namespace SealUnity
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class DemoEnemy : MonoBehaviour
    {
        public string Title {get;private set;}
        public string SaveId {get;private set;}
        public int MaxHp {get;private set;}
        public int Hp {get;private set;}
        public bool Boss {get;private set;}
        public bool EliteGuard {get;private set;}
        public void PreserveDungeonSavePosition(Vector3 legacyPosition)
        {
            SaveId=System.FormattableString.Invariant($"{Mathf.RoundToInt(transform.parent.position.x*100)}:{Mathf.RoundToInt(legacyPosition.x*100)}:{Mathf.RoundToInt(legacyPosition.z*100)}");
        }
        public void ConfigureDungeonGuard(string title,bool elite)
        {
            if(Boss)return;
            Title=title;EliteGuard=elite;
            if(elite)Hp=MaxHp=Mathf.Max(MaxHp,118);
        }
        public Kingdom? RealmBoss {get;private set;}
        public bool Armoured=>RealmBoss==Kingdom.Underground&&armour>0;
        float armour,armourCycle=3,slow;
        public void SlowFor(float seconds){slow=Mathf.Max(slow,seconds);}
        public bool Dead => Hp<=0;
        public bool Aggro {get;private set;}
        public bool WindingUp => windup>0;
        DemoBootstrap game;
        CharacterController body;
        Transform rig;
        RealmVisualAvatar avatar;RealmFaunaArt.Rig fauna;RealmMonsterArt.Rig monster;
        string species;
        GameObject warning;
        Vector3 home;
        float age,windup,cooldown,stagger,fall,gravity,stridePhase,walkBlend,strikePose,nextReplan;Vector3 waypoint;
        float visualWindupSpan,visualCooldownSpan;
        public static DemoEnemy Create(DemoBootstrap game,DemoPalette p,Transform zone,Vector3 position,bool boss,bool amber=false,Kingdom? realmBoss=null,string species=null)
        {
            var n=Geometry.Group(boss?"Moonstone guardian":"Crypt sentinel",zone,position);
            var e=n.AddComponent<DemoEnemy>();e.game=game;e.SaveId=System.FormattableString.Invariant($"{Mathf.RoundToInt(zone.position.x*100)}:{Mathf.RoundToInt(position.x*100)}:{Mathf.RoundToInt(position.z*100)}");e.Boss=boss;e.RealmBoss=realmBoss;e.Title=realmBoss.HasValue?RealmLore.Boss(realmBoss.Value):amber?"Янтарный колосс":boss?"Страж Лунного камня":"Проклятый часовой";
            e.Hp=e.MaxHp=realmBoss.HasValue?195+(int)realmBoss.Value*12:amber?235:boss?155:68;e.home=n.transform.position;
            e.body=n.GetComponent<CharacterController>();e.body.height=boss?2.36f:1.88f;e.body.radius=.32f;e.body.center=Vector3.up*(e.body.height*.5f);
            e.rig=Geometry.Group("Armoured enemy rig",n.transform,Vector3.zero).transform;
            if(boss)e.rig.localScale=Vector3.one*(realmBoss.HasValue?1.45f:amber?1.38f:1.25f);
            var r=e.rig;
            e.species=species;
            if(species!=null&&!RealmMonsterArt.Recognized(species)){
                GameObject prefab=species=="wolf"?p.wolfPrefab:species=="ram"?p.ramPrefab:p.dragonPrefab;
                Material skin=species=="wolf"?p.wolfSkin:species=="ram"?p.ramSkin:p.dragonSkin;
                e.fauna=RealmFaunaArt.Build(r,species,prefab,skin);
                if(e.fauna!=null){
                    e.Title=species=="wolf"?"Серый волк":species=="ram"?"Горный баран":"Небесный дракон";
                    e.Hp=e.MaxHp=species=="dragon"?140:species=="ram"?54:76;
                    e.body.height=RealmFaunaArt.DefaultHeight(species);e.body.radius=species=="dragon"?.65f:species=="ram"?.38f:.32f;
                    e.body.center=Vector3.up*(e.body.height*.5f);
                }
            }
            if(e.fauna==null){
                e.monster=RealmMonsterArt.Build(r,p,RealmMonsterArt.Kind(boss,amber,realmBoss,species));
                if(e.monster!=null&&realmBoss==Kingdom.Sky)RealmWings.Create(r,p,true).Flying=true;
            }
            if(e.fauna==null&&e.monster==null){
            e.avatar=RealmVisualAvatar.Build(r,p,true,RealmVisualAvatar.Style.Veteran);
            RealmForgeArt.Build("helmet",e.avatar.Head,Vector3.zero,p);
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
            var hand=e.avatar.RightHand;
            RealmForgeArt.Build(realmBoss==Kingdom.Underground?"hammer":"saber",hand,Vector3.zero,p,1,Quaternion.Euler(90,0,0));
            RealmForgeArt.Build("shield",e.avatar.LeftHand,new Vector3(-.05f,.12f,.10f),p);
            }
            e.warning=Geometry.MeshObject("Attack warning ring",n.transform,new Vector3(0,.035f,0),
                Geometry.Lathe("Ground attack warning",new[]{new Vector2(1.95f,0),new Vector2(1.95f,.035f),new Vector2(1.78f,.035f),new Vector2(1.78f,0)},48),p.glow);
            e.warning.SetActive(false);
            return e;
        }
        // Collider dimensions are authoritative; wolves, dragons and tall
        // guardians do not have the same head/chest offset.
        public Vector3 CombatPoint(Vector3 from){
            var c=transform.TransformPoint(body.center);float line=Mathf.Max(0,body.height*.5f-body.radius);
            return new Vector3(c.x,Mathf.Clamp(from.y,c.y-line,c.y+line),c.z);
        }
        public Vector3 CombatCenter=>transform.TransformPoint(body.center);
        public float CombatDistance(Vector3 from){
            var c=CombatCenter;float dx=from.x-c.x,dz=from.z-c.z;
            return RealmCombatReach.SurfaceDistance(Mathf.Sqrt(dx*dx+dz*dz),from.y-c.y,body.radius,body.height);
        }
        public Vector3 HomePosition=>home;
        public bool WildPredator=>species=="wolf";
        public void RespawnAtHome(){
            if(Boss||!Dead)return;
            body.enabled=false;transform.position=home;fall=gravity=strikePose=0;rig.localRotation=Quaternion.identity;
            Hp=MaxHp;Aggro=false;windup=cooldown=stagger=0;body.enabled=true;if(warning)warning.SetActive(false);
        }
        // Restoration is not combat; no XP, coins, sounds or reward callbacks.
        public void RestoreHealth(int health)
        {
            Hp=Mathf.Clamp(health,0,MaxHp);Aggro=false;windup=cooldown=stagger=0;visualWindupSpan=visualCooldownSpan=0;
            if(Dead){body.enabled=false;if(warning)warning.SetActive(false);fall=85;rig.localRotation=Quaternion.Euler(0,0,fall);}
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
            if(!game||!game.Hero||game.Hud!=null&&game.Hud.MenuOpen)return;
            float dt=Time.deltaTime;
            if(Dead){if(warning.activeSelf)warning.SetActive(false);fall=Mathf.MoveTowards(fall,85,dt*230);rig.localRotation=Quaternion.Euler(0,0,fall);return;}
            var hero=game.Hero;
            age+=dt;slow=Mathf.Max(0,slow-dt);cooldown=Mathf.Max(0,cooldown-dt);stagger=Mathf.Max(0,stagger-dt);
            if(RealmBoss==Kingdom.Underground){armour=Mathf.Max(0,armour-dt);armourCycle-=dt;if(armourCycle<=0){armourCycle=8;armour=2.7f;}}
            Vector3 delta=hero.transform.position-transform.position;float altitude=Mathf.Abs(delta.y);delta.y=0;
            bool night=game.Atmosphere&&game.Atmosphere.IsNight&&species!="ram"&&!Boss;
            float distance=delta.magnitude;float reach=species=="dragon"?2.9f:RealmBoss==Kingdom.Earth?3.2f:RealmBoss==Kingdom.Water?2.8f:2.25f;bool visible=distance<(night?10.8f:9f)&&game.ClearSight(transform.position+Vector3.up*(body.height*.69f),hero.AimOrigin,transform,hero.transform);
            if(visible&&species!="ram"&&game.InCombatZone)Aggro=true;
            if(!game.InCombatZone){Aggro=false;windup=0;}
            if(distance>15||Boss&&RealmBoss.HasValue&&game.IsRealmDungeon&&hero.transform.position.z<RealmDungeonLayout.EndOfMaze){Aggro=false;windup=0;}
            bool chasing=Aggro&&!game.Progress.Defeated;
            Vector3 goal=chasing?hero.transform.position:home+new Vector3(Mathf.Sin(age*.6f)*1.3f,0,Mathf.Cos(age*.6f)*.8f);
            if(chasing&&game.IsRealmDungeon&&!Boss&&!visible){
                if(age>=nextReplan||Vector3.Distance(transform.position,waypoint)<.8f){waypoint=game.DungeonWaypoint(transform.position,goal);nextReplan=age+.45f;}
                goal=waypoint;
            }else nextReplan=0;
            Vector3 direction=goal-transform.position;direction.y=0;
            if(direction.sqrMagnitude>.04f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),dt*250);
            float walk=0;
            if(windup>0){
                windup-=dt;
                if(windup<=0){
                    if(chasing&&distance<reach&&altitude<(RealmBoss==Kingdom.Water?3.5f:2.0f)&&game.ClearSight(transform.position+Vector3.up*(body.height*.69f),hero.AimOrigin,transform,hero.transform)){
                        int strike=RealmBoss.HasValue?(RealmBoss==Kingdom.Sky?19:RealmBoss==Kingdom.Underground?29:23):Boss?24:EliteGuard?19:species=="dragon"?21:species=="ram"?10:12;
                        game.EnemyStrike(night?Mathf.CeilToInt(strike*1.15f):strike);
                    }
                    if(!gameObject.activeInHierarchy)return;
                    cooldown=RealmBoss==Kingdom.Sky?.78f:Boss||EliteGuard?1.15f:1.45f;visualCooldownSpan=cooldown;
                }
            }else if(chasing&&distance<reach-.38f&&altitude<(RealmBoss==Kingdom.Water?3.5f:2.0f)&&cooldown<=0&&visible){windup=RealmBoss==Kingdom.Sky?.46f:RealmBoss==Kingdom.Earth?1.1f:Boss||EliteGuard?.8f:.62f;visualWindupSpan=windup;}
            else if(stagger<=0&&direction.magnitude>(chasing?1.5f:.25f)){walk=chasing?(Boss?2.1f:2.5f):.7f;}
            if(body.isGrounded&&gravity<0)gravity=-1.5f;gravity=Mathf.Max(-15,gravity-18*dt);
            if(night&&chasing)walk*=1.1f;if(slow>0)walk*=.55f;
            var previous=transform.position;
            body.Move((direction.normalized*walk+Vector3.up*gravity)*dt);
            var displacement=transform.position-previous;displacement.y=0;
            float speed=displacement.magnitude/Mathf.Max(.001f,dt);
            walkBlend=Mathf.MoveTowards(walkBlend,Mathf.Clamp01(speed/.85f),dt*5);
            // Animal strides are shorter than humanoid ones. Advance only
            // after real successful steps, not requested movement.
            stridePhase=fauna!=null?fauna.AdvanceStride(stridePhase,displacement.magnitude,speed,walkBlend):RealmMotion.Advance(stridePhase,displacement.magnitude,new RealmMotion.Gait(speed,walkBlend,false));
            float stride=Mathf.Sin(stridePhase)*31*walkBlend;
            if(warning.activeSelf!=(windup>0))warning.SetActive(windup>0);
            warning.transform.localScale=Vector3.one*(reach/1.95f);
            float desired=windup>0?-105:cooldown>(Boss?.92f:1.22f)?64:-stride*.48f;
            strikePose=Mathf.Lerp(strikePose,desired,1-Mathf.Exp(-dt*(windup>0?9:18)));
            var visualCombat=RealmMotion.Enemy(windup,visualWindupSpan,cooldown,visualCooldownSpan,stagger,Aggro);
            if(fauna!=null)fauna.PoseLiving(age,walkBlend,stridePhase,visualCombat,speed);
            else if(monster!=null)monster.PoseLiving(age,stridePhase,walkBlend,strikePose,visualCombat);
            else if(avatar){
                avatar.PoseLocomotion(age,stridePhase,walkBlend,false,0,false,false,speed);
                avatar.UpdatePortrait(age,unchecked((uint)GetInstanceID()));
                avatar.RightArm.localRotation=Quaternion.Euler(strikePose,0,-8);
            }
            if(fauna!=null&&species!="dragon")rig.localRotation=Quaternion.identity; // quadruped root stays level; IK handles body recoil
            else rig.localRotation=Quaternion.Slerp(rig.localRotation,Quaternion.Euler(stagger>0?-9:0,0,Mathf.Sin(stridePhase)*2*walkBlend),1-Mathf.Exp(-dt*12));
        }
    }
}
