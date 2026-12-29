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
        public DemoInteractable Target {get;private set;}
        public DemoEnemy NearEnemy {get;private set;}
        public bool Guarding => guard>0;
        public bool Dodging => dodge>0;
        float guard,dodge,attackCooldown;
        Vector3 dodgeDirection;
        Transform weapon;
        float speed,vertical,swing;
        int moveFinger=-1,lookFinger=-1;
        Vector2 moveOrigin,moveVector;
        public Vector2 TouchJoystick=>moveVector;
        public static FirstPersonHero Create(DemoBootstrap game,DemoPalette palette)
        {
            var n=new GameObject("First person hero");
            var cc=n.AddComponent<CharacterController>();cc.height=1.80f;cc.radius=.33f;cc.center=new Vector3(0,.91f,0);
            cc.stepOffset=.35f;cc.slopeLimit=50;cc.skinWidth=.035f;
            var hero=n.AddComponent<FirstPersonHero>();hero.Body=cc;hero.Game=game;
            var eyes=Geometry.Group("Hero's eyes",n.transform,new Vector3(0,1.58f,0));
            hero.Eyes=eyes.AddComponent<Camera>();hero.Eyes.nearClipPlane=.055f;hero.Eyes.farClipPlane=150;
            hero.Eyes.fieldOfView=73;hero.Eyes.tag="MainCamera";eyes.AddComponent<AudioListener>();
            hero.Eyes.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            // Small first-person sword, raised from the player's right hand.
            var weapon=Geometry.Group("View weapon",eyes.transform,new Vector3(.43f,-.41f,.76f));
            var hilt=Geometry.Cylinder("Wound grip",weapon.transform,new Vector3(0,.02f,0),.043f,.27f,palette.leather);
            Geometry.Box("Crossguard",weapon.transform,new Vector3(0,.165f,0),new Vector3(.27f,.05f,.06f),palette.brass);
            // Actual blade profile; no billboard.
            var m=Geometry.Make("Forged blade",new System.Collections.Generic.List<Vector3>{
                new Vector3(-.052f,.18f,0),new Vector3(.052f,.18f,0),new Vector3(.043f,.70f,0),new Vector3(0,.84f,0),new Vector3(-.043f,.70f,0),
                new Vector3(0,.18f,.024f),new Vector3(0,.70f,.019f)},new System.Collections.Generic.List<Vector2>{
                Vector2.zero,Vector2.right,new Vector2(1,.8f),new Vector2(.5f,1),new Vector2(0,.8f),new Vector2(.5f,0),new Vector2(.5f,.8f)},
                new System.Collections.Generic.List<int>{0,4,6,0,6,5,5,6,2,5,2,1,4,3,6,6,3,2,0,1,2,0,2,4,4,2,3});
            Geometry.MeshObject("Blade",weapon.transform,Vector3.zero,m,palette.steel);
            // Full-body caster for first-person shadows; keep mesh out of the camera.
            var shadowRig=Geometry.Group("Hero's visible shadow",n.transform,Vector3.zero).transform;
            Geometry.Ball("Hero torso",shadowRig,new Vector3(0,1.15f,0),new Vector3(.49f,.65f,.35f),palette.cloth);
            Geometry.Ball("Hero head",shadowRig,new Vector3(0,1.68f,0),new Vector3(.26f,.34f,.27f),palette.leather);
            foreach(int side in new[]{-1,1}){
                Geometry.Ball("Hero leg",shadowRig,new Vector3(side*.14f,.45f,0),new Vector3(.21f,.80f,.25f),palette.leather);
                Geometry.Ball("Hero arm",shadowRig,new Vector3(side*.32f,1.12f,0),new Vector3(.16f,.67f,.18f),palette.leather);
            }
            foreach(var r in shadowRig.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            hero.weapon=weapon.transform;hero.weapon.localRotation=Quaternion.Euler(12,0,-18);
            hero.TouchMode=Application.isMobilePlatform || (Application.platform==RuntimePlatform.WebGLPlayer&&Input.touchSupported);
            return hero;
        }
        public void Teleport(Vector3 at,float yaw)
        {
            Body.enabled=false;transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));Body.enabled=true;
            vertical=0;speed=0;guard=dodge=0;Pitch=0;moveFinger=lookFinger=-1;moveVector=Vector2.zero;NearEnemy=null;Eyes.transform.localRotation=Quaternion.identity;Target=null;
        }
        void Update()
        {
            if(Game==null||Body==null||Eyes==null)return;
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
            if(!Game.Hud.MenuOpen){
                if(mouseDown&&alreadyLocked)Attack(false);
                if(Input.GetKeyDown(KeyCode.Q))Attack(true);
                if(Input.GetKeyDown(KeyCode.R)||Input.GetMouseButtonDown(1))Guard();
                if(Input.GetKeyDown(KeyCode.Space))Dodge();
                if(Input.GetKeyDown(KeyCode.H))Game.Drink();
            }else{movement=Vector2.zero;look=Vector2.zero;usePressed=false;}
            transform.Rotate(0,look.x,0);
            Pitch=Mathf.Clamp(Pitch-look.y,-82,82);Eyes.transform.localRotation=Quaternion.Euler(Pitch,0,0);
            movement=Vector2.ClampMagnitude(movement,1);
            Running=movement.sqrMagnitude>.01f && Stamina>3 && (Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)||(TouchMode&&movement.magnitude>.95f));
            float wanted=Running?6.0f:3.3f;
            Stamina=Mathf.Clamp(Stamina+Time.deltaTime*(Running?-19f:13f),0,100);
            speed=Mathf.MoveTowards(speed,wanted*movement.magnitude,Time.deltaTime*14f);
            if(Body.isGrounded&&vertical<0)vertical=-1.8f;
            vertical=Mathf.Max(-30,vertical-18f*Time.deltaTime);
            var horizontal=(transform.right*movement.x+transform.forward*movement.y).normalized*speed;
            Body.Move(((Dodging?dodgeDirection*7.5f:horizontal)+Vector3.up*vertical)*Time.deltaTime);
            if(transform.position.y<-9)Game.ResetLocation();
            swing=Mathf.Max(0,swing-Time.deltaTime);
            weapon.localRotation=Quaternion.Euler(Guarding?-26:12+Mathf.Sin((.35f-swing)/.35f*Mathf.PI)*(-72)*(swing>0?1:0),0,Guarding?38:-18);
            if(movement.sqrMagnitude>.01f&&Body.isGrounded)weapon.localPosition=new Vector3(.43f,-.41f+Mathf.Sin(Time.time*(Running?12:8))*.018f,.76f);
            else weapon.localPosition=new Vector3(.43f,-.41f,.76f);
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
                    if(action!=HudAction.None){Game.Hud.Dispatch(action);continue;}
                    if(Game.Hud.MenuOpen)continue;
                    if((Game.Hud.InJoystick(pos)||pos.x<Screen.width*.40f)&&moveFinger<0){moveFinger=touch.fingerId;moveOrigin=pos;moveVector=Vector2.zero;}
                    else if(lookFinger<0)lookFinger=touch.fingerId;
                }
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
            movement+=moveVector;
        }
        void UpdateTarget()
        {
            Target=null;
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
            if(!magic&&Stamina<10)return;
            if(magic&&!Game.Progress.SpendMana(12)){Game.SetMessage("Мало маны.");return;}
            if(!magic)Stamina=Mathf.Max(0,Stamina-10);
            attackCooldown=magic?.8f:.48f;swing=.35f;guard=0;
            Game.Attack(magic);
        }
        public void Guard(){if(Stamina>=8&&!Dodging){Stamina-=8;guard=1.5f;}}
        public void Dodge()
        {
            if(Stamina<20||Dodging)return;
            Stamina-=20;guard=0;dodge=.27f;
            dodgeDirection=moveVector.sqrMagnitude>.04f?(transform.right*moveVector.x+transform.forward*moveVector.y).normalized:-transform.forward;
        }
        void OnDisable(){Cursor.lockState=CursorLockMode.None;}
    }
}
