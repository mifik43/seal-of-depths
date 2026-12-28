class_name ExpeditionFaunaArt
extends RefCounted
## Imported continuous UV-mapped mesh + 17 weighted joints. Motion derives
## from actual gameplay speed/attack state; no baked hard-cut between poses.
const WOLF:PackedScene=preload("res://assets/fauna/wolf.glb")
const RAM:PackedScene=preload("res://assets/fauna/ram.glb")
const PREFIXES:Array[String]=["front_left","front_right","rear_left","rear_right"]

static func build(root:Node3D,ram:bool)->Dictionary:
	var scene:Node3D=(RAM if ram else WOLF).instantiate()
	scene.name="DetailedFauna"
	root.add_child(scene)
	var skeletons:=scene.find_children("*","Skeleton3D",true,false)
	if skeletons.size()!=1:
		scene.queue_free()
		return {}
	var sk:=skeletons[0] as Skeleton3D
	var mesh:=scene.find_children("*","MeshInstance3D",true,false)[0] as MeshInstance3D
	if mesh.skin==null or sk.get_bone_count()!=17:
		scene.queue_free()
		return {}
	# Skin culling bounds must include maximum paw strides and head lunges.
	mesh.custom_aabb=mesh.get_aabb().grow(.32)
	mesh.lod_bias=.85 if OS.has_feature("web") or OS.has_feature("mobile") else 1.0
	var bones:Dictionary={}
	for i in range(sk.get_bone_count()):bones[sk.get_bone_name(i)]=i
	var legs:Array[Dictionary]=[]
	for prefix in PREFIXES:
		var upper:int=bones[prefix+"_upper"]
		var low:int=bones[prefix+"_lower"]
		var foot:int=bones[prefix+"_foot"]
		var p:Vector3=sk.get_bone_global_rest(upper).origin
		var knee:Vector3=sk.get_bone_global_rest(low).origin-p
		var ankle:Vector3=sk.get_bone_global_rest(foot).origin-p
		var l1:=Vector2(knee.y,knee.z).length()
		var l2:=Vector2(ankle.y-knee.y,ankle.z-knee.z).length()
		var angle1:=atan2(-knee.z,-knee.y)
		var angle2:=atan2(-(ankle.z-knee.z),-(ankle.y-knee.y))
		var sign_bend:=signf(wrapf(angle1-atan2(-ankle.z,-ankle.y),-PI,PI))
		legs.append({"upper":upper,"low":low,"foot":foot,"ankle":ankle,"l1":l1,"l2":l2,"a1":angle1,"a2":angle2,"bend":sign_bend if sign_bend!=0 else -1.0})
	return {"root":scene,"skeleton":sk,"mesh":mesh,"bones":bones,"legs":legs,"ram":ram}

static func rot(sk:Skeleton3D,i:int,x:float,y:float=0,z:float=0)->void:
	sk.set_bone_pose_rotation(i,Quaternion.from_euler(Vector3(x,y,z)))

static func pose(rig:Dictionary,t:float,movement:float,hostile:bool,attack:float,gait:float)->void:
	if rig.is_empty():return
	var sk:Skeleton3D=rig.skeleton
	var bones:Dictionary=rig.bones
	var speed:=clampf(movement,0,1)
	var strike:=clampf(attack,0,1)
	var root_id:int=bones.body
	var bob:=.005*sin(t*2.7)+.018*speed*sin(gait*2.0)-.025*strike
	var offset:=Vector3(0,bob,-.035*strike)
	sk.set_bone_pose_position(root_id,sk.get_bone_rest(root_id).origin+offset)
	rot(sk,root_id,0,0,.011*speed*sin(gait))
	sk.set_bone_pose_position(bones.neck,sk.get_bone_rest(bones.neck).origin+Vector3(0,-.02*strike,-.075*strike))
	rot(sk,bones.neck,.025*sin(t*2.1)+.10*strike,0,.011*sin(t))
	rot(sk,bones.head,.025*cos(t*2.3)+(.20 if rig.ram else .11)*strike,.05*sin(t*1.25)*(1-speed),0)
	rot(sk,bones.tail,.04*sin(t*1.8),(.09 if hostile else .19)*sin(t*2.5),0)
	rot(sk,bones.tail_tip,.05*cos(t*1.9),.10*sin(t*2.5-.6),0)
	# Opposite diagonals alternately plant and lift. Two-bone sagittal IK
	# uses each imported limb's actual rest lengths and compensates foot pitch.
	for i in range(rig.legs.size()):
		var leg:Dictionary=rig.legs[i]
		var phase:=gait+(PI if i in [1,2] else 0.0)
		var ankle:Vector3=leg.ankle
		var dy:float=ankle.y+maxf(0,sin(phase))*.095*speed-bob
		var dz:float=ankle.z+cos(phase)*.14*speed+(.035 if i<2 else -.03)*strike
		var l1:float=leg.l1
		var l2:float=leg.l2
		var distance:=clampf(Vector2(dy,dz).length(),absf(l1-l2)+.003,l1+l2-.001)
		var desired:=atan2(-dz,-dy)
		var bend:=acos(clampf((l1*l1+distance*distance-l2*l2)/(2*l1*distance),-1,1))
		var upper:float=desired+float(leg.bend)*bend
		var lower:=atan2(-(dz+l1*sin(upper)),-(dy+l1*cos(upper)))
		var d1:=upper-float(leg.a1)
		var d2:=lower-float(leg.a2)
		rot(sk,leg.upper,d1)
		rot(sk,leg.low,d2-d1)
		rot(sk,leg.foot,-d2+.08*speed*maxf(0,sin(phase)))
	sk.force_update_all_bone_transforms()

static func collar_anchor(rig:Dictionary)->Node3D:
	var sk:Skeleton3D=rig.skeleton
	var a:=BoneAttachment3D.new()
	a.bone_name="neck"
	sk.add_child(a)
	return a
