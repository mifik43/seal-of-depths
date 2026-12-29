using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SealUnity
{
    public enum DemoArea { Town, Ruins, Forest, Vault }
    public sealed class DemoBootstrap : MonoBehaviour
    {
        [SerializeField] DemoPalette palette;
        public DemoProgress Progress {get;}=new DemoProgress();
        public FirstPersonHero Hero {get;private set;}
        public DemoWorld SceneWorld {get;private set;}
        public DemoHud Hud {get;private set;}
        readonly List<DemoEnemy> enemies=new List<DemoEnemy>();
        DemoEnemy guardian,amberGuardian;
        readonly HashSet<DemoEnemy> frontierEnemies=new HashSet<DemoEnemy>();
        float blessingReady;
        public DemoArea Area {get;private set;}
        public bool InRuins=>Area==DemoArea.Ruins;
        public bool InCombatZone=>Area!=DemoArea.Town;
        public string AreaName=>Area==DemoArea.Ruins?"Лунные руины":Area==DemoArea.Forest?"Берёзовая слобода":Area==DemoArea.Vault?"Янтарная обитель":"Речная Гавань";
        public string QuestText=>Progress.Completed?Progress.FrontierQuest:Progress.Quest;
        public string Message {get;private set;}="Добро пожаловать в Речную Гавань.";
        public string QualityName => quality==0?"Экономный":quality==1?"Сбалансированный":"Высокий";
        int quality=1;
        Volume volume;
        void Awake()
        {
            if(!palette)palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            if(!palette){Debug.LogError("Seal of Depths: run Seal of Depths > Create demo in the Unity Editor.");enabled=false;return;}
            SceneWorld=new DemoWorld(palette);SceneWorld.Build(transform);
            Hero=FirstPersonHero.Create(this,palette);
            var vol=gameObject.AddComponent<Volume>();vol.isGlobal=true;vol.priority=1;
            vol.sharedProfile=Resources.Load<VolumeProfile>("Generated/DemoVolume");volume=vol;
            Hud=gameObject.AddComponent<DemoHud>();Hud.Game=this;
            enemies.Add(DemoEnemy.Create(this,palette,SceneWorld.Ruins.transform,new Vector3(-2.6f,0,-1.7f),false));
            enemies.Add(DemoEnemy.Create(this,palette,SceneWorld.Ruins.transform,new Vector3(3.0f,0,3.8f),false));
            guardian=DemoEnemy.Create(this,palette,SceneWorld.Ruins.transform,new Vector3(0,0,6.1f),true);enemies.Add(guardian);
            foreach(var pos in new[]{new Vector3(-2,0,1.8f),new Vector3(3,0,9.5f)}){
                var scout=DemoEnemy.Create(this,palette,SceneWorld.Forest.transform,pos,false);frontierEnemies.Add(scout);enemies.Add(scout);
            }
            enemies.Add(DemoEnemy.Create(this,palette,SceneWorld.Vault.transform,new Vector3(-2,0,-10),false));
            enemies.Add(DemoEnemy.Create(this,palette,SceneWorld.Vault.transform,new Vector3(2,0,0),false));
            amberGuardian=DemoEnemy.Create(this,palette,SceneWorld.Vault.transform,new Vector3(0,0,10.6f),true,true);enemies.Add(amberGuardian);
            Enter(DemoArea.Town);
            ApplyQuality(1);
        }
        public void Interact(DemoInteractable item)
        {
            if(!item||!Hero||Vector3.Distance(Hero.AimOrigin,item.transform.position)>4.4f)return;
            switch(item.action)
            {
                case DemoInteraction.Guide:
                    if(Area!=DemoArea.Town)return;
                    if(Progress.DeliverAmber())Message="Арина: янтарная реликвия возвращена. Слава твоему подвигу!";
                    else if(Progress.Complete())Message="Арина: печать возвращена! Получено 30 монет.";
                    else if(Progress.Accept())Message="Арина: за мостом древние руины. Найди печать в реликварии.";
                    else Message=Progress.Completed?"Арина: исследуй Берёзовую слободу. За южной аркой новый путь.":"Арина: ищи реликварий в конце руин.";
                    break;
                case DemoInteraction.ToRuins:
                    if(Area!=DemoArea.Town)return;
                    if(!Progress.Accepted){Message="Поговори сначала с Ариной в гавани.";return;}
                    Enter(DemoArea.Ruins);Message="Руины Лунного камня. Ищи реликварий.";break;
                case DemoInteraction.Chest:
                    if(!InRuins)return;
                    if(guardian&&!guardian.Dead){Message="Печать защищена стражем. Победи его.";return;}
                    if(Progress.OpenChest()){item.OpenLid();Message="Найдена древняя печать и 25 монет.";}
                    else Message=Progress.SealFound?"Реликварий уже пуст.":"Сначала возьми поручение.";
                    break;
                case DemoInteraction.Heal:
                    if(Time.time<blessingReady){Message="Алтарь восстанавливает силу.";return;}
                    Progress.Restore();blessingReady=Time.time+70;Message="Благословение: здоровье и мана восстановлены.";break;
                case DemoInteraction.ToTown:
                    if(Area==DemoArea.Town)return;
                    Enter(DemoArea.Town);Message=Progress.AmberFound?"Верни янтарь Арине.":Progress.SealFound&&!Progress.Completed?"Верни печать Арине.":"Речная Гавань.";break;
                case DemoInteraction.ToForest:
                    if(Area!=DemoArea.Town&&Area!=DemoArea.Vault)return;
                    if(!Progress.Completed){Message="Печать должна вернуться к Арине, прежде чем южный путь откроется.";return;}
                    bool returning=Area==DemoArea.Vault;Enter(DemoArea.Forest);
                    if(returning)Hero.Teleport(new Vector3(200,.12f,15.4f),180);
                    Message="Берёзовая слобода · "+Progress.FrontierQuest;break;
                case DemoInteraction.ToVault:
                    if(Area!=DemoArea.Forest)return;
                    if(!Progress.VaultUnlocked){Message="Сначала одолей двух разведчиков в слободе.";return;}
                    Enter(DemoArea.Vault);Message="Янтарная обитель · пройди три зала.";break;
                case DemoInteraction.VaultChest:
                    if(Area!=DemoArea.Vault)return;
                    if(amberGuardian&&!amberGuardian.Dead){Message="Янтарь защищён стражем.";return;}
                    if(Progress.RecoverAmber()){item.OpenLid();Message="Янтарь добыт! Возвращайся к Арине.";}
                    else Message="Реликварий уже пуст.";break;
            }
        }
        public void SetMessage(string text)=>Message=text;
        public void Drink()=>Message=Progress.DrinkPotion()?"Зелье выпито: здоровье восстановлено.":"Зелье сейчас не нужно или закончилось.";
        public void Train()=>Message=Progress.TrainStrength()?"Сила увеличена на 2.":"Нет свободных очков навыка.";
        public void BuyPotion()=>Message=InCombatZone?"Торговля доступна в городе.":Progress.BuyPotion()?"Куплено лечебное зелье.":"Не хватает 12 монет.";
        System.Collections.IEnumerator ShowMagic(Vector3 start,Vector3 end)
        {
            var orb=Geometry.Ball("Rune bolt",transform,start,new Vector3(.19f,.19f,.19f),palette.glow);
            var trail=orb.AddComponent<TrailRenderer>();trail.sharedMaterial=palette.glow;trail.startWidth=.14f;trail.endWidth=.015f;trail.time=.18f;
            float elapsed=0;
            while(elapsed<.24f&&orb){elapsed+=Time.deltaTime;orb.transform.position=Vector3.Lerp(start,end,Mathf.Clamp01(elapsed/.24f));yield return null;}
            if(orb)Destroy(orb,.15f);
        }
        System.Collections.IEnumerator ShowSlash(Vector3 origin,Vector3 direction)
        {
            // Short curved gold sweep, real 3D geometry with no screen-space overlay.
            var v=new List<Vector3>();var u=new List<Vector2>();var tri=new List<int>();
            for(int i=0;i<20;i++){
                float a=(-72+i*144f/20)*Mathf.Deg2Rad,b=(-72+(i+1)*144f/20)*Mathf.Deg2Rad;
                Vector3 A(float angle,float r)=>new Vector3(Mathf.Sin(angle)*r,.06f*Mathf.Cos(angle),Mathf.Cos(angle)*r);
                Geometry.Quad(v,u,tri,A(a,.97f),A(a,1.14f),A(b,1.14f),A(b,.97f),Vector2.one);
            }
            var mesh=Geometry.Make("Original crescent slash",v,u,tri);
            var arc=Geometry.MeshObject("Sabre sweep",transform,origin,mesh,palette.glow);
            direction.y=0;arc.transform.rotation=Quaternion.LookRotation(direction.sqrMagnitude>.001f?direction:Vector3.forward)*Quaternion.Euler(0,0,-12);
            float elapsed=0;
            while(elapsed<.19f&&arc){elapsed+=Time.deltaTime;arc.transform.localScale=Vector3.one*Mathf.Lerp(.6f,1.5f,elapsed/.19f);yield return null;}
            if(arc)Destroy(arc);Destroy(mesh);
        }
        public bool ClearSight(Vector3 from,Vector3 to,Transform source,Transform target)
        {
            var diff=to-from;
            var hits=Physics.RaycastAll(from,diff.normalized,diff.magnitude,~0,QueryTriggerInteraction.Ignore);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var h in hits){
                var t=h.collider.transform;
                if(t.IsChildOf(source))continue;
                if(t.IsChildOf(target))return true;
                return false;
            }
            return true;
        }
        public IEnumerable<DemoEnemy> VisibleEnemies()
        {
            if(!Hero)yield break;
            foreach(var e in enemies)
                if(e&&!e.Dead&&e.gameObject.activeInHierarchy&&Vector3.Distance(Hero.transform.position,e.transform.position)<12&&ClearSight(Hero.AimOrigin,e.transform.position+Vector3.up*1.2f,Hero.transform,e.transform))
                    yield return e;
        }
        public DemoEnemy FindEnemy(float range,bool aiming)
        {
            if(!InCombatZone||!Hero)return null;
            DemoEnemy nearest=null;float best=range;
            foreach(var e in enemies){
                if(!e||e.Dead||!e.gameObject.activeInHierarchy)continue;
                var point=e.transform.position+Vector3.up*(e.Boss?1.5f:1.15f);
                var dir=point-Hero.AimOrigin;float d=dir.magnitude;
                if(d>best||aiming&&!Hero.Tactical&&Vector3.Dot(Hero.Eyes.transform.forward,dir.normalized)<.66f)continue;
                if(aiming&&!ClearSight(Hero.AimOrigin,point,Hero.transform,e.transform))continue;
                best=d;nearest=e;
            }
            return nearest;
        }
        public void Attack(bool magic)
        {
            var e=FindEnemy(magic?9f:2.9f,true);
            if(!e){Message=magic?"Заклинание ушло в пустоту.":"Замах: противник вне досягаемости.";return;}
            if(Hero.Tactical)Hero.Face(e.transform.position);
            if(!magic)StartCoroutine(ShowSlash(Hero.transform.position+Vector3.up*1.05f,e.transform.position-Hero.transform.position));
            if(magic)StartCoroutine(ShowMagic(Hero.AimOrigin+Hero.transform.forward*.45f,e.transform.position+Vector3.up*1.3f));
            int damage=(magic?31:24)+Progress.Strength+Progress.Level*2;
            Message=(magic?"Рунный удар: ":"Удар: ")+damage+" урона.";
            e.Hit(damage);Hud.ShowDamage(e.transform.position+Vector3.up*(e.Boss?2.45f:1.9f),damage);
        }
        public void EnemyStrike(int damage)
        {
            if(Hero.Dodging){Message="Уворот!";return;}
            if(Hero.Guarding)damage=Mathf.Max(1,damage/4);
            Progress.Hurt(damage);Message="Получено "+damage+" урона"+(Hero.Guarding?" (блок).":".");
            if(Progress.Defeated){Progress.Restore();Enter(DemoArea.Town);Message="Ты пал в бою. Арина спасла тебя. Возвращайся в руины.";}
        }
        public void EnemyDefeated(DemoEnemy e)
        {
            int before=Progress.Level;
            Progress.Reward(e==amberGuardian?180:e.Boss?100:45,e==amberGuardian?55:e.Boss?30:14);
            if(frontierEnemies.Contains(e))Progress.FrontierKill();
            Message=e.Title+" повержен. "+(Progress.Level>before?"НОВЫЙ УРОВЕНЬ! Открой «Герой».":"Опыт и монеты получены.");
        }
        public void ResetLocation(){Hero.Teleport(Area==DemoArea.Vault?DemoWorld.VaultSpawn:Area==DemoArea.Forest?DemoWorld.ForestSpawn:Area==DemoArea.Ruins?DemoWorld.RuinSpawn:DemoWorld.TownSpawn,0);}
        void Enter(DemoArea area)
        {
            Area=area;
            SceneWorld.Town.SetActive(area==DemoArea.Town);SceneWorld.Ruins.SetActive(area==DemoArea.Ruins);
            SceneWorld.Forest.SetActive(area==DemoArea.Forest);SceneWorld.Vault.SetActive(area==DemoArea.Vault);
            bool ruins=area==DemoArea.Ruins||area==DemoArea.Vault;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            if(ruins){
                Hero.Eyes.clearFlags=CameraClearFlags.SolidColor;Hero.Eyes.backgroundColor=new Color(.045f,.055f,.075f);
                RenderSettings.ambientSkyColor=new Color(.32f,.37f,.48f);
                RenderSettings.ambientEquatorColor=new Color(.18f,.20f,.24f);
                RenderSettings.ambientGroundColor=new Color(.12f,.10f,.085f);
                RenderSettings.ambientIntensity=.8f;RenderSettings.fog=true;
                RenderSettings.fogColor=new Color(.10f,.13f,.19f);RenderSettings.fogDensity=.029f;
            }else{
                RenderSettings.skybox=palette.sky;Hero.Eyes.clearFlags=CameraClearFlags.Skybox;
                RenderSettings.ambientSkyColor=new Color(.64f,.72f,.88f);
                RenderSettings.ambientEquatorColor=new Color(.38f,.43f,.43f);
                RenderSettings.ambientGroundColor=new Color(.22f,.20f,.15f);
                RenderSettings.ambientIntensity=1f;RenderSettings.fog=true;
                RenderSettings.fogColor=new Color(.60f,.70f,.80f);RenderSettings.fogDensity=.0075f;
            }
            RenderSettings.fogMode=FogMode.ExponentialSquared;SceneWorld.SetTactical(Hero.Tactical);Physics.SyncTransforms();ResetLocation();
        }
        public void CycleQuality()=>ApplyQuality((quality+1)%3);
        public void ApplyQuality(int level)
        {
            quality=Mathf.Clamp(level,0,2);
            // All profiles use the same portable URP Forward pipeline.
            var pu=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pu){
                pu.renderScale=quality==0?.72f:quality==1?.90f:1f;
                pu.msaaSampleCount=quality==0?1:quality==1?2:4;
                pu.shadowDistance=quality==0?25:quality==1?42:65;
            }
            if(SceneWorld?.Sun)SceneWorld.Sun.shadows=quality==0?LightShadows.Hard:LightShadows.Soft;
            if(volume)volume.enabled=quality!=0;
            if(Hero?.Eyes)Hero.Eyes.GetUniversalAdditionalCameraData().renderPostProcessing=quality!=0;
            Application.targetFrameRate=60;
        }
    }
}
