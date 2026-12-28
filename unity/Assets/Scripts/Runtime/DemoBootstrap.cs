using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SealUnity
{
    public sealed class DemoBootstrap : MonoBehaviour
    {
        [SerializeField] DemoPalette palette;
        public DemoProgress Progress {get;}=new DemoProgress();
        public FirstPersonHero Hero {get;private set;}
        public DemoWorld SceneWorld {get;private set;}
        public bool InRuins {get;private set;}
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
            gameObject.AddComponent<DemoHud>().Game=this;
            Enter(false);
            ApplyQuality(Application.isMobilePlatform?0:1);
        }
        public void Interact(DemoInteractable item)
        {
            if(!item||!Hero||Vector3.Distance(Hero.Eyes.transform.position,item.transform.position)>4.4f)return;
            switch(item.action)
            {
                case DemoInteraction.Guide:
                    if(InRuins)return;
                    if(Progress.Complete())Message="Арина: печать возвращена! Получено 30 монет.";
                    else if(Progress.Accept())Message="Арина: за мостом древние руины. Найди печать в реликварии.";
                    else Message=Progress.Completed?"Арина: теперь эта дорога вновь безопасна.":"Арина: ищи реликварий в конце руин.";
                    break;
                case DemoInteraction.ToRuins:
                    if(InRuins)return;
                    if(!Progress.Accepted){Message="Поговори сначала с Ариной в гавани.";return;}
                    Enter(true);Message="Руины Лунного камня. Ищи реликварий.";break;
                case DemoInteraction.Chest:
                    if(!InRuins)return;
                    if(Progress.OpenChest()){item.OpenLid();Message="Найдена древняя печать и 25 монет.";}
                    else Message=Progress.SealFound?"Реликварий уже пуст.":"Сначала возьми поручение.";
                    break;
                case DemoInteraction.ToTown:
                    if(!InRuins)return;
                    Enter(false);Message=Progress.SealFound?"Верни печать Арине.":"Речная Гавань.";break;
            }
        }
        public void ResetLocation(){Hero.Teleport(InRuins?DemoWorld.RuinSpawn:DemoWorld.TownSpawn,0);}
        void Enter(bool ruins)
        {
            InRuins=ruins;
            SceneWorld.Town.SetActive(!ruins);SceneWorld.Ruins.SetActive(ruins);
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
                RenderSettings.ambientSkyColor=new Color(.56f,.64f,.75f);
                RenderSettings.ambientEquatorColor=new Color(.38f,.43f,.43f);
                RenderSettings.ambientGroundColor=new Color(.22f,.20f,.15f);
                RenderSettings.ambientIntensity=1f;RenderSettings.fog=true;
                RenderSettings.fogColor=new Color(.57f,.62f,.65f);RenderSettings.fogDensity=.0075f;
            }
            RenderSettings.fogMode=FogMode.ExponentialSquared;Physics.SyncTransforms();ResetLocation();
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
