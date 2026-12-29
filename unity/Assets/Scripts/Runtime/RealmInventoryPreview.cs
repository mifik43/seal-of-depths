using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace SealUnity
{
    /// A completely isolated paper-doll scene. Never clones the gameplay
    /// controller or mutates its materials, transform, camera, or inventory.
    public sealed class RealmInventoryPreview : IDisposable
    {
        const int Layer=30;
        static readonly Vector3 Studio=new Vector3(0,-10000,0);
        GameObject root,model;
        Camera view;
        RealmVisualAvatar avatar;
        RenderTexture target;
        DemoPalette palette;
        RealmCharacter character;
        string signature;
        float turn=-18,shown=-18;
        readonly List<Material> temporaryMaterials=new List<Material>();
        readonly List<Mesh> temporaryMeshes=new List<Mesh>();
        public RenderTexture Texture=>target;
        public int BuildSerial{get;private set;}
        public string WeaponShown{get;private set;}
        public string ArmorShown{get;private set;}
        public WingKind WingsShown{get;private set;}
        public Mesh BodyMesh=>avatar?avatar.BodyRenderer.sharedMesh:null;
        public int ModelRenderers=>model?model.GetComponentsInChildren<Renderer>(true).Length:0;
        public bool IsAllocated=>root&&view&&target;
        public void Rotate(float degrees){turn=Mathf.Clamp(turn+degrees,-180,180);}
        static void Delete(UnityEngine.Object o){if(!o)return;if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);}
        static void LayerAll(Transform tr){foreach(var node in tr.GetComponentsInChildren<Transform>(true))node.gameObject.layer=Layer;}
        void Init(DemoPalette p)
        {
            palette=p;root=new GameObject("Inventory preview only");root.transform.position=Studio;root.layer=Layer;
            var cam=Geometry.Group("Inventory studio camera",root.transform,new Vector3(0,1.0f,4.0f));
            view=cam.AddComponent<Camera>();view.cullingMask=1<<Layer;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.065f,.105f,.165f,1);
            view.nearClipPlane=.1f;view.farClipPlane=8;view.orthographic=true;view.orthographicSize=1.12f;view.allowHDR=false;view.allowMSAA=false;view.depth=-100;
            view.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            cam.transform.localRotation=Quaternion.LookRotation(new Vector3(0,-.045f,-1),Vector3.up);
            target=new RenderTexture(320,384,16,RenderTextureFormat.ARGB32){name="Inventory paper doll 320x384",antiAliasing=1,useMipMap=false,autoGenerateMips=false,filterMode=FilterMode.Bilinear};
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)target.Create();view.targetTexture=target;view.enabled=SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null;
            LightAt("Paper doll key",new Vector3(2,2.9f,2.5f),new Color(1,.86f,.70f),4.5f);
            LightAt("Paper doll fill",new Vector3(-2,1.3f,2.3f),new Color(.60f,.76f,1),3.7f);
            LightAt("Paper doll rim",new Vector3(0,2.2f,-1.7f),new Color(.75f,.91f,1),3.2f);
            LayerAll(root.transform);
        }
        void LightAt(string label,Vector3 position,Color color,float intensity)
        {var o=Geometry.Group(label,root.transform,position);var l=o.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=7;l.shadows=LightShadows.None;l.cullingMask=1<<Layer;}
        Material Tint(Material source,Color color,float smooth=-1)
        {var m=new Material(source);m.SetColor("_BaseColor",color);if(smooth>=0)m.SetFloat("_Smoothness",smooth);temporaryMaterials.Add(m);return m;}
        static RealmVisualAvatar.Style Style(RealmClass c)=>c==RealmClass.Tank?RealmVisualAvatar.Style.Veteran:c==RealmClass.Mage||c==RealmClass.Healer||c==RealmClass.Shaman?RealmVisualAvatar.Style.Scholar:RealmVisualAvatar.Style.Adventurer;
        static bool Cuirass(string armor)=>armor=="leather_armor"||armor=="reinforced_armor"||armor=="wooden_armor"||armor=="iron_armor";
        static string GearStamp(CraftGearView gear)=>gear==null?"-":((int)gear.Quality)+":"+gear.Upgrade+":"+gear.Durability+":"+(int)gear.Element;
        public void Sync(DemoProgress p,DemoPalette pal)
        {
            if(p==null||p.Character==null||!pal){Dispose();return;}
            if(!IsAllocated)Init(pal);
            else if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null&&!target.IsCreated())target.Create();
            var c=p.Character;var weapon=p.Crafting.Gear(p.EquippedWeapon,p.Inventory);var armor=p.Crafting.Gear(p.EquippedArmor,p.Inventory);
            string stamp=(int)c.Class+":"+(int)c.Origin+":"+(int)c.Wings+":"+p.EquippedWeapon+":"+p.EquippedArmor+":"+GearStamp(weapon)+":"+GearStamp(armor);
            if(model&&character==c&&signature==stamp)return;
            ClearModel();character=c;signature=stamp;BuildSerial++;
            WeaponShown=p.EquippedWeapon;ArmorShown=p.EquippedArmor;WingsShown=c.Wings;
            model=Geometry.Group("Independent dressed hero",root.transform,Vector3.zero);
            var style=Style(c.Class);avatar=RealmVisualAvatar.Build(model.transform,pal,c.Class==RealmClass.Tank||Cuirass(ArmorShown),style);
            // Exactly the same actual class portrait and rig as the hero,
            // but these sharedMaterials array substitutions are preview-local.
            DressArmor(ArmorShown);
            string key=WeaponShown=="staff"?"staff":WeaponShown=="sword"||WeaponShown=="steel_sword"?"saber":RealmForgeArt.Key(c.Class);
            var held=RealmForgeArt.Build(key,avatar.RightHand,new Vector3(0,0,.03f),pal,.86f,Quaternion.Euler(0,0,key=="bow"?0:-15));
            if(WeaponShown=="steel_sword"||weapon!=null&&(weapon.Upgrade>0||weapon.Element!=CraftElement.None)){
                var bright=Tint(pal.steel,WeaponShown=="steel_sword"?new Color(.80f,.88f,.95f):new Color(.64f,.78f,.87f),.86f);
                foreach(var renderer in held.GetComponentsInChildren<Renderer>()){
                    var mats=renderer.sharedMaterials;for(int i=0;i<mats.Length;i++)if(mats[i]==pal.steel)mats[i]=bright;renderer.sharedMaterials=mats;
                }
            }
            if(WeaponShown=="ring"||WeaponShown=="pearl_ring")Ring(WeaponShown=="pearl_ring");
            if(c.Wings!=WingKind.None){var wings=RealmWings.Create(model.transform,pal,c.Wings==WingKind.Heavy);wings.Flying=false;
                if(c.Wings==WingKind.Royal)foreach(var rr in wings.GetComponentsInChildren<Renderer>()){
                    var m=rr.sharedMaterials;for(int i=0;i<m.Length;i++)if(m[i]==pal.pale)m[i]=pal.imperialGold;rr.sharedMaterials=m;}
            }
            // No physics or shadows from the preview, no world camera change.
            foreach(var r in model.GetComponentsInChildren<Renderer>(true)){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
            foreach(var hit in model.GetComponentsInChildren<Collider>(true))hit.enabled=false;
            LayerAll(model.transform);view.orthographicSize=c.Wings==WingKind.None?1.12f:1.55f;model.transform.localRotation=Quaternion.Euler(0,shown,0);
        }
        void DressArmor(string item)
        {
            if(string.IsNullOrEmpty(item))return;
            var m=avatar.BodyRenderer.sharedMaterials;
            switch(item){
                case "leather_armor":m[4]=palette.leather;m[0]=Tint(palette.uniformBlue,new Color(.35f,.22f,.13f));break;
                case "reinforced_armor":m[4]=Tint(palette.steel,new Color(.50f,.47f,.36f),.52f);m[0]=palette.leather;break;
                case "wooden_armor":m[4]=palette.oak;m[0]=Tint(palette.uniformBlue,new Color(.42f,.34f,.19f));break;
                case "iron_armor":m[4]=Tint(palette.steel,new Color(.56f,.67f,.75f),.7f);m[0]=palette.uniformBlue;break;
                case "linen_clothing":m[0]=Tint(palette.uniformBlue,new Color(.74f,.68f,.53f));m[7]=palette.pale;break;
                case "boots":m[2]=Tint(palette.leather,new Color(.18f,.095f,.052f),.53f);foreach(var leg in new[]{avatar.LeftLeg,avatar.RightLeg}){
                        Mesh cuff=Geometry.Lathe("Riding boot cuff",new[]{new Vector2(.066f,0),new Vector2(.084f,.018f),new Vector2(.078f,.080f),new Vector2(.068f,.094f)},16);temporaryMeshes.Add(cuff);
                        var shin=leg.GetChild(0);Geometry.MeshObject("Equipped boot cuff",shin,new Vector3(0,-.19f,0),cuff,palette.leather);
                    }break;
                case "shield":RealmForgeArt.Build("shield",avatar.LeftHand,new Vector3(-.035f,.09f,.09f),palette,.87f);break;
                case "scale_cape":Cape(false);m[7]=palette.roofTeal;break;
                case "wing_lining":Cape(true);m[7]=palette.imperialGold;break;
            }
            avatar.BodyRenderer.sharedMaterials=m;
        }
        void Cape(bool shortLining)
        {
            var verts=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();int rows=8,cols=12;
            for(int y=0;y<=rows;y++)for(int x=0;x<=cols;x++){
                float t=y/(float)rows,u=x/(float)cols*2-1,w=Mathf.Lerp(.20f,shortLining?.28f:.35f,t);
                verts.Add(new Vector3(u*w,1.37f-t*(shortLining?.44f:.83f),-.125f-.07f*t+.032f*Mathf.Cos(u*7.5f+t*4)*t));uv.Add(new Vector2((u+1)*.5f,t));
            }
            for(int y=0;y<rows;y++)for(int x=0;x<cols;x++){int a=y*(cols+1)+x,b=a+1,c=a+cols+1,d=c+1;tri.Add(a);tri.Add(c);tri.Add(b);tri.Add(b);tri.Add(c);tri.Add(d);}
            var mesh=Geometry.Make(shortLining?"Woven wing lining":"Scalloped scale cloak",verts,uv,tri);temporaryMeshes.Add(mesh);
            var mat=Tint(shortLining?palette.uniformBlue:palette.roofTeal,shortLining?new Color(.73f,.57f,.24f):new Color(.24f,.62f,.60f));mat.SetFloat("_Cull",0);
            Geometry.MeshObject(shortLining?"Equipped wing lining":"Equipped scale mantle",model.transform,Vector3.zero,mesh,mat);
        }
        void Ring(bool pearl)
        {
            // Real band and cabochon, mounted to the actual right wrist.
            Mesh band=Geometry.Lathe("Jeweler band",new[]{new Vector2(.023f,0),new Vector2(.035f,0),new Vector2(.036f,.009f),new Vector2(.023f,.009f)},18);temporaryMeshes.Add(band);
            Geometry.MeshObject("Equipped ring",avatar.RightHand,new Vector3(.012f,-.076f,.012f),band,palette.imperialGold);
            Geometry.Ball("Ring setting",avatar.RightHand,new Vector3(.012f,-.072f,.042f),new Vector3(.025f,.019f,.021f),pearl?palette.ivory:palette.glow);
        }
        public void Tick(float dt)
        {if(!IsAllocated||!model||!avatar)return;shown=Mathf.LerpAngle(shown,turn,1-Mathf.Exp(-Mathf.Max(0,dt)*9));model.transform.localRotation=Quaternion.Euler(0,shown,0);avatar.PoseResident(Time.unscaledTime,87,0,0,RealmMotion.Activity.Idle,0);}
        void ClearModel()
        {
            if(model){model.SetActive(false);Delete(model);}model=null;avatar=null;
            foreach(var obj in temporaryMaterials)Delete(obj);temporaryMaterials.Clear();foreach(var mesh in temporaryMeshes)Delete(mesh);temporaryMeshes.Clear();
        }
        public void Dispose()
        {
            ClearModel();if(view){view.enabled=false;view.targetTexture=null;}view=null;
            if(target){if(target.IsCreated())target.Release();Delete(target);}target=null;if(root){root.SetActive(false);Delete(root);}root=null;
            character=null;signature=null;WeaponShown=ArmorShown=null;WingsShown=WingKind.None;
        }
    }
}
