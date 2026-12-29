using System;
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
        public float Stamina {get;private set;}=100;
        public float Pitch {get;private set;}
        public bool TouchMode {get;private set;}
        public bool Running {get;private set;}
        public bool Tactical {get;private set;}
        public Vector3 AimOrigin=>transform.position+Vector3.up*1.50f;
        public float AttackCooldown=>attackCooldown;
        public float GuardTime=>guard;
        public float DodgeTime=>dodge;
        Transform fullRig,bodyArm,bodyLegA,bodyLegB;
        DemoPalette palette;
        RealmWings wings;
        GameObject avatarWeapon;
        public float Air {get;private set;}=60;
        public float MaxAir=>Game.Progress.Character!=null?RealmRules.Breath(Game.Progress.Character.Origin)+Game.Progress.Crafting.AirBreathBonus:60;
        public bool Flying{get;private set;}
        public bool Swimming{get;private set;}
        float flightHeight,swimHeight,airTick,creationInputBlockUntil,flightWear,airWear;
        bool landing;
        int ascendFinger=-1,descendFinger=-1;
        public bool CanAdjustHeight=>Game.Progress.Character!=null&&(Game.InWater?RealmRules.CanSwim(Game.Progress.Character.Origin):Game.CanFlyHere&&Game.Progress.Crafting.WingLift(Game.Progress.Character.Origin,Game.Progress.Character.Wings)>0);
        public string HeightCaption=>Game.InWater?"Глубина "+Mathf.Max(0,4.2f-transform.position.y).ToString("0.0")+" м":"Высота "+Mathf.Max(0,transform.position.y).ToString("0.0")+" м";
        float FloorHeight()=>Game.Area==DemoArea.Forest?ImperialFrontier.Height(transform.position.x-200,transform.position.z):Game.Area==DemoArea.Town?DemoWorld.Height(transform.position.x,transform.position.z):0;
        float MaxFlightHeight=>Game.Area==DemoArea.Town||Game.Area==DemoArea.Forest?3f:Game.IsMinorTown?5f:12f;
        public void ClearInput(){moveFinger=lookFinger=attackFinger=ascendFinger=descendFinger=-1;moveVector=Vector2.zero;}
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
                if(direction<0&&flightHeight<=FloorHeight()+.18f)landing=true;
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
            if(Flying){landing=true;flightHeight=FloorHeight()+.13f;return;}
            if(!Game.CanFlyHere){Game.SetMessage("Здесь полёт невозможен.");return;}
            if(Game.Progress.Crafting.WingLift(c.Origin,c.Wings)<=0){Game.SetMessage("Нужны крылья достаточной подъёмной силы.");return;}
            if(Stamina<10){Game.SetMessage("Мало сил для взлёта.");return;}
            Flying=true;landing=false;flightHeight=Mathf.Min(MaxFlightHeight,transform.position.y+1.6f*Game.Progress.Crafting.WingLift(c.Origin,c.Wings));vertical=0;
        }
        public void ApplyCharacter(RealmCharacter c)
        {
            creationInputBlockUntil=Time.unscaledTime+.25f;
            if(wings)Destroy(wings.gameObject);
            wings=c.Wings==WingKind.None?null:RealmWings.Create(fullRig,palette,c.Wings==WingKind.Heavy);
            foreach(var r in fullRig.GetComponentsInChildren<Renderer>())r.shadowCastingMode=Tactical?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            if(avatarWeapon){avatarWeapon.SetActive(false);Destroy(avatarWeapon);}
            if(c.Class==RealmClass.Archer||c.Class==RealmClass.Mage||c.Class==RealmClass.Healer||c.Class==RealmClass.Shaman||c.Class==RealmClass.Tank){
                string weaponName=c.Class==RealmClass.Archer?"Лук":c.Class==RealmClass.Tank?"Боевой молот":"Посох";
                var n=Geometry.Group(weaponName,bodyArm,new Vector3(0,-.55f,.08f));avatarWeapon=n;
                if(c.Class==RealmClass.Archer){
                    // Two curved limbs meet at a wrapped hand grip.
                    for(int i=0;i<11;i++){float angle=(-70+i*14)*Mathf.Deg2Rad;var bow=Geometry.Ball("Carved bow stave",n.transform,new Vector3(Mathf.Cos(angle)*.34f-.18f,Mathf.Sin(angle)*.48f,0),new Vector3(.075f,.13f,.065f),palette.oak);bow.transform.localRotation=Quaternion.Euler(0,0,-angle*Mathf.Rad2Deg);}
                    Geometry.Cylinder("Bow string",n.transform,new Vector3(-.064f,0,0),.009f,.90f,palette.ivory);
                }else{
                    Geometry.Cylinder("Wooden shaft",n.transform,new Vector3(0,.27f,0),.046f,.92f,palette.oak);
                    if(c.Class==RealmClass.Tank)Geometry.Ball("Rounded forged hammer head",n.transform,new Vector3(0,.73f,0),new Vector3(.53f,.25f,.30f),palette.steel);
                    else ImperialFrontier.Crystal(n.transform,new Vector3(0,.73f,0),.32f,palette);
                }
            }else{
                avatarWeapon=Geometry.MeshObject("Class sabre",bodyArm,new Vector3(0,-.57f,.05f),ImperialArt.Sabre(),palette.steel);avatarWeapon.transform.localRotation=Quaternion.Euler(90,0,0);
            }
            foreach(Transform child in weapon){child.gameObject.SetActive(false);}
            var view=Instantiate(avatarWeapon,weapon,false);view.name="Class view weapon";view.transform.localPosition=Vector3.zero;view.transform.localRotation=Quaternion.identity;view.SetActive(true);
            foreach(var r in view.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach(var r in fullRig.GetComponentsInChildren<Renderer>())r.shadowCastingMode=Tactical?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            RefillAir();
        }
        float gait,orbit;
        public DemoInteractable Target {get;private set;}
        public DemoEnemy NearEnemy {get;private set;}
        public bool Guarding => guard>0;
        public bool Dodging => dodge>0;
        float guard,dodge,attackCooldown;
        Vector3 dodgeDirection;
        Transform weapon;
        float speed,vertical,swing;
        int moveFinger=-1,lookFinger=-1,attackFinger=-1;
        Vector2 moveOrigin,moveVector;
        public Vector2 TouchJoystick=>moveVector;
        public static FirstPersonHero Create(DemoBootstrap game,DemoPalette palette)
        {
            var n=new GameObject("First person hero");
            var cc=n.AddComponent<CharacterController>();cc.height=1.80f;cc.radius=.33f;cc.center=new Vector3(0,.91f,0);
            cc.stepOffset=.35f;cc.slopeLimit=50;cc.skinWidth=.035f;
            var hero=n.AddComponent<FirstPersonHero>();hero.Body=cc;hero.Game=game;hero.palette=palette;
            var eyes=Geometry.Group("Hero's eyes",n.transform,new Vector3(0,1.58f,0));
            hero.Eyes=eyes.AddComponent<Camera>();hero.Eyes.nearClipPlane=.055f;hero.Eyes.farClipPlane=150;
            hero.Eyes.fieldOfView=73;hero.Eyes.tag="MainCamera";eyes.AddComponent<AudioListener>();
            hero.Eyes.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            // Small first-person sword, raised from the player's right hand.
            var weapon=Geometry.Group("View weapon",eyes.transform,new Vector3(.43f,-.41f,.76f));
            var hilt=Geometry.Cylinder("Wound grip",weapon.transform,new Vector3(0,.02f,0),.043f,.27f,palette.leather);
            Geometry.Box("Crossguard",weapon.transform,new Vector3(0,.165f,0),new Vector3(.27f,.05f,.06f),palette.brass);
            Geometry.MeshObject("Curved cavalry sabre",weapon.transform,Vector3.zero,ImperialArt.Sabre(),palette.steel);
            Geometry.Ball("Gloved sword hand",weapon.transform,new Vector3(0,.025f,-.015f),new Vector3(.15f,.20f,.17f),palette.leather);
            Geometry.Ball("Tailored cuff",weapon.transform,new Vector3(0,-.12f,-.02f),new Vector3(.19f,.16f,.19f),palette.uniformBlue);
            // Visible full-body hero in tactical mode; the same meshes cast
            // shadows only in the first-person camera to avoid clipping.
            var shadowRig=Geometry.Group("Hero's imperial avatar",n.transform,Vector3.zero).transform;
            hero.fullRig=shadowRig;
            ImperialArt.Coat(shadowRig,palette,false);ImperialArt.UniformDetails(shadowRig,palette,false);
            var head=Geometry.Scan("Character head",palette.headPrefab,shadowRig,new Vector3(0,1.51f,0),.36f,palette.skin);
            head.transform.localRotation=Quaternion.Euler(0,180,0);
            Geometry.Ball("Swept hair",shadowRig,new Vector3(0,1.81f,-.04f),new Vector3(.29f,.22f,.28f),palette.dark);
            foreach(int side in new[]{-1,1}){
                var leg=Geometry.Group("Hero leg pivot",shadowRig,new Vector3(side*.14f,.82f,0)).transform;
                Geometry.Ball("Tailored trousers",leg,new Vector3(0,-.33f,0),new Vector3(.22f,.69f,.25f),palette.uniformBlue);
                Geometry.Ball("Riding boot",leg,new Vector3(0,-.73f,.075f),new Vector3(.23f,.18f,.34f),palette.leather);
                var arm=Geometry.Group("Hero shoulder",shadowRig,new Vector3(side*.33f,1.39f,0)).transform;
                ImperialArt.Sleeve(arm,palette,false);Geometry.Ball("Gloved hand",arm,new Vector3(0,-.57f,0),new Vector3(.13f,.19f,.15f),palette.leather);
                if(side>0){
                    hero.bodyArm=arm;hero.bodyLegB=leg;
                    var blade=Geometry.MeshObject("Avatar sabre",arm,new Vector3(0,-.57f,.05f),ImperialArt.Sabre(),palette.steel);blade.transform.localRotation=Quaternion.Euler(90,0,0);hero.avatarWeapon=blade;
                }else hero.bodyLegA=leg;
            }
            hero.weapon=weapon.transform;hero.weapon.localRotation=Quaternion.Euler(12,0,-18);
            hero.TouchMode=Application.isMobilePlatform || (Application.platform==RuntimePlatform.WebGLPlayer&&Input.touchSupported);
            hero.SetTactical(hero.TouchMode&&PlayerPrefs.GetInt("seal_camera_mode",1)==1,false);
            return hero;
        }
        public void ToggleCamera()=>SetTactical(!Tactical,true);
        void SetTactical(bool value,bool persist)
        {
            Tactical=value;
            if(persist)PlayerPrefs.SetInt("seal_camera_mode",value?1:0);
            foreach(var r in fullRig.GetComponentsInChildren<Renderer>())r.shadowCastingMode=value?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            weapon.gameObject.SetActive(!value);
            Game.SceneWorld.SetTactical(value);
            ApplyCamera();
        }
        void ApplyCamera()
        {
            if(Tactical){
                var offset=Quaternion.Euler(0,orbit,0)*new Vector3(0,8.9f,-5.7f);
                Eyes.transform.position=transform.position+offset;
                Eyes.transform.rotation=Quaternion.LookRotation(transform.position+Vector3.up*.62f-Eyes.transform.position,Vector3.up);
                Eyes.fieldOfView=57;
            }else{
                Eyes.transform.localPosition=new Vector3(0,1.58f,0);
                Eyes.transform.localRotation=Quaternion.Euler(Pitch,0,0);
                Eyes.fieldOfView=73;
            }
        }
        public void Face(Vector3 target){var d=target-transform.position;d.y=0;if(d.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(d);}
        public void Teleport(Vector3 at,float yaw)
        {
            Body.enabled=false;transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));Body.enabled=true;
            vertical=0;speed=0;guard=dodge=0;Flying=Swimming=landing=false;RefillAir();Pitch=0;ClearInput();NearEnemy=null;ApplyCamera();Target=null;
        }
        void Update()
        {
            if(Game==null||Body==null||Eyes==null||Game.CreationOpen||Game.MainMenu!=null&&Game.MainMenu.InputBlocked||Time.unscaledTime<creationInputBlockUntil)return;
            TouchMode=TouchMode || Input.touchCount>0;
            attackCooldown=Mathf.Max(0,attackCooldown-Time.deltaTime);
            guard=Mathf.Max(0,guard-Time.deltaTime);dodge=Mathf.Max(0,dodge-Time.deltaTime);
            if(Input.GetKeyDown(KeyCode.Tab))Game.Hud.Dispatch(HudAction.Menu);
            if(Input.GetKeyDown(KeyCode.Escape))Cursor.lockState=CursorLockMode.None;
            bool mouseDown=!TouchMode&&Input.GetMouseButtonDown(0);
            bool alreadyLocked=Cursor.lockState==CursorLockMode.Locked;
            if(mouseDown&&!alreadyLocked&&!Game.Hud.MenuOpen&&Game.Hud.TouchHit(Input.mousePosition)==HudAction.None)Cursor.lockState=CursorLockMode.Locked;
            bool paused=Game.Hud.MenuOpen;
            Vector2 movement=paused?Vector2.zero:new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            Vector2 look=Vector2.zero; bool usePressed=!paused&&Input.GetKeyDown(KeyCode.E);
            if(!TouchMode&&!paused&&Cursor.lockState==CursorLockMode.Locked)look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2.15f;
            if(TouchMode)HandleTouch(ref movement,ref look,ref usePressed);
            if(!Game.Hud.MenuOpen){int rise=(ascendFinger>=0||Input.GetKey(KeyCode.PageUp)?1:0)-(descendFinger>=0||Input.GetKey(KeyCode.PageDown)?1:0);VerticalCommand(rise,Time.deltaTime*2.7f);}
            if(!Game.Hud.MenuOpen){
                if(mouseDown&&alreadyLocked)Attack(false);
                if(Input.GetKeyDown(KeyCode.Q))Attack(true);
                if(Input.GetKeyDown(KeyCode.R)||Input.GetMouseButtonDown(1))Guard();
                if(Input.GetKeyDown(KeyCode.Space))Dodge();
                if(Input.GetKeyDown(KeyCode.H))Game.Drink();
            }else{movement=Vector2.zero;look=Vector2.zero;usePressed=false;}
            if(Tactical)orbit+=look.x;
            else{transform.Rotate(0,look.x,0);Pitch=Mathf.Clamp(Pitch-look.y,-82,82);}

            movement=Vector2.ClampMagnitude(movement,1);
            Running=movement.sqrMagnitude>.01f && Stamina>3 && (Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)||(TouchMode&&movement.magnitude>.95f));
            float wanted=Running?6.0f:3.3f;
            if(Game.Progress.Character.Class==RealmClass.Tank)wanted*=.86f;
            if(Game.Progress.Character.Class==RealmClass.Duelist)wanted*=1.08f;
            if(Flying)wanted*=1.24f*Game.Progress.Crafting.WingLift(Game.Progress.Character.Origin,Game.Progress.Character.Wings);
            if(Game.InWater)wanted*=Game.Progress.Character.Origin==Kingdom.Water?.92f:.72f;
            if(Flying){
                var craft=Game.Progress.Crafting;var w=Game.Progress.Character.Wings;
                Stamina=Mathf.Max(0,Stamina-Time.deltaTime*(8f-.8f*(craft.WingGear(w)?.Upgrade??0)));
                flightWear+=Time.deltaTime;if(flightWear>15){flightWear=0;craft.WearWings(w);}
                if(Stamina<=0||craft.WingLift(Game.Progress.Character.Origin,w)<=0){Flying=false;vertical=0;Game.SetMessage("Крылья устали. Посадка.");}
            }else Stamina=Mathf.Clamp(Stamina+Time.deltaTime*(Running?-19f:13f),0,100);
            speed=Mathf.MoveTowards(speed,wanted*movement.magnitude,Time.deltaTime*14f);
            if(Body.isGrounded&&vertical<0)vertical=-1.8f;
            vertical=Mathf.Max(-30,vertical-18f*Time.deltaTime);
            if(!Game.CanFlyHere)Flying=false;
            if(Flying){vertical=Mathf.Clamp((flightHeight-transform.position.y)*3,-3,3);if(landing&&(transform.position.y<=FloorHeight()+.22f||Body.isGrounded&&vertical<=0)){Flying=false;landing=false;vertical=-1.8f;}}
            if(Game.InWater&&Swimming){vertical=Mathf.Clamp((swimHeight-transform.position.y)*2,-2.5f,2.5f);if(swimHeight<=.15f&&transform.position.y<.24f){Swimming=false;vertical=-1.8f;}}
            if(!Game.InWater)Swimming=false;
            if(wings)wings.Flying=Flying;
            Vector3 direction=Tactical?Quaternion.Euler(0,orbit,0)*new Vector3(movement.x,0,movement.y):transform.right*movement.x+transform.forward*movement.y;
            if(Tactical&&direction.sqrMagnitude>.01f&&!Dodging&&swing<=0)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),Time.deltaTime*650);
            var horizontal=direction.normalized*speed;
            Body.Move(((Dodging?dodgeDirection*7.5f:horizontal)+Vector3.up*vertical)*Time.deltaTime);
            if(transform.position.y<-9)Game.ResetLocation();
            if(Game.InWater&&transform.position.y<4.2f){
                Air=Mathf.Max(0,Air-Time.deltaTime);
                airWear+=Time.deltaTime;if(airWear>25){airWear=0;Game.Progress.Crafting.WearAirGear();Air=Mathf.Min(Air,MaxAir);}
                if(Air<=0){airTick+=Time.deltaTime;if(airTick>1){airTick=0;Game.Drown();}}
            }else RefillAir();
            swing=Mathf.Max(0,swing-Time.deltaTime);
            weapon.localRotation=Quaternion.Euler(Guarding?-26:12+Mathf.Sin((.35f-swing)/.35f*Mathf.PI)*(-72)*(swing>0?1:0),0,Guarding?38:-18);
            if(movement.sqrMagnitude>.01f&&Body.isGrounded)weapon.localPosition=new Vector3(.43f,-.41f+Mathf.Sin(Time.time*(Running?12:8))*.018f,.76f);
            else weapon.localPosition=new Vector3(.43f,-.41f,.76f);
            if(Tactical){
                gait+=Time.deltaTime*(Running?12:8);
                float stride=Mathf.Sin(gait)*Mathf.Clamp01(speed/3)*30;
                bodyLegA.localRotation=Quaternion.Euler(stride,0,0);bodyLegB.localRotation=Quaternion.Euler(-stride,0,0);
                bodyArm.localRotation=Quaternion.Euler(swing>0?-Mathf.Sin((.35f-swing)/.35f*Mathf.PI)*110:stride*.5f,0,-12);
            }
            ApplyCamera();
            UpdateTarget();NearEnemy=Game.FindEnemy(8f,false);
            if(usePressed)UseTarget();
            if(Input.GetKeyDown(KeyCode.F2))Game.CycleQuality();
        }
        void HandleTouch(ref Vector2 movement,ref Vector2 look,ref bool usePressed)
        {
            foreach(Touch touch in Input.touches)
            {
                Vector2 pos=touch.position;
                if(touch.phase==TouchPhase.Began)
                {
                    var action=Game.Hud.TouchHit(pos);
                    if(action!=HudAction.None){
                        if(action==HudAction.Ascend){ascendFinger=touch.fingerId;VerticalCommand(1,.22f);}
                        else if(action==HudAction.Descend){descendFinger=touch.fingerId;VerticalCommand(-1,.22f);}
                        else{Game.Hud.Dispatch(action);if(action==HudAction.Attack&&!Game.Hud.MenuOpen)attackFinger=touch.fingerId;}
                        continue;
                    }
                    if(Game.Hud.MenuOpen)continue;
                    if((Game.Hud.InJoystick(pos)||pos.x<Screen.width*.40f)&&moveFinger<0){moveFinger=touch.fingerId;moveOrigin=pos;moveVector=Vector2.zero;}
                    else if(lookFinger<0)lookFinger=touch.fingerId;
                }
                if(touch.fingerId==ascendFinger||touch.fingerId==descendFinger){if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled){if(touch.fingerId==ascendFinger)ascendFinger=-1;else descendFinger=-1;}continue;}
                if(touch.fingerId==attackFinger){if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)attackFinger=-1;continue;}
                if(touch.fingerId==moveFinger)
                {
                    moveVector=Vector2.ClampMagnitude((pos-moveOrigin)/Mathf.Max(36,Screen.height*.12f),1);
                    if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled){moveFinger=-1;moveVector=Vector2.zero;}
                }
                else if(touch.fingerId==lookFinger)
                {
                    if(touch.phase==TouchPhase.Moved)look+=touch.deltaPosition*.17f;
                    if(touch.phase==TouchPhase.Ended||touch.phase==TouchPhase.Canceled)lookFinger=-1;
                }
            }
            if(attackFinger>=0&&!Game.Hud.MenuOpen)Attack(false);
            movement+=moveVector;
        }
        void UpdateTarget()
        {
            Target=null;
            if(Tactical){
                float best=3.1f;
                foreach(var collider in Physics.OverlapSphere(AimOrigin,3.2f,~0,QueryTriggerInteraction.Collide)){
                    var item=collider.GetComponentInParent<DemoInteractable>();if(!item)continue;
                    float dist=Vector3.Distance(AimOrigin,collider.ClosestPoint(AimOrigin));
                    if(dist>best||!Game.ClearSight(AimOrigin,item.transform.position+Vector3.up*.8f,transform,item.transform))continue;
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
        public void UseTarget(){if(Target)Game.Interact(Target);}
        public void Attack(bool magic)
        {
            if(attackCooldown>0||Game.Progress.Defeated||Game.Hud.MenuOpen)return;
            float cost=Game.Progress.Character?.Class==RealmClass.Duelist?7:10;
            if(!magic&&Stamina<cost)return;
            if(magic&&!Game.Progress.SpendMana(12)){Game.SetMessage("Мало маны.");return;}
            if(!magic)Stamina=Mathf.Max(0,Stamina-cost);
            attackCooldown=RealmCombatRules.AttackCooldown(Game.Progress.Character.Agility,Game.Progress.Character.Class==RealmClass.Duelist,magic);swing=.35f;guard=0;
            Game.Attack(magic);
        }
        public void Guard(){if(Stamina>=8&&!Dodging){Stamina-=8;guard=1.5f;}}
        public void Dodge()
        {
            float cost=RealmCombatRules.DodgeCost(Game.Progress.Character.Agility);if(Stamina<cost||Dodging)return;
            Stamina-=cost;guard=0;dodge=RealmCombatRules.DodgeDuration(Game.Progress.Character.Agility);
            dodgeDirection=moveVector.sqrMagnitude>.04f?(Tactical?Quaternion.Euler(0,orbit,0)*new Vector3(moveVector.x,0,moveVector.y):transform.right*moveVector.x+transform.forward*moveVector.y).normalized:-transform.forward;
        }
        void OnDisable(){Cursor.lockState=CursorLockMode.None;ClearInput();}
        void OnApplicationFocus(bool focused){if(!focused)ClearInput();}
    }
}
