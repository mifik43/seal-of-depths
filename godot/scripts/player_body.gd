class_name ExpeditionPlayerBody
extends Node3D
## World-space hero, independent of the first-person viewmodel. Real weighted
## body meshes receive/cast light; head and arms keep a complete silhouette in
## shadow maps without ever occluding the player's own camera.
const SHADOW_ONLY:=GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY
const SHADOW_ON:=GeometryInstance3D.SHADOW_CASTING_SETTING_ON
const SHADOW_OFF:=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
const TINTS:Dictionary={"warrior":"#62736e","mage":"#69536f","ranger":"#536e53","cleric":"#9d8764"}
const WIDTHS:Dictionary={"human":1.0,"elf":.92,"dwarf":1.08,"orc":1.13}
var parts:Dictionary={}
var rig:Node3D
var skeleton:Skeleton3D
var held_shadow:Node3D
var contact_patch:MeshInstance3D
var contact_material:ShaderMaterial
var phase:float=0.0
var gait:float=0.0
var attack_left:float=0.0
var attack_school:String="blade"
var attack_magic:bool=false

func configure(race_id:String="human",class_id:String="warrior")->void:
	name="PlayerWorldBody"
	# The capsule center remains unchanged at 0.89 m above its base.
	parts=MeshFactory.humanoid(self,"npc:player",Color(str(TINTS.get(class_id,TINTS.warrior))),preload("res://assets/material-steel-v1.webp"))
	rig=parts.rig
	skeleton=parts.skeleton
	rig.name="HeroArticulatedBody"
	rig.position=Vector3(0,-.89,.27)
	var width:=float(WIDTHS.get(race_id,1.0))
	rig.scale=Vector3(width,1.0,width)
	_classify_body()
	held_shadow=MeshFactory.pivot(parts.right_hand,Vector3(0,-.045,-.035))
	held_shadow.name="HeldWeaponShadow"
	held_shadow.rotation=Vector3(-1.25,0,.03)
	_make_contact_patch()
	pose(0.0,Vector3.ZERO,false,0.0,true)

func _set_casting(node:Node,mode:int)->void:
	if node is GeometryInstance3D:node.cast_shadow=mode
	for child in node.get_children():_set_casting(child,mode)

func _mesh_uses_bones(mesh:MeshInstance3D,indices:Array[int])->bool:
	if mesh.mesh==null or mesh.mesh.get_surface_count()==0:return false
	var arrays:=mesh.mesh.surface_get_arrays(0)
	if arrays[Mesh.ARRAY_BONES]==null or arrays[Mesh.ARRAY_WEIGHTS]==null:return false
	var bones:PackedInt32Array=arrays[Mesh.ARRAY_BONES]
	var weights:PackedFloat32Array=arrays[Mesh.ARRAY_WEIGHTS]
	for i in range(mini(bones.size(),weights.size())):
		if weights[i]>.01 and int(bones[i]) in indices:return true
	return false

func _classify_body()->void:
	var arm_indices:Array[int]=[]
	for side in ["left","right"]:
		arm_indices.append(int(parts.bones[side+"_arm"]))
		arm_indices.append(int(parts.bones[side+"_forearm"]))
		arm_indices.append(int(parts.bones[side+"_hand"]))
	# MeshFactory's skinned limbs and torso are direct rig children. Use the
	# actual bone weights rather than relying on transient auto-generated names.
	for node in rig.get_children():
		if node is MeshInstance3D and node.skin!=null:
			if _mesh_uses_bones(node,arm_indices):
				node.cast_shadow=SHADOW_ONLY
				node.name="HeroArmShadow"+str(node.get_index())
			else:
				node.cast_shadow=SHADOW_ON
				var left:Array[int]=[int(parts.bones.left_leg),int(parts.bones.left_shin)]
				var right:Array[int]=[int(parts.bones.right_leg),int(parts.bones.right_shin)]
				node.name="HeroLeftLeg" if _mesh_uses_bones(node,left) else "HeroRightLeg" if _mesh_uses_bones(node,right) else "HeroTorso"
	# Head/neck, shoulder, hands and small upper-torso fittings stay in
	# shadow pass only. The skinned torso/legs/boots remain visible.
	for node in skeleton.get_children():
		if node is BoneAttachment3D:
			var id:String=str(node.bone_name)
			if id in ["head","neck","torso","left_arm","right_arm","left_forearm","right_forearm","left_hand","right_hand"]:
				_set_casting(node,SHADOW_ONLY)
				node.set_meta("hero_shadow_only",true)
			else:
				_set_casting(node,SHADOW_ON)

func sync_weapon(viewmodel:Node3D)->void:
	if not is_instance_valid(held_shadow):return
	for child in held_shadow.get_children():
		held_shadow.remove_child(child)
		child.queue_free()
	# The camera weapon must not cast an enormous nearby first-person shadow.
	# Its already-authored mesh resources are reused on the physical wrist.
	for child in viewmodel.get_children():
		if child is Node3D and not str(child.name) in ["GlovedGrip","WeaponRuneInlay"]:
			var copy:=child.duplicate(0) as Node3D
			if copy!=null:
				held_shadow.add_child(copy)
				_set_casting(copy,SHADOW_ONLY)
		_set_casting(child,SHADOW_OFF)

func begin_attack(school:String,magic:bool=false)->void:
	attack_school=school
	attack_magic=magic
	attack_left=.49

