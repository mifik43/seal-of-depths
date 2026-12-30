using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;

namespace SealUnity
{
    /// Original weighted cursed guardians. Visual layer only: no controller,
    /// hitbox, HP, loot, inventory, saves or attack timing modifications.
    public static class RealmMonsterArt
    {
        static readonly string[] Sides={"l","r"};
        static readonly string[] TailNames={"tail_base","tail_mid","tail_tip"};
        static readonly string[] Names={"pelvis","spine","neck","head","jaw","l_arm","l_fore","l_hand","r_arm","r_fore","r_hand","l_hip","l_shin","l_foot","r_hip","r_shin","r_foot"};
        static readonly Dictionary<string,Material> Mats=new Dictionary<string,Material>();
        public static bool Recognized(string name)=>name=="sentinel"||name=="moon"||name=="ember"||name=="tide";
        public static string Kind(bool boss,bool amber,Kingdom? realm,string requested)
        {
            if(Recognized(requested))return requested;
            if(amber||realm==Kingdom.Underground)return "ember";
            if(realm==Kingdom.Water)return "tide";
            return boss?"moon":"sentinel";
        }
        static Material Palette(DemoPalette p,string style,string slot)
        {
            string role="Shell";foreach(string r in new[]{"Edge","Joint","Horn","Core","Gold"})if(slot.Contains("Guardian_"+r)){role=r;break;}
            string id=p.GetInstanceID()+":"+style+":"+role;
            if(Mats.TryGetValue(id,out var m)&&m)return m;
            // Actual existing PBR rock/slate normal, occlusion and roughness
            // textures, shared material variants, not a flat tint on cubes.
            Material basis=role=="Core"?p.glow:role=="Gold"?p.brass:role=="Edge"?p.slate:role=="Horn"?p.rockScan:role=="Joint"?p.leather:p.rockScan;
            Color shell=style=="ember"?new Color(.42f,.27f,.20f):style=="tide"?new Color(.28f,.61f,.56f):style=="moon"?new Color(.46f,.58f,.76f):new Color(.50f,.60f,.62f);
            Color accent=style=="ember"?new Color(.9f,.56f,.27f):style=="tide"?new Color(.46f,.89f,.76f):new Color(.78f,.86f,.91f);
            Color core=style=="ember"?new Color(1f,.30f,.045f):style=="tide"?new Color(.10f,1f,.73f):new Color(.12f,.64f,1f);
            m=new Material(basis){name="Sculpted "+style+" "+role,enableInstancing=true};
            if(role=="Core"){
                m.SetColor("_BaseColor",core);m.SetColor("_EmissionColor",core*2.15f);m.EnableKeyword("_EMISSION");
            }else if(role!="Gold"){
                Color tint=role=="Joint"?shell*.31f:role=="Shell"?shell:accent;tint.a=1;m.SetColor("_BaseColor",tint);
                m.SetFloat("_Smoothness",role=="Edge"?.44f:role=="Horn"?.28f:style=="tide"&&role=="Joint"?.39f:.19f);
                if(role=="Edge")m.SetFloat("_Metallic",style=="tide"?.27f:.48f);
                m.SetTextureScale("_BaseMap",new Vector2(3,3));
                // URP base transform is shared by the aligned normal/ORM maps.
            }
            Mats[id]=m;return m;
        }
        public static Rig Build(Transform parent,DemoPalette palette,string style)
        {
            if(!Recognized(style))return null;
            var prefab=Resources.Load<GameObject>("Models/guardian_"+style);
            if(!prefab)return null;
            var pivot=Geometry.Group("Mythic guardian "+style,parent,Vector3.zero);
            var visual=UnityEngine.Object.Instantiate(prefab,pivot.transform,false);
            visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;visual.transform.localScale=Vector3.one;
            foreach(var a in visual.GetComponentsInChildren<Animator>(true))a.enabled=false;
            foreach(var c in visual.GetComponentsInChildren<Collider>(true))c.enabled=false;
            var skins=visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(skins.Length!=1||!skins[0].sharedMesh)return Invalid(pivot,style);
            var skin=skins[0];var bones=new Dictionary<string,Transform>(StringComparer.Ordinal);
            foreach(var b in skin.bones){if(!b||bones.ContainsKey(b.name))return Invalid(pivot,style);bones.Add(b.name,b);}
            foreach(string k in Names)if(!bones.ContainsKey(k))return Invalid(pivot,style);
            // Correct imported facing from skeleton's forward neck lean, rather
            // than assuming FBX pre/post rotations or importer handedness.
            Vector3 forward=pivot.transform.InverseTransformDirection(bones["jaw"].position-bones["pelvis"].position);forward.y=0;
            if(forward.sqrMagnitude<.000001f)return Invalid(pivot,style);
            visual.transform.localRotation=Quaternion.Euler(0,-Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg,0);
            // Normalize to existing 1.8m visual body and preserve pre-existing
            // boss scaling on parent; keep collision gameplay dimensions.
            Bounds box=LocalBounds(pivot.transform,skin);
            if(box.size.y<.001f||float.IsNaN(box.size.y))return Invalid(pivot,style);
            visual.transform.localScale=Vector3.one*(1.85f/box.size.y);
            box=LocalBounds(pivot.transform,skin);
            Vector3 pelvis=pivot.transform.InverseTransformPoint(bones["pelvis"].position);
            visual.transform.localPosition+=new Vector3(-pelvis.x,-box.min.y,-pelvis.z);
            var mats=skin.sharedMaterials;
            for(int i=0;i<mats.Length;i++)mats[i]=Palette(palette,style,mats[i]?mats[i].name:"Guardian_Shell");
            skin.sharedMaterials=mats;skin.shadowCastingMode=ShadowCastingMode.On;skin.receiveShadows=true;
            skin.quality=SkinQuality.Bone2;skin.updateWhenOffscreen=false;skin.skinnedMotionVectors=false;
            box=skin.localBounds;box.Expand(box.size*.42f);skin.localBounds=box;
            return new Rig(pivot.transform,bones,style);
        }
        static Bounds LocalBounds(Transform root,SkinnedMeshRenderer skin)
        {
            Bounds b=skin.localBounds;var lo=b.min;var hi=b.max;
            var first=root.InverseTransformPoint(skin.transform.TransformPoint(lo));var result=new Bounds(first,Vector3.zero);
            for(int i=1;i<8;i++)result.Encapsulate(root.InverseTransformPoint(skin.transform.TransformPoint(new Vector3((i&1)==0?lo.x:hi.x,(i&2)==0?lo.y:hi.y,(i&4)==0?lo.z:hi.z))));
            return result;
        }
        static Rig Invalid(GameObject root,string style)
        {
            Debug.LogWarning("Invalid skinned guardian "+style+"; using existing avatar fallback.");root.SetActive(false);
            if(Application.isPlaying)UnityEngine.Object.Destroy(root);else UnityEngine.Object.DestroyImmediate(root);return null;
        }
        sealed class Joint
        {
            readonly Transform node;readonly Quaternion rest;readonly Vector3 position,pitch,yaw,roll;
            internal Joint(Transform n,Transform root){node=n;rest=n.localRotation;position=n.localPosition;pitch=n.InverseTransformDirection(root.right);yaw=n.InverseTransformDirection(root.up);roll=n.InverseTransformDirection(root.forward);}
            internal void Move(float a,float b=0,float c=0){node.localRotation=rest*Quaternion.AngleAxis(b,yaw)*Quaternion.AngleAxis(a,pitch)*Quaternion.AngleAxis(c,roll);}
            internal void Bob(Transform root,float y){node.localPosition=position+node.parent.InverseTransformVector(root.TransformVector(Vector3.up*y));}
        }
        public sealed class Rig
        {
            readonly Transform root;readonly string style;readonly Dictionary<string,Joint> joints=new Dictionary<string,Joint>();
            public bool HasArticulatedTail{get;}
            internal Rig(Transform root,Dictionary<string,Transform> nodes,string style){
                this.root=root;this.style=style;foreach(string name in Names)joints.Add(name,new Joint(nodes[name],root));
                // Legacy source checkouts may still have the old 17-bone Tide
                // FBX. Keep that valid fallback while native CI requires all
                // three exact new tail nodes in the current generated model.
                HasArticulatedTail=style=="tide";
                if(HasArticulatedTail)foreach(string name in TailNames)if(!nodes.ContainsKey(name)){HasArticulatedTail=false;break;}
                if(HasArticulatedTail)foreach(string name in TailNames)joints.Add(name,new Joint(nodes[name],root));
            }
            public void Pose(float time,float stridePhase,float walk,float strikePose,bool winding,bool aggro)
            {
                PoseLiving(time,stridePhase,walk,strikePose,new RealmMotion.Combat(winding?1:0,0,0,aggro?1:0));
            }
            public void PoseLiving(float time,float stridePhase,float walk,float strikePose,RealmMotion.Combat c)
            {
                if(!root)return;
                float g=Mathf.Sin(stridePhase),g2=Mathf.Cos(stridePhase),w=Mathf.Clamp01(walk);
                float idle=1-w,breath=Mathf.Sin(time*(style=="ember"?1.15f:2.05f)),alert=c.Alert;
                float tension=Mathf.Max(c.Anticipate,c.Strike),hit=c.Recoil;
                float wind=c.Anticipate,release=c.Strike;
                bool ember=style=="ember",moon=style=="moon",tide=style=="tide";
                joints["pelvis"].Bob(root,.009f*breath*idle+.025f*w*Mathf.Abs(g2)-.038f*c.Anticipate-.026f*c.Strike);
                joints["pelvis"].Move(0,g*w*4+(ember?12:moon?8:4)*wind-(ember?18:moon?12:6)*release,g*w*2+hit*4);
                joints["spine"].Move(-3-alert*6-8*c.Anticipate+13*c.Strike-16*hit,-g*w*7+(style=="ember"?17:10)*c.Anticipate+hit*9,breath*.8f*idle);
                joints["neck"].Move(5*alert+8*c.Anticipate-12*c.Strike-7*hit,Mathf.Sin(time*.58f+2.2f)*15*(1-alert)*(1-tension));
                joints["head"].Move(4+breath*2+9*c.Anticipate-12*c.Strike-8*hit,(style=="tide"?10:4)*Mathf.Sin(time*.57f)*(1-alert),hit*7);
                joints["jaw"].Move(-2-5*alert-8*Mathf.Max(0,breath)*idle-29*c.Anticipate-19*c.Strike);
                if(HasArticulatedTail){
                    var tail=RealmTideTailMotion.Evaluate(time,stridePhase,w,c.Anticipate,c.Strike,c.Recoil,alert);
                    joints["tail_base"].Move(tail.Base.Pitch,tail.Base.Yaw,tail.Base.Roll);
                    joints["tail_mid"].Move(tail.Middle.Pitch,tail.Middle.Yaw,tail.Middle.Roll);
                    joints["tail_tip"].Move(tail.Tip.Pitch,tail.Tip.Yaw,tail.Tip.Roll);
                }
                foreach(string side in Sides){
                    float s=side=="l"?-1:1,phase=s*g*w;
                    joints[side+"_hip"].Move(phase*27-alert*3-7*c.Anticipate,0,s*(2+alert*3));
                    joints[side+"_shin"].Move(Mathf.Max(0,-phase)*41+9*c.Anticipate+6*c.Strike);
                    joints[side+"_foot"].Move(-phase*13-Mathf.Max(0,-phase)*13-3*c.Anticipate);
                    bool right=side=="r";
                    // Each silhouette telegraphs a different preparation and
                    // physical follow-through: heavy right fist, antler
                    // sweeping arms, reaching tide claws, sentinel chop.
                    float raise=ember?(right?125:36):moon?82:tide?65:right?95:38;
                    float cut=ember?(right?71:22):moon?48:tide?51:right?62:20;
                    float sweep=(moon?38:tide?24:ember?19:14);
                    float arm=-phase*20-(alert*8+4)-raise*wind+cut*release;
                    joints[side+"_arm"].Move(arm+hit*20,s*(sweep*wind-sweep*.8f*release+hit*8),s*(9+14*tension+5*alert));
                    joints[side+"_fore"].Move(-13-(ember&&right?56:39)*wind+12*release-8*Mathf.Abs(phase)-15*hit);
                    joints[side+"_hand"].Move(12*c.Strike-7*c.Anticipate,s*tension*9,0);
                }
            }

        }
    }
}
