using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    /// <summary>
    /// The project's own CC0-derived, continuously skinned fauna, imported as
    /// native Unity FBX. This visual layer never chooses targets, changes HP,
    /// creates colliders, grants loot or moves the enemy's gameplay transform.
    /// Its caller supplies the real movement/attack phase from the controller.
    /// </summary>
    public static class RealmFaunaArt
    {
        static readonly string[] Common = { "body", "neck", "head", "tail", "tail_tip" };
        static readonly string[] LegPrefixes = { "front_left", "front_right", "rear_left", "rear_right" };
        static readonly string[] DragonBones =
        {
            "tail_end", "wing_left", "wing_left_tip", "arm_left", "leg_left",
            "wing_right", "wing_right_tip", "arm_right", "leg_right"
        };

        public static float DefaultHeight(string species)
        {
            switch(species)
            {
                case "wolf": return 1.15f;
                case "ram": return 1.20f;
                case "dragon": return 2.45f;
                default: return 0f;
            }
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        /// <summary>
        /// Build under a controller's visual pivot, with feet at local Y=0
        /// and the head pointing along Unity +Z. Pass the palette's FBX prefab
        /// and shared URP PBR material. Returns null for a missing/malformed
        /// import, so the caller may fall back to its existing visual.
        ///
        /// The FBX must import as Generic, unoptimized hierarchy, no animation
        /// clips, no generated colliders. Never use Animator to overwrite the
        /// bone transforms after constructing this runtime pose driver.
        /// </summary>
        public static Rig Build(Transform parent, string species, GameObject prefab,
            Material material, float targetHeight = 0f)
        {
            float normal = DefaultHeight(species);
            if(!parent || !prefab || !material || normal <= 0f) return null;
            if(!Finite(targetHeight) || targetHeight <= 0f) targetHeight = normal;
            targetHeight = Mathf.Clamp(targetHeight, .25f, 6f);

            var root = new GameObject("Continuous " + species + " skin");
            root.transform.SetParent(parent, false);
            var visual = UnityEngine.Object.Instantiate(prefab, root.transform, false);
            visual.name = "CC0 skinned fauna";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            foreach(var animator in visual.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            foreach(var collider in visual.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            var renderers = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(renderers.Length != 1 || !renderers[0].sharedMesh || renderers[0].bones.Length < Common.Length)
                return Invalid(root, species, "missing continuous skinned renderer");

            var all = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach(var bone in renderers[0].bones)
            {
                if(!bone || all.ContainsKey(bone.name))
                    return Invalid(root, species, "ambiguous or missing imported bone");
                all.Add(bone.name, bone);
            }
            foreach(string name in Common)
                if(!all.ContainsKey(name)) return Invalid(root, species, "missing " + name);
            if(species == "dragon")
            {
                foreach(string name in DragonBones)
                    if(!all.ContainsKey(name)) return Invalid(root, species, "missing " + name);
            }
            else
            {
                foreach(string prefix in LegPrefixes)
                    foreach(string part in new[] {"upper", "lower", "foot"})
                        if(!all.ContainsKey(prefix + "_" + part))
                            return Invalid(root, species, "missing " + prefix + "_" + part);
            }

            // Source Godot models face -Z. FBX import handedness and bone roll
            // can vary: infer the real facing direction from imported head
            // and body bones instead of hard-coding a Blender axis correction.
            Vector3 direction = root.transform.InverseTransformDirection(all["head"].position - all["body"].position);
            direction.y = 0f;
            if(direction.sqrMagnitude < .000001f) return Invalid(root, species, "invalid rest head direction");
            float yaw = -Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            visual.transform.localRotation = Quaternion.AngleAxis(yaw, Vector3.up);

            Bounds bounds;
            if(!TryLocalBounds(root.transform, renderers, out bounds))
                return Invalid(root, species, "invalid imported mesh bounds");
            float factor = targetHeight / bounds.size.y;
            if(!Finite(factor) || factor < .0001f || factor > 10000f)
                return Invalid(root, species, "invalid scale");
            visual.transform.localScale = Vector3.one * factor;
            if(!TryLocalBounds(root.transform, renderers, out bounds))
                return Invalid(root, species, "scaled mesh bounds unavailable");

            // Align the torso with the gameplay pivot, and the lowest point
            // of the continuous skin with the existing floor/collider.
            Vector3 body = root.transform.InverseTransformPoint(all["body"].position);
            visual.transform.localPosition += new Vector3(-body.x, -bounds.min.y, -body.z);

            foreach(var renderer in renderers)
            {
                var slots = renderer.sharedMaterials;
                if(slots == null || slots.Length == 0) slots = new Material[1];
                for(int i = 0; i < slots.Length; ++i) slots[i] = material;
                renderer.sharedMaterials = slots; // shared, not per-enemy clones
                renderer.quality = SkinQuality.Bone4;
                renderer.updateWhenOffscreen = false;
                renderer.skinnedMotionVectors = false;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                var skinBounds = renderer.localBounds;
                // Include lifted paws, tail sway, neck lunge and wing flaps in
                // the culling envelope without computing new bounds every frame.
                skinBounds.Expand(skinBounds.size * (species == "dragon" ? .70f : .28f));
                renderer.localBounds = skinBounds;
            }

            return new Rig(root.transform, species, all, renderers[0], targetHeight / normal);
        }

        static Rig Invalid(GameObject root, string species, string reason)
        {
            Debug.LogWarning("Fauna " + species + ": " + reason + "; using existing fallback.");
            if(root)
            {
                root.SetActive(false);
                if(Application.isPlaying) UnityEngine.Object.Destroy(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }
            return null;
        }

        static bool TryLocalBounds(Transform relative, SkinnedMeshRenderer[] renderers, out Bounds result)
        {
            result = new Bounds();
            bool present = false;
            foreach(var renderer in renderers)
            {
                if(!renderer) continue;
                var b = renderer.localBounds;
                Vector3 lo = b.min, hi = b.max;
                for(int i = 0; i < 8; ++i)
                {
                    Vector3 corner = new Vector3((i & 1) == 0 ? lo.x : hi.x,
                        (i & 2) == 0 ? lo.y : hi.y, (i & 4) == 0 ? lo.z : hi.z);
                    Vector3 v = relative.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                    if(!Finite(v.x) || !Finite(v.y) || !Finite(v.z)) return false;
                    if(!present) { result = new Bounds(v, Vector3.zero); present = true; }
                    else result.Encapsulate(v);
                }
            }
            return present && result.size.y > .0001f;
        }

        sealed class Joint
        {
            internal readonly Transform Node;
            internal readonly Quaternion RestRotation;
            internal readonly Vector3 RestPosition;
            readonly Vector3 pitchAxis, yawAxis, rollAxis;
            internal Joint(Transform node, Transform model)
            {
                Node = node;
                RestRotation = node.localRotation;
                RestPosition = node.localPosition;
                // FBX bone roll/pre-rotation is importer-specific. Capture
                // actor sagittal axes in each actual rest bone's local space.
                pitchAxis = node.InverseTransformDirection(model.right).normalized;
                yawAxis = node.InverseTransformDirection(model.up).normalized;
                rollAxis = node.InverseTransformDirection(model.forward).normalized;
            }
            internal void Rotate(float pitch, float yaw = 0f, float roll = 0f)
            {
                Node.localRotation = RestRotation * Quaternion.AngleAxis(yaw, yawAxis) *
                    Quaternion.AngleAxis(pitch, pitchAxis) * Quaternion.AngleAxis(roll, rollAxis);
            }
            internal void Offset(Transform model, Vector3 modelOffset)
            {
                Node.localPosition = RestPosition +
                    Node.parent.InverseTransformVector(model.TransformVector(modelOffset));
            }
            internal void Reset()
            {
                Node.localRotation = RestRotation;
                Node.localPosition = RestPosition;
            }
        }

        sealed class Leg
        {
            internal readonly Joint Upper, Lower, Foot;
            internal readonly Vector3 Ankle;
            readonly Transform root,parent;
            readonly Vector3 restAnkle,parentUp,parentForward;
            internal readonly float L1, L2, RestUpper, RestLower, Bend;
            internal Leg(Transform root, Joint upper, Joint lower, Joint foot, bool front)
            {
                Upper = upper; Lower = lower; Foot = foot;this.root=root;parent=upper.Node.parent;
                parentUp=parent.InverseTransformDirection(root.up);parentForward=parent.InverseTransformDirection(root.forward);
                restAnkle=root.InverseTransformPoint(foot.Node.position);
                Vector3 p = root.InverseTransformPoint(upper.Node.position);
                Vector3 knee = root.InverseTransformPoint(lower.Node.position) - p;
                Ankle = restAnkle - p;
                L1 = new Vector2(knee.y, knee.z).magnitude;
                L2 = new Vector2(Ankle.y - knee.y, Ankle.z - knee.z).magnitude;
                RestUpper = Mathf.Atan2(-knee.z, -knee.y);
                RestLower = Mathf.Atan2(-(Ankle.z-knee.z), -(Ankle.y-knee.y));
                float line = Mathf.Atan2(-Ankle.z, -Ankle.y);
                float diff = Mathf.DeltaAngle(line*Mathf.Rad2Deg, RestUpper*Mathf.Rad2Deg);
                Bend = Mathf.Abs(diff) > .05f ? Mathf.Sign(diff) : front ? 1f : -1f;
            }

            // Target the imported rest ankle in actor-root space. Unlike a
            // fixed sinusoidal swing, the stance target remains on the ground
            // even when the spine crouches, leans or lunges during an attack.
            internal void Pose(RealmQuadrupedMotion.Foot step,float unit)
            {
                Vector3 wanted=restAnkle+new Vector3(0,step.Lift,step.Forward);
                Vector3 hip=root.InverseTransformPoint(Upper.Node.position);
                Vector3 delta=wanted-hip;
                var up=root.InverseTransformDirection(parent.TransformDirection(parentUp)).normalized;
                var forward=root.InverseTransformDirection(parent.TransformDirection(parentForward)).normalized;
                float dy=Vector3.Dot(delta,up),dz=Vector3.Dot(delta,forward);
                var solve=RealmQuadrupedMotion.Solve(dy,dz,L1,L2,Bend,Mathf.Max(.0001f,.0015f*unit));
                float delta1=(solve.Upper-RestUpper)*Mathf.Rad2Deg,delta2=(solve.Lower-RestLower)*Mathf.Rad2Deg;
                Upper.Rotate(delta1);Lower.Rotate(delta2-delta1);
                // Subtract parent pitch to keep a planted paw flat; toe curl
                // appears only in swing, not while bearing body weight.
                float parentPitch=-Mathf.Atan2(forward.y,forward.z)*Mathf.Rad2Deg;
                Foot.Rotate(-delta2-parentPitch+step.Toe);
            }

        }

        /// <summary>
        /// Retained instance to drive from the real enemy controller.
        /// Root is visual only, so the controller remains responsible for
        /// locomotion, collision, death rotation and attack timing.
        /// </summary>
        public sealed class Rig
        {
            public Transform Root {get;}
            public string Species {get;}
            public SkinnedMeshRenderer Skin {get;}
            public bool Valid => Root && Skin;
            readonly Dictionary<string, Joint> joints = new Dictionary<string,Joint>(StringComparer.Ordinal);
            readonly Leg[] legs;
            readonly float unit;
            readonly float leftWingSign, rightWingSign;

            internal Rig(Transform root, string species, Dictionary<string,Transform> nodes,
                SkinnedMeshRenderer skin, float unit)
            {
                Root = root;
                Species = species;
                Skin = skin;
                this.unit = unit;
                foreach(var pair in nodes) joints.Add(pair.Key, new Joint(pair.Value, root));
                if(species == "dragon")
                {
                    legs = Array.Empty<Leg>();
                    leftWingSign = WingSign("wing_left");
                    rightWingSign = WingSign("wing_right");
                }
                else
                {
                    legs = new Leg[LegPrefixes.Length];
                    for(int i = 0; i < legs.Length; ++i)
                    {
                        string prefix = LegPrefixes[i];
                        legs[i] = new Leg(root,joints[prefix+"_upper"],joints[prefix+"_lower"],
                            joints[prefix+"_foot"],i < 2);
                    }
                }
            }

            float WingSign(string name)
            {
                float x = Root.InverseTransformPoint(joints[name].Node.position).x;
                return Mathf.Abs(x) < .001f ? 1f : Mathf.Sign(x);
            }

            public void Reset()
            {
                if(!Valid) return;
                foreach(var joint in joints.Values) joint.Reset();
            }

            /// <param name="age">Controller time in seconds.</param>
            /// <param name="motion01">Actual normalized movement blend.</param>
            /// <param name="attack01">Current authored attack pose, 0 to 1.</param>
            /// <param name="gaitPhase">Controller's continuous stride phase, radians.</param>
            /// <param name="hostile">Tighter tail when alert; visual only.</param>
            public void Pose(float age, float motion01, float attack01, float gaitPhase, bool hostile = false)
            {
                PoseLiving(age,motion01,gaitPhase,new RealmMotion.Combat(0,attack01,0,hostile?1:0));
            }
            public float AdvanceStride(float phase,float travelled,float speed,float motion)
            {
                if(Species=="dragon")return (phase+travelled*10)%(2*Mathf.PI);
                return RealmQuadrupedMotion.Advance(phase,travelled,new RealmQuadrupedMotion.Stride(Species=="ram",speed,motion,unit));
            }
            public void PoseLiving(float age,float motion01,float gaitPhase,RealmMotion.Combat c,float speed=-1)
            {
                if(!Valid)return;
                if(!Finite(age))age=0;if(!Finite(gaitPhase))gaitPhase=0;
                float motion=Finite(motion01)?Mathf.Clamp01(motion01):0;
                float strike=Mathf.Clamp01(c.Strike),ready=Mathf.Clamp01(c.Anticipate),alert=Mathf.Clamp01(c.Alert),hit=Mathf.Clamp01(c.Recoil);
                if(Species=="dragon"){DragonPose(age,motion,strike,gaitPhase,alert>.5f,ready,hit);return;}
                bool ram=Species=="ram";
                var gait=new RealmQuadrupedMotion.Stride(ram,speed<0?motion*1.35f:speed,motion,unit);
                float breath=Mathf.Sin(age*(ram?1.7f:2.55f));
                float bob=RealmQuadrupedMotion.BodyHeight(gaitPhase,age,gait,ram,ready,strike);
                joints["body"].Offset(Root,new Vector3(0,bob,.054f*unit*strike-.024f*unit*ready));
                joints["body"].Rotate(2f*ready-6f*strike+8f*hit,0,.55f*motion*Mathf.Sin(gaitPhase)+1.2f*hit);
                joints["neck"].Offset(Root,new Vector3(0,-unit*(.037f*ready+.02f*strike),unit*(.11f*strike-.04f*ready)));
                joints["neck"].Rotate(-1.5f*breath-10f*strike+5f*ready+12f*hit,RealmMotion.Scan(age,Species=="ram"?51u:217u,alert)*(1-motion)*.44f);
                joints["head"].Rotate(-1.9f*Mathf.Cos(age*2.1f)-(Species=="ram"?18f:9f)*strike+7*ready+11*hit,RealmMotion.Scan(age+1.1f,81u,alert)*(1-motion)*.57f);
                joints["tail"].Rotate(3f*breath-12f*ready+4f*alert,Mathf.Sin(age*(alert>.5f?3.5f:2.4f))*(alert>.5f?5f:15f)*(1-strike*.6f));
                joints["tail_tip"].Rotate(4f*Mathf.Cos(age*1.9f)-8*ready,8f*Mathf.Sin(age*2.5f-.6f));
                for(int i=0;i<legs.Length;i++)legs[i].Pose(RealmQuadrupedMotion.Sample(gaitPhase,i,gait),unit);
            }

            void DragonPose(float age,float motion,float strike,float gait,bool hostile,float ready,float hit)
            {
                // A grounded dragon has visibly independent wing hinges,
                // talon strides, a long flexible tail and snapping neck.
                // This does not claim to implement real flight/navigation.
                float wing = Mathf.Sin(age*(hostile?5.4f:3.0f));
                float spread=ready*22f+strike*12f;
                float sweep = Mathf.Sin(age*(hostile?5.4f:3.0f)-.7f);
                joints["body"].Offset(Root,new Vector3(0,unit*(.013f*Mathf.Sin(age*2.4f)+.07f*motion+.09f*strike-.045f*ready),.07f*unit*strike));
                joints["body"].Rotate(-5f*strike+9f*ready+15f*hit,0,1.1f*motion*Mathf.Sin(gait)+4f*hit);
                joints["neck"].Offset(Root,new Vector3(0,-.03f*unit*strike,.15f*unit*strike));
                joints["neck"].Rotate(-3f*Mathf.Sin(age*2.0f)-13f*strike,2.1f*Mathf.Sin(age*1.2f));
                joints["head"].Rotate(-2f*Mathf.Sin(age*2.7f)-11f*strike+11f*ready+12f*hit,RealmMotion.Scan(age,165u,hostile?1:0)*.5f);
                joints["wing_left"].Rotate(0, leftWingSign*5f*strike,leftWingSign*(3f+spread+wing*(6f+9f*motion+17f*strike)));
                joints["wing_right"].Rotate(0,rightWingSign*5f*strike,rightWingSign*(3f+spread+wing*(6f+9f*motion+17f*strike)));
                joints["wing_left_tip"].Rotate(0,0,leftWingSign*sweep*(7f+12f*strike));
                joints["wing_right_tip"].Rotate(0,0,rightWingSign*sweep*(7f+12f*strike));
                joints["arm_left"].Rotate(-12f*motion*Mathf.Sin(gait)-27f*strike);
                joints["arm_right"].Rotate(12f*motion*Mathf.Sin(gait)-9f*strike);
                joints["leg_left"].Rotate(14f*motion*Mathf.Sin(gait+Mathf.PI));
                joints["leg_right"].Rotate(14f*motion*Mathf.Sin(gait));
                joints["tail"].Rotate(3f*Mathf.Sin(age*1.8f),11f*Mathf.Sin(age*1.9f));
                joints["tail_tip"].Rotate(4f*Mathf.Sin(age*1.8f-.42f),12f*Mathf.Sin(age*1.9f-.6f));
                joints["tail_end"].Rotate(5f*Mathf.Sin(age*1.8f-.9f),11f*Mathf.Sin(age*1.9f-1.1f));
            }
        }
    }
}
