class_name ExpeditionEffects
extends RefCounted
## Low-cost mesh particles and readable feedback, not screen-space sprites.
static func impact(parent:Node3D,pos:Vector3,amount:int,magic:bool=false,critical:bool=false)->void:
	var pivot:=MeshFactory.pivot(parent,pos)
	var color:=Color("#aeb6bc") if amount<=0 else Color("#ffb75a") if critical else Color("#7fd6f3") if magic else Color("#ffd199")
	var mat:=MeshFactory.glow(color,1.25 if critical else .82)
	var count:=0 if amount<=0 else 10 if critical else 5
	for i in range(count):
		var a:=float(i)*TAU/float(count)
		var m:=MeshFactory.sphere(pivot,0.045,Vector3.ZERO,mat,Vector3(0.7,1.5,0.8))
		var tween:=m.create_tween()
		tween.tween_property(m,"position",Vector3(cos(a),0.3+float(i%3)*0.2,sin(a))*0.85,0.24)
		tween.parallel().tween_property(m,"scale",Vector3.ZERO,0.28)
	var text:=Label3D.new()
	text.text=("КРИТ!  " if critical else "")+str(amount) if amount>0 else "Промах"
	text.font_size=48 if critical else 38
	text.pixel_size=0.005
	text.modulate=color
	text.outline_size=8
	text.billboard=BaseMaterial3D.BILLBOARD_ENABLED
	text.position.y=0.75
	pivot.add_child(text)
	var t:=pivot.create_tween()
	t.tween_property(text,"position:y",1.52,0.65)
	t.parallel().tween_property(text,"modulate:a",0.0,0.65)
	t.tween_callback(pivot.queue_free)

static func projectile(parent:Node3D,start:Vector3,finish:Vector3,ice:bool=false)->void:
	var pivot:=MeshFactory.pivot(parent,start)
	var color:=Color("#79dfff") if ice else Color("#ffd293")
	MeshFactory.sphere(pivot,0.13,Vector3.ZERO,MeshFactory.glow(color,2.0),Vector3(0.8,0.8,1.8))
	var light:=OmniLight3D.new()
	light.light_color=color
	light.light_energy=0.7
	light.omni_range=2.6
	pivot.add_child(light)
	var tween:=pivot.create_tween()
	tween.tween_property(pivot,"global_position",finish,0.18)
	tween.tween_callback(pivot.queue_free)

## Physical-looking 3D arrow silhouette; decorative and collisionless. Hit
## validation belongs to the controller before this effect is spawned.
static func arrow_mesh(parent:Node3D,enhanced:bool=false)->void:
	var timber:=MeshFactory.material(Color("#b39a69"),.8)
	var iron:=MeshFactory.glow(Color("#a8d7ac"),.55) if enhanced else MeshFactory.material(Color("#b9bfba"),.45,.65)
	var feather:=MeshFactory.material(Color("#87a991") if enhanced else Color("#d9c18d"),.8)
	MeshFactory.cylinder(parent,.012,.012,.46,Vector3.ZERO,timber,Vector3(PI/2,0,0))
	MeshFactory.cylinder(parent,0,.037,.13,Vector3(0,0,-.275),iron,Vector3(-PI/2,0,0))
	for i in range(3):
		var vane:=MeshFactory.pivot(parent,Vector3(0,0,.15))
		vane.rotation.z=TAU*float(i)/3.0
		MeshFactory.box(vane,Vector3(.013,.07,.095),Vector3(0,.035,0),feather)

static func arrow(parent:Node3D,start:Vector3,finish:Vector3,amount:int=-1,enhanced:bool=false,critical:bool=false)->void:
	if start.distance_to(finish)<.05:return
	var pivot:=MeshFactory.pivot(parent,start)
	pivot.name="FlyingArrow"
	arrow_mesh(pivot,enhanced)
	var direction:Vector3=(finish-start).normalized()
	pivot.look_at(finish,Vector3.RIGHT if absf(direction.dot(Vector3.UP))>.97 else Vector3.UP)
	pivot.hide()
	var tween:=pivot.create_tween()
	tween.tween_interval(.17)
	tween.tween_callback(pivot.show)
	tween.tween_property(pivot,"global_position",finish,clampf(start.distance_to(finish)*.02,.08,.28))
	if amount>=0:tween.tween_callback(func():impact(parent,finish,amount,enhanced,critical))
	tween.tween_callback(pivot.queue_free)

## A genuine 3D blade arc across the target plane, not a screen overlay.
static func slash(parent:Node3D,target:Vector3,attacker:Vector3,amount:int)->void:
	if amount<=0:return
	var pivot:=MeshFactory.pivot(parent,target+Vector3(0,.35,0))
	var facing:=Vector3(attacker.x-pivot.global_position.x,0,attacker.z-pivot.global_position.z)
	if facing.length()>0.05:pivot.look_at(pivot.global_position+facing,Vector3.UP)
	var mesh:=ImmediateMesh.new()
	var mat:=StandardMaterial3D.new()
	mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.cull_mode=BaseMaterial3D.CULL_DISABLED
	mat.albedo_color=Color(1.0,.81,.47,.68)
	mesh.surface_begin(Mesh.PRIMITIVE_TRIANGLE_STRIP,mat)
	for i in range(17):
		var angle:=lerpf(-1.25,1.25,float(i)/16.0)
		var taper:=sin(PI*float(i)/16.0)
		for radius in [0.83,0.83+0.20*taper]:
			mesh.surface_add_vertex(Vector3(sin(angle)*radius,cos(angle)*radius*.42,sin(angle)*.14))
	mesh.surface_end()
	var arc:=MeshInstance3D.new()
	arc.mesh=mesh
	pivot.add_child(arc)
	pivot.rotation.z=-.42
	var anim:=pivot.create_tween()
	anim.tween_property(pivot,"rotation:z",.5,.20)
	anim.parallel().tween_property(mat,"albedo_color:a",0.0,.22)
	anim.tween_callback(pivot.queue_free)

## Ritual particles for healing, mana and a defensive stance.
static func ward(parent:Node3D,pos:Vector3,color:Color)->void:
	var ring:=MeshFactory.pivot(parent,pos-Vector3(0,.65,0))
	var mat:=MeshFactory.glow(color,.85)
	for i in range(12):
		var a:=TAU*float(i)/12.0
		var m:=MeshFactory.sphere(ring,.045,Vector3(cos(a)*.95,0,sin(a)*.95),mat,Vector3(.75,1.3,.75))
		var t:=m.create_tween()
		t.tween_property(m,"position:y",.75+.15*float(i%3),.40)
		t.parallel().tween_property(m,"scale",Vector3.ZERO,.40)
	var anim:=ring.create_tween()
	anim.tween_property(ring,"rotation:y",.75,.45)
	anim.tween_callback(ring.queue_free)
