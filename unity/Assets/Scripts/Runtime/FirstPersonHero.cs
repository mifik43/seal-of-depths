using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SealUnity
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonHero:MonoBehaviour
    {
        public DemoBootstrap Game {get;private set;}
        public Camera Eyes {get;private set;}
        public CharacterController Body {get;private set;}
        public float Stamina {get;private set;}=RealmRules.MaxStamina;
        public float Pitch {get;private set;}
        public bool TouchMode {get;private set;}
        public bool Running {get;private set;}
        public bool Tactical {get;private set;}
        readonly RealmRunMode runMode=new RealmRunMode();
        float runMovement;
        public bool RunRequested=>runMode.Requested(RealmControlSettings.AutoSprint,runMovement);
        public void ToggleRun()=>runMode.Toggle(RealmControlSettings.AutoSprint,runMovement);
        public void ResetRunMode()=>runMode.Reset();
        const int HeroVisualLayer=27;
        int originalCameraMask=-1;
        public void RefreshControls(){
            cameraDistance=-1;targetOrbit=orbit;ClearInput();
            if(weapon)weapon.gameObject.SetActive(!Tactical&&RealmControlSettings.ShowWeapon);
        }
        void ApplyHeroVisibility(){
            // ShadowsOnly normally hides the body, but the camera layer mask
            // is an independent guard against imported mesh shader mistakes.
            foreach(var tr in fullRig.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=HeroVisualLayer;
            foreach(var r in fullRig.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=Tactical?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            if(Eyes)Eyes.cullingMask=Tactical?originalCameraMask:originalCameraMask&~(1<<HeroVisualLayer);
            if(weapon)weapon.gameObject.SetActive(!Tactical&&RealmControlSettings.ShowWeapon);
        }
        public Vector3 AimOrigin=>transform.position+Vector3.up*1.50f;
        public float AttackCooldown=>attackCooldown;
        public float CooldownFraction=>attackCooldown/Mathf.Max(.01f,lastCooldown);
        float lastCooldown=1;
        public float GuardTime=>guard;
        public float DodgeTime=>dodge;
        Transform fullRig,bodyArm;
        RealmVisualAvatar avatar;
        DemoPalette palette;
        RealmWings wings;
        readonly RealmHeldWeapon heldWeapon=new RealmHeldWeapon();
        public float Air {get;private set;}=60;
        public float MaxAir=>Game.Progress.Character!=null?RealmRules.Breath(Game.Progress.Character.Origin)+Game.Progress.Crafting.AirBreathBonus:60;
        public bool Flying{get;private set;}
        public bool Swimming{get;private set;}
        public bool InnateFlight=>Game.Progress.Character!=null&&RealmRules.InnateFlight(Game.Progress.Character.Origin);
        float flightHeight,swimHeight,airTick,creationInputBlockUntil,flightWear,airWear;
        bool landing;
        int ascendFinger=-1,descendFinger=-1;
        public bool CanAdjustHeight=>Game.Progress.Character!=null&&(Game.InWater?RealmRules.CanSwim(Game.Progress.Character.Origin):Game.CanFlyHere&&Game.Progress.Crafting.WingLift(Game.Progress.Character.Origin,Game.Progress.Character.Wings)>0);
        public string HeightCaption=>Game.InWater?"Глубина "+Mathf.Max(0,4.2f-transform.position.y).ToString("0.0")+" м":"Высота "+Mathf.Max(0,transform.position.y).ToString("0.0")+" м";
        float FloorHeight()=>Game.SkyTravelActive?(Game.SkyTravel.TryFloor(transform.position,out float skyFloor)?skyFloor:RealmSkyTravelLayout.LowerFlight):Game.Area==DemoArea.EarthCapital?RealmEarthCapitalLayout.FloorBelow(transform.position.x-Game.ZoneOffset,transform.position.z,transform.position.y):Game.IsEarthWildland?Game.Stream.FloorAt(transform.position.x,transform.position.z):Game.Area==DemoArea.Forest?ImperialFrontier.Height(transform.position.x-200,transform.position.z):Game.Area==DemoArea.Town?DemoWorld.Height(transform.position.x,transform.position.z):0;
        float MaxFlightHeight=>Game.SkyTravelActive?RealmSkyTravelLayout.UpperFlight:Game.Area==DemoArea.EarthCapital&&InnateFlight?16f:Game.Area==DemoArea.Town||Game.Area==DemoArea.Forest?3f:Game.IsMinorTown?5f:12f;
        public void ClearInput(){moveFinger=lookFinger=attackFinger=ascendFinger=descendFinger=-1;moveVector=Vector2.zero;runMovement=0;Running=false;lookTravel=0;horizontalVelocity=Vector3.zero;approachTarget=null;gatherFirst=gatherSecond=null;nextGatherScan=0;}
        void VerticalCommand(int direction,float step)
        {
            if(direction==0||!CanAdjustHeight)return;
            if(Game.InWater){
                if(!Swimming){Swimming=true;swimHeight=Mathf.Clamp(transform.position.y,.13f,4.8f);}
                swimHeight=Mathf.Clamp(swimHeight+direction*step,.13f,4.8f);
            }else{
                if(!Flying&&direction>0){ToggleTravel();if(!Flying)return;}
                if(!Flying)return;
                landing=false;flightHeight=Mathf.Clamp(flightHeight+direction*step,FloorHeight()+.13f,MaxFlightHeight);
                if(direction<0&&flightHeight<=FloorHeight()+.18f&&(!Game.SkyTravelActive||Game.SkyTravel.TryFloor(transform.position,out _)))landing=true;
            }
        }
        public void RefillAir(){Air=MaxAir;airTick=0;}
        public string TravelAction=>Game.InWater?(Swimming?"На дно":"Плыть"):(Flying?"Сесть":"Взлететь");
        public void ToggleTravel()
        {
            var c=Game.Progress.Character;if(c==null)return;
            if(Game.InWater){
                if(!RealmRules.CanSwim(c.Origin)){Game.SetMessage("Жители Глубин ходят по дну. Ищи воздушный источник.");return;}
                Swimming=!Swimming;swimHeight=Mathf.Clamp(transform.position.y,.13f,4.8f);return;
            }
            if(Flying){
                if(Game.SkyTravelActive&&!Game.SkyTravel.TryFloor(transform.position,out _)){Game.SetMessage("Под вами нет площадки. Выберите остров или мост.");return;}
                landing=true;flightHeight=FloorHeight()+.13f;return;
            }
            if(!Game.CanFlyHere){Game.SetMessage("Здесь полёт невозможен.");return;}
            if(Game.Progress.Crafting.WingLift(c.Origin,c.Wings)<=0){Game.SetMessage("Нужны крылья достаточной подъёмной силы.");return;}
            if(!Game.Progress.Crafting.CanTakeOff(c.Origin,c.Wings,Stamina)){Game.SetMessage("Мало сил для взлёта.");return;}
            Flying=true;landing=false;flightHeight=Mathf.Min(MaxFlightHeight,transform.position.y+1.6f*Game.Progress.Crafting.WingLift(c.Origin,c.Wings));vertical=0;
        }
        public void ApplyCharacter(RealmCharacter c)
        {
            creationInputBlockUntil=Time.unscaledTime+.25f;
            if(wings)Destroy(wings.gameObject);
            heldWeapon.Clear();
            if(avatar){avatar.gameObject.SetActive(false);Destroy(avatar.gameObject);}
            var style=c.Class==RealmClass.Tank?RealmVisualAvatar.Style.Veteran:
                c.Class==RealmClass.Mage||c.Class==RealmClass.Healer||c.Class==RealmClass.Shaman?RealmVisualAvatar.Style.Scholar:RealmVisualAvatar.Style.Adventurer;
            avatar=RealmVisualAvatar.Build(fullRig,palette,c.Class==RealmClass.Tank,style);bodyArm=avatar.RightHand;
            wings=c.Wings==WingKind.None?null:RealmWings.Create(fullRig,palette,c.Wings==WingKind.Heavy);
            foreach(var r in fullRig.GetComponentsInChildren<Renderer>())r.shadowCastingMode=Tactical?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            SyncHeldWeapon();
            ApplyHeroVisibility();
            RefillAir();
        }
        // Reconcile even while inventory is open, before the gameplay/modal
        // early returns; character restoration and both cameras use this same
        // source of truth. No write to the inventory or combat state.
        public void SyncHeldWeapon()
        {
            if(Game==null||!fullRig||!bodyArm||!weapon||!palette)return;
            var progress=Game.Progress;var cls=progress.Character?.Class??RealmClass.Warrior;
            if(heldWeapon.Sync(bodyArm,weapon,palette,cls,progress.EquippedWeapon)){
                ApplyHeroVisibility();
                if(!Tactical&&Eyes)EnsureViewClear();
            }
        }
        float visualGaitYaw,visualGaitSign=1;
        float gait,orbit,targetOrbit,cameraDistance=-1,smoothFocusY,focusVelocity,walkBlend,swingDuration=.35f;
        Vector3 horizontalVelocity;Quaternion attackFacing;bool faceAttack;
        readonly RealmCameraCast cameraHits=new RealmCameraCast();
        readonly RealmTacticalOcclusion cutaway=new RealmTacticalOcclusion();
        public DemoInteractable Target {get;private set;}
        readonly Collider[] gatheringHits=new Collider[64];
        DemoInteractable gatherFirst,gatherSecond;
        float nextGatherScan;
        public DemoInteractable GatherChoice(int index)=>index==0?gatherFirst:index==1?gatherSecond:null;
        public DemoEnemy NearEnemy {get;private set;}
        public DemoEnemy LockedEnemy {get;private set;}
        readonly List<DemoEnemy> targetChoices=new List<DemoEnemy>();
        public void CycleTarget(){
            approachTarget=null;targetChoices.Clear();foreach(var enemy in Game.VisibleEnemies())targetChoices.Add(enemy);
            targetChoices.Sort((a,b)=>Vector3.SqrMagnitude(transform.position-a.transform.position).CompareTo(Vector3.SqrMagnitude(transform.position-b.transform.position)));
            if(targetChoices.Count==0){LockedEnemy=null;aimAssist=false;Game.SetMessage("Нет видимых целей.");return;}
            int next=targetChoices.IndexOf(LockedEnemy)+1;
            LockedEnemy=next>=targetChoices.Count?null:targetChoices[next];if(!LockedEnemy)aimAssist=false;
            if(LockedEnemy&&!Tactical){
                var d=LockedEnemy.CombatPoint(AimOrigin)-AimOrigin;
                if(d.sqrMagnitude>.01f){var aim=Quaternion.LookRotation(d);assistYaw=aim.eulerAngles.y;assistPitch=Mathf.Clamp(Mathf.DeltaAngle(0,aim.eulerAngles.x),-82,82);aimAssist=true;}
            }
        }
        public bool JoystickHeld=>moveFinger>=0;
        public Vector2 JoystickOrigin=>moveOrigin;
        float lookTravel;
        void ChooseTarget(Vector2 pos){
            if(!Tactical)return;
            DemoEnemy nearest=null;float best=Screen.height*.095f;
            foreach(var e in Game.VisibleEnemies()){
                var q=Eyes.WorldToScreenPoint(e.CombatCenter);
                if(q.z<=0)continue;float d=Vector2.Distance(pos,new Vector2(q.x,q.y));if(d<best){best=d;nearest=e;}
            }
            approachTarget=null;LockedEnemy=nearest;
        }
        public bool Guarding => guard>0;
        public bool Dodging => dodge>0;
        float guard,dodge,attackCooldown;
        Vector3 dodgeDirection;
        Transform weapon;
        bool aimAssist;float assistYaw,assistPitch;
        float speed,vertical,swing;
        int moveFinger=-1,lookFinger=-1,attackFinger=-1;
        DemoEnemy approachTarget;bool approachMagic;float approachUntil,nextApproachAt;
        Vector2 moveOrigin,moveInputOrigin,moveVector;
        public Vector2 TouchJoystick=>moveVector;
        public static FirstPersonHero Create(DemoBootstrap game,DemoPalette palette)
        {
            var n=new GameObject("First person hero");
            var cc=n.AddComponent<CharacterController>();cc.height=1.80f;cc.radius=.33f;cc.center=new Vector3(0,.91f,0);
            cc.stepOffset=.35f;cc.slopeLimit=50;cc.skinWidth=.035f;
            var hero=n.AddComponent<FirstPersonHero>();hero.Body=cc;hero.Game=game;hero.palette=palette;
            var eyes=Geometry.Group("Hero's eyes",n.transform,new Vector3(0,1.58f,0));
            hero.Eyes=eyes.AddComponent<Camera>();hero.originalCameraMask=hero.Eyes.cullingMask;hero.Eyes.nearClipPlane=.055f;hero.Eyes.farClipPlane=150;
            hero.Eyes.fieldOfView=73;hero.Eyes.tag="MainCamera";eyes.AddComponent<AudioListener>();
            hero.Eyes.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            // Camera-local equipment root, synchronized with the same actual
            // held weapon as the full-body hero.
            var weapon=Geometry.Group("View weapon",eyes.transform,new Vector3(.48f,-.57f,.94f));
            // Visible full-body hero in tactical mode; the same meshes cast
            // shadows only in the first-person camera to avoid clipping.
            var shadowRig=Geometry.Group("Hero's imperial avatar",n.transform,Vector3.zero).transform;
            hero.fullRig=shadowRig;
            hero.avatar=RealmVisualAvatar.Build(shadowRig,palette,false);
            hero.bodyArm=hero.avatar.RightHand;
            hero.weapon=weapon.transform;hero.weapon.localRotation=Quaternion.Euler(12,0,-18);
            hero.SyncHeldWeapon();
            hero.TouchMode=Application.isMobilePlatform || (Application.platform==RuntimePlatform.WebGLPlayer&&Input.touchSupported);
            hero.SetTactical(hero.TouchMode&&PlayerPrefs.GetInt("seal_camera_mode",1)==1,false);
            return hero;
        }
        public void ToggleCamera()=>SetTactical(!Tactical,true);
        void SetTactical(bool value,bool persist)
        {
            cutaway.Reset();Tactical=value;cameraDistance=-1;smoothFocusY=transform.position.y+.62f;focusVelocity=0;targetOrbit=orbit;
            if(persist)PlayerPrefs.SetInt("seal_camera_mode",value?1:0);
            ApplyHeroVisibility();
            Game.SceneWorld.SetTactical(value);
            ApplyCamera();
        }
        void ApplyCamera()
        {
            if(Tactical){
                cutaway.Begin();
                var offset=Quaternion.Euler(0,orbit,0)*new Vector3(0,8.9f,-5.7f)*RealmControlSettings.CameraScale;
                float y=transform.position.y+.62f;
                if(cameraDistance<0||Mathf.Abs(smoothFocusY-y)>2)smoothFocusY=y;
                else smoothFocusY=Mathf.SmoothDamp(smoothFocusY,y,ref focusVelocity,.09f);
                var focus=new Vector3(transform.position.x,smoothFocusY,transform.position.z);
                var desired=transform.position+offset;var delta=desired-focus;
                float distance=delta.magnitude;
                distance=cameraHits.Resolve(focus,delta.normalized,distance,transform,cutaway);
                // Move inward immediately to avoid walls; ease outward so
                // the view does not snap while passing successive columns.
                cameraDistance=cameraDistance<0||distance<cameraDistance?distance:Mathf.MoveTowards(cameraDistance,distance,Time.deltaTime*9);
                Eyes.transform.position=focus+delta.normalized*cameraDistance;
                Eyes.transform.rotation=Quaternion.LookRotation(focus-Eyes.transform.position,Vector3.up);
                Eyes.fieldOfView=57;cutaway.End(Time.deltaTime);
            }else{
                cutaway.Reset();
                Eyes.transform.localPosition=new Vector3(0,1.58f,0);
                Eyes.transform.localRotation=Quaternion.Euler(Pitch,0,0);
                Eyes.fieldOfView=73;EnsureViewClear();
            }
        }
        void EnsureViewClear(){
            var equipment=heldWeapon.ViewModel;var viewRenderers=heldWeapon.ViewRenderers;
            if(!weapon||!equipment||viewRenderers.Length==0)return;
            var viewEquipment=equipment.transform;
            if(!RealmControlSettings.ShowWeapon){weapon.gameObject.SetActive(false);return;}
            // The camera is never allowed to remain inside a view model, or
            // present a giant opaque mesh. Shrink safely, otherwise hide it.
            for(int i=0;i<3;i++){
                var bounds=RealmForgeArt.ModelBounds(Eyes.transform,viewRenderers);
                if(RealmForgeArt.ViewSafe(bounds,Eyes.fieldOfView,Eyes.aspect,Eyes.nearClipPlane)){weapon.gameObject.SetActive(true);return;}
                if(viewEquipment.localScale.x<=.23f)break;
                viewEquipment.localScale*=.75f;
            }
            weapon.gameObject.SetActive(false);
        }
        public void Face(Vector3 target){
            if(!Tactical&&TouchMode){
                var aim=target-AimOrigin;if(aim.sqrMagnitude>.001f){var q=Quaternion.LookRotation(aim);assistYaw=q.eulerAngles.y;assistPitch=Mathf.Clamp(Mathf.DeltaAngle(0,q.eulerAngles.x),-82,82);aimAssist=true;}
                return;
            }
            var d=target-transform.position;d.y=0;if(d.sqrMagnitude>.001f){attackFacing=Quaternion.LookRotation(d);faceAttack=true;}
        }
        public void Teleport(Vector3 at,float yaw)
        {
            cutaway.Reset();Body.enabled=false;transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));Body.enabled=true;
            vertical=0;speed=0;walkBlend=0;faceAttack=aimAssist=false;cameraDistance=-1;smoothFocusY=at.y+.62f;guard=dodge=0;Flying=Swimming=landing=false;RefillAir();Pitch=0;ClearInput();NearEnemy=LockedEnemy=null;ApplyCamera();Target=null;
        }
        void Update()
        {
            SyncHeldWeapon();
            if(Game==null||Body==null||Eyes==null||Game.CreationOpen||Game.MainMenu!=null&&Game.MainMenu.InputBlocked||Time.unscaledTime<creationInputBlockUntil){ClearInput();return;}
            TouchMode=TouchMode || Input.touchCount>0;
            if(Input.GetKeyDown(KeyCode.Tab))Game.Hud.Dispatch(HudAction.Menu);
            if(Input.GetKeyDown(KeyCode.Escape))Cursor.lockState=CursorLockMode.None;
            // Solo gameplay pauses while reading an atlas, inventory or talents.
            // Simulated economy continues, but neither side refreshes combat resources.
            if(Game.Hud.MenuOpen){
                if(Game.Hud.DialogueOpen){TickBreathing();attackCooldown=Mathf.Max(0,attackCooldown-Time.deltaTime);guard=Mathf.Max(0,guard-Time.deltaTime);dodge=Mathf.Max(0,dodge-Time.deltaTime);}
                ClearInput();Vector2 modalMovement=Vector2.zero,modalLook=Vector2.zero;bool modalUse=false;
                if(TouchMode)HandleTouch(ref modalMovement,ref modalLook,ref modalUse);
                ClearInput();return;
            }
            attackCooldown=Mathf.Max(0,attackCooldown-Time.deltaTime);
            guard=Mathf.Max(0,guard-Time.deltaTime);dodge=Mathf.Max(0,dodge-Time.deltaTime);
            bool mouseDown=!TouchMode&&Input.GetMouseButtonDown(0);
            bool alreadyLocked=Cursor.lockState==CursorLockMode.Locked;
            if(mouseDown&&!alreadyLocked&&!Game.Hud.MenuOpen&&Game.Hud.TouchHit(Input.mousePosition)==HudAction.None)Cursor.lockState=CursorLockMode.Locked;
            bool paused=Game.Hud.MenuOpen;if(paused)ClearInput();
            Vector2 movement=paused?Vector2.zero:new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            Vector2 look=Vector2.zero; bool usePressed=!paused&&Input.GetKeyDown(KeyCode.E);
            if(!TouchMode&&!paused&&Cursor.lockState==CursorLockMode.Locked)look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2.15f;
            if(TouchMode)HandleTouch(ref movement,ref look,ref usePressed);
            if(Game.Hud.MenuOpen){ClearInput();return;}
            if(!Game.Hud.MenuOpen){int rise=(ascendFinger>=0||Input.GetKey(KeyCode.PageUp)?1:0)-(descendFinger>=0||Input.GetKey(KeyCode.PageDown)?1:0);VerticalCommand(rise,Time.deltaTime*2.7f);}
            if(!Game.Hud.MenuOpen){
                if(mouseDown&&alreadyLocked)Attack(false);
                if(Input.GetKeyDown(KeyCode.Q))Attack(true);
                if(Input.GetKeyDown(KeyCode.R)||Input.GetMouseButtonDown(1))Guard();
                if(Input.GetKeyDown(KeyCode.Space))Dodge();
                if(Input.GetKeyDown(KeyCode.H))Game.Drink();
            }else{movement=Vector2.zero;look=Vector2.zero;usePressed=false;ClearInput();}
            look*=RealmControlSettings.Sensitivity;if(RealmControlSettings.InvertY)look.y=-look.y;
            if(Tactical){targetOrbit+=look.x;orbit=Mathf.LerpAngle(orbit,targetOrbit,1-Mathf.Exp(-Time.deltaTime*15));}
            else{
                if(look.sqrMagnitude>.02f){aimAssist=false;LockedEnemy=null;approachTarget=null;}
                if(aimAssist&&LockedEnemy){transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.Euler(0,assistYaw,0),Time.deltaTime*650);Pitch=Mathf.MoveTowards(Pitch,assistPitch,Time.deltaTime*460);
                    if(Quaternion.Angle(transform.rotation,Quaternion.Euler(0,assistYaw,0))<1&&Mathf.Abs(Pitch-assistPitch)<1)aimAssist=false;
                }else{transform.Rotate(0,look.x,0);Pitch=Mathf.Clamp(Pitch-look.y,-82,82);}
            }

            // Mobile attack can request a short, collision-respecting approach.
            // Movement and camera gestures always override the assistance.
            if(approachTarget){
                bool manual=movement.sqrMagnitude>.04f||look.sqrMagnitude>.02f;
                if(manual||Dodging||Guarding||Flying||Swimming||!Game.InCombatZone||approachTarget.Dead||!approachTarget.gameObject.activeInHierarchy||!Game.EnemyVisible(approachTarget)||Time.unscaledTime>approachUntil){
                    approachTarget=null;nextApproachAt=Time.unscaledTime+.55f;
                }else if(approachTarget.CombatDistance(AimOrigin)<=RealmCombatReach.AttackRange(Game.Progress.Character.Class,approachMagic)){
                    movement=Vector2.zero;
                    if(attackCooldown<=0){bool magic=approachMagic;approachTarget=null;Attack(magic);}
                }else{
                    Vector3 delta=approachTarget.transform.position-transform.position;delta.y=0;
                    Vector3 relative=(Tactical?Quaternion.Inverse(Quaternion.Euler(0,orbit,0)):Quaternion.Inverse(transform.rotation))*delta.normalized;
                    movement=new Vector2(relative.x,relative.z)*.82f;
                }
            }
            movement=Vector2.ClampMagnitude(movement,1);
            runMovement=movement.magnitude;
            Running=RealmRunMode.IsRunning(runMovement,Stamina,Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift),TouchMode&&RunRequested);
            float wanted=RealmRunMode.BaseSpeed(Running);
            if(Game.Progress.Character.Class==RealmClass.Tank)wanted*=.86f;
            if(Game.Progress.Character.Class==RealmClass.Duelist)wanted*=1.08f;
            if(Flying)wanted*=1.24f*Game.Progress.Crafting.WingLift(Game.Progress.Character.Origin,Game.Progress.Character.Wings);
            if(Game.InWater)wanted*=Game.Progress.Character.Origin==Kingdom.Water?.92f:.72f;
            if(Flying){
                var craft=Game.Progress.Crafting;var w=Game.Progress.Character.Wings;
                float stamina=Stamina;
                bool sustained=craft.AdvanceFlight(Game.Progress.Character.Origin,w,Time.deltaTime,ref stamina,ref flightWear);
                Stamina=stamina;
                if(!sustained){Flying=false;vertical=0;Game.SetMessage("Крылья устали. Посадка.");}
            }else Stamina=RealmRules.AdvanceGroundStamina(Stamina,Time.deltaTime,Running);
            float dt=Mathf.Min(Time.deltaTime,.08f);
            if(Body.isGrounded&&vertical<0)vertical=-1.8f;
            vertical=Mathf.Max(-30,vertical-18f*Time.deltaTime);
            if(!Game.CanFlyHere)Flying=false;
            if(Flying){
                if(landing&&Game.SkyTravelActive&&!Game.SkyTravel.TryFloor(transform.position,out _)){landing=false;flightHeight=transform.position.y;Game.SetMessage("Посадка отменена: под вами нет площадки.");}
                vertical=Mathf.Clamp((flightHeight-transform.position.y)*3,-3,3);if(landing&&(transform.position.y<=FloorHeight()+.22f||Body.isGrounded&&vertical<=0)){Flying=false;landing=false;vertical=-1.8f;}}
            if(Game.InWater&&Swimming){vertical=Mathf.Clamp((swimHeight-transform.position.y)*2,-2.5f,2.5f);if(swimHeight<=.15f&&transform.position.y<.24f){Swimming=false;vertical=-1.8f;}}
            if(!Game.InWater)Swimming=false;
            if(wings)wings.Flying=Flying;
            Vector3 direction=Tactical?Quaternion.Euler(0,orbit,0)*new Vector3(movement.x,0,movement.y):transform.right*movement.x+transform.forward*movement.y;
            if(Tactical&&!Dodging){
                if(faceAttack&&swing>0)transform.rotation=Quaternion.RotateTowards(transform.rotation,attackFacing,dt*900);
                else {faceAttack=false;if(direction.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),dt*540);}
            }
            var destination=direction.normalized*wanted*movement.magnitude;
            horizontalVelocity=Vector3.MoveTowards(horizontalVelocity,destination,dt*(movement.sqrMagnitude>.01f?16:21));
            if(Dodging)horizontalVelocity=Vector3.zero;
            var before=transform.position;
            var motion=((Dodging?dodgeDirection*7.5f:horizontalVelocity)+Vector3.up*vertical)*dt;
            if(Game.SkyTravelActive){motion=Game.SkyTravel.LimitMotion(before,motion,out bool clipped);if(clipped)Game.SetMessage("Граница облачного архипелага. Вернитесь к островам.");}
            Body.Move(motion);
            // Preserve the actual post-controller displacement before any fall
            // recovery/teleport. Horizontal gait and speed retain their old values.
            var postMove=transform.position;
            var actualTravel=postMove-before;
            var travelled=actualTravel;travelled.y=0;
            speed=travelled.magnitude/Mathf.Max(.001f,dt);
            bool visualRecovery=transform.position.y<-9;
            if(visualRecovery){if(Game.SkyTravelActive)Game.RecoverSkyFall();else Game.ResetLocation();}
            TickBreathing();
            swing=Mathf.Max(0,swing-Time.deltaTime);float attack=swing>0?1-swing/swingDuration:0;
            var cls=Game.Progress.Character.Class;
            var visualClass=RealmWeaponLook.PoseClass(cls,Game.Progress.EquippedWeapon);
            weapon.localRotation=RealmForgeArt.ViewPose(visualClass,attack,Guarding,Time.time);
            walkBlend=Mathf.MoveTowards(walkBlend,Mathf.Clamp01(speed/3.3f),dt*5);
            gait=avatar.AdvanceLocomotion(gait,travelled.magnitude,new RealmMotion.Gait(speed,walkBlend,Running));
            var localTravel=transform.InverseTransformDirection(travelled);
            float gaitYaw=0,forwardSign=1;
            if(localTravel.sqrMagnitude>.000001f){gaitYaw=Mathf.Atan2(localTravel.x,localTravel.z)*Mathf.Rad2Deg;if(Mathf.Abs(gaitYaw)>90){forwardSign=-1;gaitYaw+=gaitYaw>0?-180:180;}gaitYaw=Mathf.Clamp(gaitYaw,-58,58)*walkBlend;}
            visualGaitYaw=Mathf.Lerp(visualGaitYaw,gaitYaw,1-Mathf.Exp(-dt*12));
            visualGaitSign=Mathf.Lerp(visualGaitSign,forwardSign,1-Mathf.Exp(-dt*14));
            var wantedWeapon=new Vector3(.48f,-.57f+(Body.isGrounded?Mathf.Sin(gait)*.018f*walkBlend:0),.94f);
            weapon.localPosition=Vector3.Lerp(weapon.localPosition,wantedWeapon,1-Mathf.Exp(-dt*15));
            RealmFlightVisual.Input? airVisual=null;
            if(Flying){
                // Recovery or another reposition after Body.Move is a visual
                // discontinuity, never an apparent high-speed flight gesture.
                bool discontinuity=visualRecovery||actualTravel.sqrMagnitude>64||(transform.position-postMove).sqrMagnitude>.0001f;
                var localAir=!discontinuity&&dt>.001f?transform.InverseTransformDirection(actualTravel)/dt:Vector3.zero;
                float visualUp=!discontinuity&&dt>.001f?actualTravel.y/dt:0;
                airVisual=new RealmFlightVisual.Input(localAir.x,localAir.z,visualUp,transform.eulerAngles.y,dt,discontinuity,!wings||wings.FlightVisualFullyOpen,wings?wings.FlightVisualPhase:float.NaN,wings?wings.FlightVisualSpread:1);
            }
            avatar.PoseLocomotion(Time.time,gait,walkBlend,Running,attack,Guarding,Flying||Swimming,speed,visualGaitYaw,visualGaitSign,airVisual);
            avatar.PoseClassAttack(visualClass,attack,Guarding,Flying||Swimming);
            ApplyCamera();
            UpdateTarget();if(LockedEnemy&&(!LockedEnemy.gameObject.activeInHierarchy||LockedEnemy.Dead||Vector3.Distance(transform.position,LockedEnemy.transform.position)>12))LockedEnemy=null;NearEnemy=LockedEnemy?LockedEnemy:Game.FindEnemy(8f,false);
            if(usePressed)UseTarget();
            if(Input.GetKeyDown(KeyCode.F2))Game.CycleQuality();
        }
        void TickBreathing()
        {
            if(Game.InWater&&transform.position.y<4.2f){
                Air=Mathf.Max(0,Air-Time.deltaTime);
                airWear+=Time.deltaTime;if(airWear>25){airWear=0;Game.Progress.Crafting.WearAirGear();Air=Mathf.Min(Air,MaxAir);}
                if(Air<=0){airTick+=Time.deltaTime;if(airTick>1){airTick=0;Game.Drown();}}
            }else RefillAir();
        }
        // Mobile contacts can vanish between frames (OS interruption, view
        // change), without an Ended/Canceled event. Reconcile held IDs before
        // dispatching the current frame; Began means a new contact, even if its
        // fingerId was recycled. Keep explicit Ended/Canceled for normal release
        // and tap handling below.
        public static bool TouchOwnerPresent(int owner,Touch[] frame)
        {
            if(owner<0||frame==null)return false;
            foreach(var touch in frame)
                if(touch.fingerId==owner)return touch.phase!=TouchPhase.Began;
            return false;
        }
        void HandleTouch(ref Vector2 movement,ref Vector2 look,ref bool usePressed)
        {
            Touch[] frame=Input.touches;
            if(!TouchOwnerPresent(moveFinger,frame)){moveFinger=-1;moveVector=Vector2.zero;}
            if(!TouchOwnerPresent(lookFinger,frame)){lookFinger=-1;lookTravel=0;}
            if(!TouchOwnerPresent(attackFinger,frame))attackFinger=-1;
            if(!TouchOwnerPresent(ascendFinger,frame))ascendFinger=-1;
            if(!TouchOwnerPresent(descendFinger,frame))descendFinger=-1;
            foreach(Touch touch in frame)
            {
                Vector2 pos=touch.position;
                if(touch.phase==TouchPhase.Began)
                {
                    var action=Game.Hud.TouchHit(pos);
                    if(action!=HudAction.None){
                        if(action==HudAction.Ascend){ascendFinger=touch.fingerId;VerticalCommand(1,.22f);}
                        else if(action==HudAction.Descend){descendFinger=touch.fingerId;VerticalCommand(-1,.22f);}
                        else{bool dialogueWasOpen=Game.Hud.DialogueOpen;Game.Hud.Dispatch(action);if(dialogueWasOpen||Game.Hud.DialogueOpen){ClearInput();return;}if(action==HudAction.Attack&&!Game.Hud.MenuOpen)attackFinger=touch.fingerId;}
                        continue;
                    }
                    if(Game.Hud.MenuOpen)continue;
                    if(Game.Hud.InJoystick(pos)&&moveFinger<0){moveFinger=touch.fingerId;moveOrigin=Game.Hud.ClampJoystickOrigin(pos);moveInputOrigin=RealmControlSettings.FixedJoystick?moveOrigin:pos;moveVector=Vector2.zero;}
                    else if(lookFinger<0){lookFinger=touch.fingerId;lookTravel=0;}
                }
                if(touch.fingerId==ascendFinger||touch.fingerId==descendFinger){if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled){if(touch.fingerId==ascendFinger)ascendFinger=-1;else descendFinger=-1;}continue;}
                if(touch.fingerId==attackFinger){if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)attackFinger=-1;continue;}
                if(touch.fingerId==moveFinger)
                {
                    moveVector=RealmMobileHudLayout.JoystickVector(pos,moveInputOrigin,Game.Hud.JoystickRadius);
                    if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled){moveFinger=-1;moveVector=Vector2.zero;}
                }
                else if(touch.fingerId==lookFinger)
                {
                    if(touch.phase==TouchPhase.Moved){lookTravel+=touch.deltaPosition.magnitude;look+=touch.deltaPosition*(.17f*720/Mathf.Max(360,Screen.height));}
                    if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled){if(touch.phase==TouchPhase.Ended&&lookTravel<Screen.height*.025f)ChooseTarget(pos);lookFinger=-1;lookTravel=0;}
                }
            }
            if(attackFinger>=0&&!Game.Hud.MenuOpen)Attack(false);
            movement+=moveVector;
        }
        bool ResourceInReach(DemoInteractable item,out float distance)
        {
            if(!RealmGatherReach.TryDistance(Game,transform,AimOrigin,item,out distance))return false;
            var node=Game.Progress.Crafting.GetNode(item.resourceId);
            return node!=null&&node.Rule.Material==item.materialId&&RealmEconomy.Catalog.ContainsKey(item.materialId);
        }
        // Never reuse a previous rank as an identity: two nearby nodes can
        // change order while the player is moving. The HUD captures the item
        // and id actually shown, and this entry point rechecks physical reach.
        public void UseResource(DemoInteractable item,string id)
        {
            if(Game.Hud.MenuOpen||Game.Progress.Defeated||!item||item.resourceId!=id)return;
            if(!ResourceInReach(item,out _)){Game.SetMessage("Подойди к ресурсу ближе.");return;}
            // The existing resource interaction calls TryGather -> CanGather,
            // enforcing current tool durability, capacity, cooldown and quantity.
            Game.Interact(item);
            nextGatherScan=0;
        }
        void RefreshGatherChoices()
        {
            if(!TouchMode||Game.Hud.MenuOpen||Game.Progress.Defeated){gatherFirst=gatherSecond=null;nextGatherScan=0;return;}
            if(Time.unscaledTime<nextGatherScan)return;
            nextGatherScan=Time.unscaledTime+.12f;
            gatherFirst=gatherSecond=null;
            float first=float.MaxValue,second=float.MaxValue;
            var hits=gatheringHits;
            int count=Physics.OverlapSphereNonAlloc(AimOrigin,RealmGatherReach.Reach+.1f,hits,~0,QueryTriggerInteraction.Collide);
            if(count==hits.Length){hits=Physics.OverlapSphere(AimOrigin,RealmGatherReach.Reach+.1f,~0,QueryTriggerInteraction.Collide);count=hits.Length;}
            bool Before(float a,DemoInteractable item,float b,DemoInteractable other)=>a<b||(Mathf.Approximately(a,b)&&(!other||string.CompareOrdinal(item.resourceId,other.resourceId)<0));
            for(int i=0;i<count;i++){
                var collider=hits[i];if(!collider)continue;
                var item=collider.GetComponentInParent<DemoInteractable>();
                if(!item||item.action!=DemoInteraction.Resource||item==gatherFirst||item==gatherSecond||
                    gatherFirst&&item.resourceId==gatherFirst.resourceId||gatherSecond&&item.resourceId==gatherSecond.resourceId)continue;
                if(!ResourceInReach(item,out float distance))continue;
                var node=Game.Progress.Crafting.GetNode(item.resourceId);
                if(node.ReadyAt>Game.Economy.GameMinutes)continue;
                if(Before(distance,item,first,gatherFirst)){gatherSecond=gatherFirst;second=first;gatherFirst=item;first=distance;}
                else if(Before(distance,item,second,gatherSecond)){gatherSecond=item;second=distance;}
            }
        }
        void UpdateTarget()
        {
            RefreshGatherChoices();
            Target=null;
            if(Tactical){
                float best=3.1f;
                foreach(var collider in Physics.OverlapSphere(AimOrigin,3.2f,~0,QueryTriggerInteraction.Collide)){
                    var item=collider.GetComponentInParent<DemoInteractable>();if(!item)continue;
                    float dist=Vector3.Distance(AimOrigin,collider.ClosestPoint(AimOrigin));
                    if(dist>best||!Game.ClearSight(AimOrigin,item.InteractionPoint,transform,item.transform))continue;
                    best=dist;Target=item;
                }
                return;
            }
            // Respect intervening actual colliders, including walls.
            var hits=Physics.RaycastAll(Eyes.transform.position,Eyes.transform.forward,3.15f,~0,QueryTriggerInteraction.Collide);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {
                if(hit.collider.transform.IsChildOf(transform))continue;
                var item=hit.collider.GetComponentInParent<DemoInteractable>();
                if(item){Target=item;break;}
                if(!hit.collider.isTrigger)break;
            }
        }
        public void UseTarget(){
            if(!Target||Game.Hud.MenuOpen)return;
            if(Target.action==DemoInteraction.Resource){UseResource(Target,Target.resourceId);return;}
            if(Game.Hud.TryOpenDialogue(Target))return;
            var interaction=Target.action;string before=Game.Message;
            Game.Interact(Target);
            if(Game.Message==before)return;
            switch(interaction){
                case DemoInteraction.Guide:case DemoInteraction.Recruit:case DemoInteraction.TownErrand:case DemoInteraction.CitizenTalk:
                case DemoInteraction.Craftsman:case DemoInteraction.WingMerchant:case DemoInteraction.HuntingBoard:
                case DemoInteraction.SenateChoice:case DemoInteraction.Temple:case DemoInteraction.AuctionHouse:
                    Game.Hud.RecordDialogue(Game.Message);break;
            }
        }
        public void Attack(bool magic)
        {
            if(attackCooldown>0||Game.Progress.Defeated||Game.Hud.MenuOpen)return;
            var cls=Game.Progress.Character.Class;if(magic&&!RealmRules.CanCastMagic(cls))return;
            bool healing=magic&&cls==RealmClass.Healer;
            float range=RealmCombatReach.AttackRange(cls,magic);
            var enemy=healing?null:Game.FindEnemy(range,true);
            if(TouchMode&&!healing&&Game.InCombatZone&&!enemy){
                var candidate=Game.FindEnemy(RealmCombatReach.Acquire,true);
                bool manual=moveFinger>=0&&moveVector.sqrMagnitude>.04f;
                if(candidate&&Time.unscaledTime>=nextApproachAt&&RealmCombatReach.ApproachAllowed(TouchMode,!Game.InCombatZone,manual,Flying||Swimming,Game.EnemyVisible(candidate),candidate.CombatDistance(AimOrigin),range)){
                    if(approachTarget!=candidate||approachMagic!=magic){
                        LockedEnemy=candidate;approachTarget=candidate;approachMagic=magic;approachUntil=Time.unscaledTime+5f;
                        Game.SetMessage("Приближаюсь к "+candidate.Title+".");
                    }
                    return;
                }
                // Failed targeting no longer spends stamina or mana.
                Game.SetMessage(Game.AttackFailure(range));return;
            }
            if(TouchMode&&!healing&&enemy)LockedEnemy=enemy;
            approachTarget=null;
            float cost=cls==RealmClass.Duelist?7:10;
            if(!magic&&Stamina<cost)return;
            if(magic&&!Game.Progress.SpendMana(12)){Game.SetMessage("Мало маны.");return;}
            if(!magic)Stamina=Mathf.Max(0,Stamina-cost);
            attackCooldown=RealmCombatRules.AttackCooldown(Game.Progress.Character.Agility,cls==RealmClass.Duelist,magic)*Game.Progress.TalentAttackScale;lastCooldown=attackCooldown;
            swingDuration=Mathf.Min(attackCooldown*.95f,cls==RealmClass.Tank?.48f:cls==RealmClass.Duelist?.27f:cls==RealmClass.Mage||cls==RealmClass.Healer||cls==RealmClass.Shaman?.44f:.36f);
            swing=swingDuration;guard=0;
            Game.Attack(magic,enemy);
        }
        public void Guard(){approachTarget=null;if(Stamina>=8&&!Dodging){Stamina-=8;guard=1.5f;}}
        public void Dodge()
        {
            approachTarget=null;
            float cost=Mathf.Max(2,RealmCombatRules.DodgeCost(Game.Progress.Character.Agility)-Game.Progress.TalentDodgeDiscount);if(Stamina<cost||Dodging)return;
            Stamina-=cost;guard=0;dodge=RealmCombatRules.DodgeDuration(Game.Progress.Character.Agility);
            dodgeDirection=moveVector.sqrMagnitude>.04f?(Tactical?Quaternion.Euler(0,orbit,0)*new Vector3(moveVector.x,0,moveVector.y):transform.right*moveVector.x+transform.forward*moveVector.y).normalized:-transform.forward;
        }
        void OnDisable(){cutaway.Reset();Cursor.lockState=CursorLockMode.None;ClearInput();}
        void OnApplicationFocus(bool focused){if(!focused){cutaway.Reset();ClearInput();}}
        void OnApplicationPause(bool paused){if(paused){cutaway.Reset();ClearInput();}}
    }
}
