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
        Transform weapon;
        float speed,vertical,swing;
        int moveFinger=-1,lookFinger=-1;
        Vector2 moveOrigin,moveVector;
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
            hero.weapon=weapon.transform;hero.weapon.localRotation=Quaternion.Euler(12,0,-18);
            hero.TouchMode=Application.isMobilePlatform || (Application.platform==RuntimePlatform.WebGLPlayer&&Input.touchSupported);
            return hero;
        }
        public void Teleport(Vector3 at,float yaw)
        {
            Body.enabled=false;transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));Body.enabled=true;
            vertical=0;speed=0;Pitch=0;Eyes.transform.localRotation=Quaternion.identity;Target=null;
        }
        void Update()
        {
            if(Game==null||Body==null||Eyes==null)return;
            TouchMode=TouchMode || Input.touchCount>0;
            if(Input.GetKeyDown(KeyCode.Escape))Cursor.lockState=CursorLockMode.None;
            if(!TouchMode && Input.GetMouseButtonDown(0) && Cursor.lockState!=CursorLockMode.Locked)Cursor.lockState=CursorLockMode.Locked;
            Vector2 movement=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            Vector2 look=Vector2.zero; bool usePressed=Input.GetKeyDown(KeyCode.E);
            if(!TouchMode&&Cursor.lockState==CursorLockMode.Locked)look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2.15f;
            if(TouchMode)HandleTouch(ref movement,ref look,ref usePressed);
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
            Body.Move((horizontal+Vector3.up*vertical)*Time.deltaTime);
            if(transform.position.y<-9)Game.ResetLocation();
            if(Input.GetMouseButtonDown(0)&&Cursor.lockState==CursorLockMode.Locked&&!TouchMode)swing=.35f;
            swing=Mathf.Max(0,swing-Time.deltaTime);
            weapon.localRotation=Quaternion.Euler(12+Mathf.Sin((.35f-swing)/.35f*Mathf.PI)*(-38)*(swing>0?1:0),0,-18);
            if(movement.sqrMagnitude>.01f&&Body.isGrounded)weapon.localPosition=new Vector3(.43f,-.41f+Mathf.Sin(Time.time*(Running?12:8))*.018f,.76f);
            else weapon.localPosition=new Vector3(.43f,-.41f,.76f);
            UpdateTarget();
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
                    if(pos.x>Screen.width*.75f&&pos.y<Screen.height*.25f){usePressed=true;continue;}
                    if(pos.x<Screen.width*.40f&&moveFinger<0){moveFinger=touch.fingerId;moveOrigin=pos;moveVector=Vector2.zero;}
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
        void OnDisable(){Cursor.lockState=CursorLockMode.None;}
    }
}