func pose(delta:float,local_velocity:Vector3,running:bool,dodge_left:float,locked:bool)->void:
	if not is_instance_valid(skeleton):return
	var planar:=Vector2(local_velocity.x,local_velocity.z)
	var speed:=0.0 if locked else planar.length()
	var target_gain:=clampf(speed/(6.15 if running else 3.15),0.0,1.0)*(.72 if running else .43)
	if dodge_left>0 and not locked:target_gain=.72
	gait=move_toward(gait,target_gain,maxf(delta,0.0)*4.0)
	var direction:=-1.0 if local_velocity.z>.20 else 1.0
	phase=fposmod(phase+maxf(delta,0.0)*((11.0 if running else 7.0) if speed>.10 else 1.1)*direction,TAU*64.0)
	MeshFactory.walk_pose(parts,phase,gait)
	# Minor lateral alignment makes strafing read as side steps without
	# changing the physical player yaw or motion.
	var lean_yaw:=clampf(-local_velocity.x*.032,-.18,.18) if speed>.10 else 0.0
	rig.rotation.y=lerpf(rig.rotation.y,lean_yaw,clampf(delta*11.0,0.0,1.0))
	if running and speed>.1:
		var torso:int=parts.bones.torso
		var q:=skeleton.get_bone_pose_rotation(torso)
		skeleton.set_bone_pose_rotation(torso,Quaternion(Vector3.RIGHT,.07)*q)
	if dodge_left>0 and not locked:
		var pelvis:int=parts.bones.pelvis
		skeleton.set_bone_pose_position(pelvis,skeleton.get_bone_pose_position(pelvis)+Vector3(0,-.07,0))
		MeshFactory.joint(parts,"left_shin",-.64)
		MeshFactory.joint(parts,"right_shin",-.64)
	# A carried weapon remains in the true wrist rather than swinging like
	# an empty hand while running. The attack pose echoes the viewmodel.
	attack_left=maxf(0.0,attack_left-maxf(delta,0.0))
	var shoulder:=.55+.10*sin(phase)*gait
	var elbow:=.83+.07*cos(phase)*gait
	var sweep:=.08
	if attack_left>0:
		var t:=1.0-attack_left/.49
		var peak:=sin(PI*t)
		shoulder+=peak*(.36 if attack_school=="pierce" else .85)
		elbow+=peak*(.18 if attack_school=="bow" else .36)
		sweep+=sin(TAU*t)*(.12 if attack_school=="pierce" else .36)
		if attack_school=="bow" or attack_magic:
			MeshFactory.joint(parts,"left_arm",.45+peak*.65)
			MeshFactory.joint(parts,"left_forearm",.55+peak*.25)
	skeleton.set_bone_pose_rotation(int(parts.bones.right_arm),Quaternion.from_euler(Vector3(shoulder,0.0,sweep)))
	skeleton.set_bone_pose_rotation(int(parts.bones.right_forearm),Quaternion(Vector3.RIGHT,elbow))
	skeleton.set_bone_pose_rotation(int(parts.bones.right_hand),Quaternion(Vector3.RIGHT,-.08))

func _make_contact_patch()->void:
	# Two triangles, one tiny transparent material, no physics body or lights.
	# Real sunlight/torch silhouettes still come from the full articulated rig.
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode unshaded,blend_mix,depth_draw_never,cull_disabled,shadows_disabled;
		uniform float opacity:hint_range(0.0,0.45)=0.26;
		void fragment(){
			vec2 uv=(UV-.5)*2.;
			float r=length(uv);
			ALBEDO=vec3(.035,.041,.045);
			ALPHA=(1.-smoothstep(.20,1.,r))*opacity;
		}
	"""
	contact_material=ShaderMaterial.new()
	contact_material.shader=shader
	var mesh:=PlaneMesh.new()
	mesh.size=Vector2(.94,1.12)
	contact_patch=MeshInstance3D.new()
	contact_patch.name="HeroGroundContact"
	contact_patch.mesh=mesh
	contact_patch.material_override=contact_material
	contact_patch.cast_shadow=SHADOW_OFF
	contact_patch.top_level=true
	add_child(contact_patch)
	contact_patch.hide()

func refresh_contact(player:CharacterBody3D)->void:
	if not is_instance_valid(contact_patch) or not player.is_inside_tree() or player.get_world_3d()==null:return
	var origin:=player.global_position+Vector3.UP*.05
	var query:=PhysicsRayQueryParameters3D.create(origin,origin-Vector3.UP*2.65,1,[player.get_rid()])
	var hit:=player.get_world_3d().direct_space_state.intersect_ray(query)
	if hit.is_empty() or (hit.normal as Vector3).y<.45:
		contact_patch.hide()
		return
	var normal:Vector3=hit.normal
	var axis:Vector3=player.global_transform.basis.x
	axis=(axis-normal*axis.dot(normal)).normalized()
	if axis.length_squared()<.2:axis=Vector3.RIGHT
	var forward:=axis.cross(normal).normalized()
	var gap:=maxf(0.0,origin.y-float(hit.position.y)-.94)
	if gap>1.3:
		contact_patch.hide()
		return
	contact_patch.global_transform=Transform3D(Basis(axis,normal,forward),Vector3(hit.position)+normal*.027)
	contact_material.set_shader_parameter("opacity",.26*(1.0-clampf(gap/1.3,0.0,1.0)))
	contact_patch.show()
