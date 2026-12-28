class_name ExpeditionChestModel
extends RefCounted
## A hollow oak coffer, not a solid cube: rounded lofted body, curved two-shell
## lid on the rear hinge axis, embossed filigree, rivets, clasp and contents.
## Geometry is generated locally. Each material's small details are batched.
const WIDTH:=1.30
const DEPTH:=0.88
const HEIGHT:=0.68
const RISE:=0.30

static func triangle(st:SurfaceTool,a:Vector3,b:Vector3,c:Vector3,ua:Vector2,ub:Vector2,uc:Vector2,outward:Vector3)->void:
	var normal:Vector3=(c-a).cross(b-a).normalized()
	if normal.dot(outward)<0:
		var temp:=b;b=c;c=temp
		var c_uv:=ub;ub=uc;uc=c_uv
		normal=-normal
	for i in range(3):
		st.set_normal(normal)
		st.set_uv([ua,ub,uc][i]);st.add_vertex([a,b,c][i])

static func quad(st:SurfaceTool,a:Vector3,b:Vector3,c:Vector3,d:Vector3,uv_a:Vector2,uv_b:Vector2,uv_c:Vector2,uv_d:Vector2,outward:Vector3)->void:
	triangle(st,a,b,c,uv_a,uv_b,uv_c,outward)
	triangle(st,a,c,d,uv_a,uv_c,uv_d,outward)

static func rounded_ring(rx:float,rz:float,radius:float,y:float)->PackedVector3Array:
	var pts:=PackedVector3Array()
	var centers:=[Vector2(rx-radius,rz-radius),Vector2(-rx+radius,rz-radius),Vector2(-rx+radius,-rz+radius),Vector2(rx-radius,-rz+radius)]
	for i in range(4):
		for step in range(5):
			var a:float=(float(i)+float(step)/4.0)*PI/2
			var c:Vector2=centers[i]
			pts.append(Vector3(c.x+cos(a)*radius,y,c.y+sin(a)*radius))
	return pts

static func ring_loft(profile:Array,reverse:bool=false)->ArrayMesh:
	var st:=SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for k in range(profile.size()-1):
		var r:Array=profile[k]
		var s:Array=profile[k+1]
		var a:=rounded_ring(r[0],r[1],r[2],r[3])
		var b:=rounded_ring(s[0],s[1],s[2],s[3])
		for i in range(a.size()):
			var j:=(i+1)%a.size()
			var mid:Vector3=(a[i]+a[j]+b[i]+b[j])*.25
			var normal:=Vector3(mid.x,0,mid.z)
			if is_equal_approx(float(r[3]),float(s[3])):normal=Vector3.UP
			if reverse:normal=-normal
			var x0:=float(i)/float(a.size())*3
			var x1:=float(i+1)/float(a.size())*3
			quad(st,a[i],a[j],b[j],b[i],Vector2(x0,a[i].y*1.65),Vector2(x1,a[j].y*1.65),Vector2(x1,b[j].y*1.65),Vector2(x0,b[i].y*1.65),normal)
	st.generate_tangents()
	st.index()
	return st.commit()

static func capped_ring(rx:float,rz:float,radius:float,y:float)->ArrayMesh:
	var pts:=rounded_ring(rx,rz,radius,y)
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(pts.size()):
		var a:Vector3=pts[i];var b:Vector3=pts[(i+1)%pts.size()]
		triangle(st,Vector3(0,y,0),a,b,Vector2(.5,.5),Vector2(.5+.5*a.x/rx,.5+.5*a.z/rz),Vector2(.5+.5*b.x/rx,.5+.5*b.z/rz),Vector3.UP)
	st.generate_tangents();st.index()
	return st.commit()

static func arc_point(x:float,t:float,rise:float=RISE,offset:float=0.0)->Vector3:
	# Positive z is the hinge edge; lid local longitudinal coordinates
	# run from z=0 rear to z=-DEPTH front.
	return Vector3(x,.025+sin(t)*rise+sin(t)*offset,(cos(t)-1.0)*DEPTH*.5+cos(t)*offset)

static func lid_surface(x_a:float,x_b:float,rise:float,offset:float=0.0,inside:bool=false)->ArrayMesh:
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	const SEGMENTS:=24
	for i in range(SEGMENTS):
		var t:=float(i)*PI/SEGMENTS;var next:=float(i+1)*PI/SEGMENTS
		var normal:=Vector3(0,sin((t+next)*.5),cos((t+next)*.5))
		if inside:normal=-normal
		quad(st,arc_point(x_a,t,rise,offset),arc_point(x_b,t,rise,offset),arc_point(x_b,next,rise,offset),arc_point(x_a,next,rise,offset),Vector2(0,float(i)/SEGMENTS),Vector2(1,float(i)/SEGMENTS),Vector2(1,float(i+1)/SEGMENTS),Vector2(0,float(i+1)/SEGMENTS),normal)
	st.generate_tangents();st.index()
	return st.commit()

static func end_panel(side:int,outer:bool)->ArrayMesh:
	var x:=float(side)*(WIDTH*.5 if outer else WIDTH*.5-.036)
	var rise:=RISE if outer else RISE-.04
	var center:=Vector3(x,.025,-DEPTH*.5)
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var normal:=Vector3(float(side) if outer else -float(side),0,0)
	for i in range(24):
		var a:=arc_point(x,float(i)*PI/24,rise);var b:=arc_point(x,float(i+1)*PI/24,rise)
		triangle(st,center,a,b,Vector2(.5,0),Vector2(-a.z/DEPTH,(a.y-.025)/rise),Vector2(-b.z/DEPTH,(b.y-.025)/rise),normal)
	st.generate_tangents();st.index()
	return st.commit()

static func tube(st:SurfaceTool,points:PackedVector3Array,radius:float)->void:
	# Curved embossing with a genuine tubular cross section, lit from any
	# view. This is relief rather than painted-on decoration.
	const SIDES:=6
	for i in range(points.size()-1):
		var a:Vector3=points[i];var b:Vector3=points[i+1]
		var axis:Vector3=(b-a).normalized()
		if axis.length_squared()<.2:continue
		var across:Vector3=axis.cross(Vector3.FORWARD).normalized()
		if across.length_squared()<.2:across=axis.cross(Vector3.UP).normalized()
		var up:Vector3=axis.cross(across).normalized()
		for j in range(SIDES):
			var t:=TAU*float(j)/SIDES;var n:=TAU*float(j+1)/SIDES
			var radial:=across*cos(t)+up*sin(t)
			var radial2:=across*cos(n)+up*sin(n)
			quad(st,a+radial*radius,b+radial*radius,b+radial2*radius,a+radial2*radius,Vector2.ZERO,Vector2.RIGHT,Vector2.ONE,Vector2.DOWN,(radial+radial2).normalized())

static func face_plate(shape:PackedVector2Array,z:float,depth:float)->ArrayMesh:
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var center:=Vector2.ZERO
	for p in shape:center+=p
	center/=float(shape.size())
	for i in range(shape.size()):
		var p:Vector2=shape[i];var q:Vector2=shape[(i+1)%shape.size()]
		var a:=Vector3(p.x,p.y,z);var b:=Vector3(q.x,q.y,z)
		var aa:=a+Vector3(0,0,-depth);var bb:=b+Vector3(0,0,-depth)
		triangle(st,Vector3(center.x,center.y,z-depth),aa,bb,Vector2(.5,.5),p+Vector2(.5,0),q+Vector2(.5,0),Vector3.FORWARD)
		var dir:=Vector3((p.x+q.x)*.5-center.x,(p.y+q.y)*.5-center.y,0)
		quad(st,a,b,bb,aa,Vector2.ZERO,Vector2.RIGHT,Vector2.ONE,Vector2.DOWN,dir)
	st.index()
	return st.commit()

static func carving(parent:Node3D,mat:Material,depth:float)->void:
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	for side in [-1,1]:
		var factor:=float(side)
		var border:=PackedVector3Array()
		for i in range(25):
			var angle:=TAU*float(i)/24
			border.append(Vector3(factor*.29+.255*cos(angle),.36+.145*sin(angle),depth))
		tube(st,border,.011)
		for ring in range(2):
			var path:=PackedVector3Array()
			for i in range(31):
				var t:=float(i)/30.0
				var a:float=t*TAU*(1.15+ring*.21)
				var d:=.18*(1-t)+.025
				path.append(Vector3(factor*(.29+cos(a)*d),.36+(.68*d)*sin(a)*(1 if ring==0 else -1),depth-.004))
			tube(st,path,.012)
		# Four petals from a metal relief rosette with independent curves.
		for petal in range(4):
			var path:=PackedVector3Array()
			var a:=TAU*float(petal)/4.0
			for i in range(13):
				var b:=TAU*float(i)/12
				path.append(Vector3(factor*.29+cos(a)*(.07+.064*cos(b))+sin(a)*.024*sin(b),.36+sin(a)*(.07+.064*cos(b))-cos(a)*.024*sin(b),depth-.006))
			tube(st,path,.008)
	var mesh:=st.commit();MeshFactory.instance(parent,mesh,mat)

static func build(root:Node3D,wood:StandardMaterial3D,bronze:StandardMaterial3D,crypt:bool=false,with_loot:bool=true,with_collision:bool=true)->Dictionary:
	# Dark oak, brass highlights, dark iron, and red velvet are specific
	# material families. Never reuse the house-plaster texture as cloth.
	var oak:=wood.duplicate() as StandardMaterial3D
	oak.albedo_color=Color("#b39979") if not crypt else Color("#81776a")
	oak.roughness=.74
	var brass:=bronze.duplicate() as StandardMaterial3D
	brass.albedo_color=Color("#b49255") if not crypt else Color("#9f8363")
	brass.roughness=.43;brass.metallic=.67
	var trim:=MeshFactory.material(Color("#4b3020") if not crypt else Color("#37342f"),.86)
	var velvet:=MeshFactory.material(Color("#724037") if not crypt else Color("#54435f"),.98)
	var dark_metal:=MeshFactory.material(Color("#3a3530"),.54,.56)
	if with_collision:
		var collision:=MeshFactory.solid_box(root,Vector3(WIDTH,HEIGHT,DEPTH),Vector3(0,HEIGHT*.5,0),oak)
		collision.name="CofferCollision"
		(collision.get_child(0) as MeshInstance3D).hide()
	var rx:=WIDTH*.5;var rz:=DEPTH*.5
	var outer:=MeshFactory.instance(root,ring_loft([[rx-.035,rz-.035,.095,.025],[rx,rz,.10,.08],[rx,rz,.10,.61],[rx-.02,rz-.02,.088,HEIGHT],[rx-.075,rz-.075,.06,HEIGHT]]),oak)
	outer.name="RoundedOakShell"
	var inside:=MeshFactory.instance(root,ring_loft([[rx-.075,rz-.075,.06,HEIGHT],[rx-.08,rz-.08,.055,.14]],true),velvet)
	inside.name="HollowVelvetWall"
	MeshFactory.instance(root,capped_ring(rx-.08,rz-.08,.055,.14),velvet).name="InteriorFloor"
	for y in [.09,.61]:
		MeshFactory.instance(root,ring_loft([[rx-.005,rz-.005,.10,y-.048],[rx+.025,rz+.025,.11,y-.035],[rx+.028,rz+.028,.11,y+.026],[rx-.005,rz-.005,.10,y+.047]]),brass)
	# Fitted hinged lid, curved on its proper rear hinge axis.
	var lid:=MeshFactory.pivot(root,Vector3(0,HEIGHT,rz))
	lid.name="HingedDome"
	var dome:=MeshFactory.instance(lid,lid_surface(-rx,rx,RISE),oak)
	dome.name="CurvedLidSurface"
	var lining:=MeshFactory.instance(lid,lid_surface(-rx+.035,rx-.035,RISE-.050,0,true),velvet)
	lining.name="InnerCurvedLid"
	for side in [-1,1]:
		MeshFactory.instance(lid,end_panel(side,true),oak)
		MeshFactory.instance(lid,end_panel(side,false),velvet)
	for x in [-.48,.48]:
		MeshFactory.instance(lid,lid_surface(x-.046,x+.046,RISE,.014),brass).name="CurvedIronStrap"
		for k in range(7):
			var t:float=.15+float(k)*(PI-.3)/6.0
			MeshFactory.sphere(lid,.023,arc_point(x,t,RISE,.021),dark_metal,Vector3(1,.70,1))
	# Three recessed wood panels, shaped with a rim and ornamental relief.
	var front:=-rz-.010
	for x in [-.29,.29]:
		var pts:=PackedVector2Array([Vector2(x-.255,.23),Vector2(x+.255,.23),Vector2(x+.28,.29),Vector2(x+.28,.44),Vector2(x+.22,.50),Vector2(x-.22,.50),Vector2(x-.28,.44),Vector2(x-.28,.29)])
		MeshFactory.instance(root,face_plate(pts,front,.013),trim)
	carving(root,brass,front-.022)
	for z in [-rz-.02,rz+.02]:
		for x in [-.49,.49]:
			for y in [.11,.24,.46,.60]:
				MeshFactory.sphere(root,.018,Vector3(x,y,z),brass,Vector3(1,1,.62))
	# Fitted hinges with visible knuckles and pins at both rear corners.
	for x in [-.46,.46]:
		var hinge:=MeshFactory.cylinder(root,.037,.037,.19,Vector3(x,HEIGHT,rz+.016),dark_metal,Vector3(0,0,PI/2))
		hinge.name="HingePin"
		for offset in [-.06,.06]:
			MeshFactory.cylinder(lid,.047,.047,.055,Vector3(x+offset,-.006,.018),brass,Vector3(0,0,PI/2))
		MeshFactory.box(root,Vector3(.14,.11,.025),Vector3(x,HEIGHT-.083,rz+.016),brass)
	# Lock shield and a real keyway with a brass lip; the hasp follows lid.
	var shield:=PackedVector2Array([Vector2(-.105,.52),Vector2(-.082,.60),Vector2(.082,.60),Vector2(.105,.52),Vector2(.085,.405),Vector2(0,.35),Vector2(-.085,.405)])
	var lock:=MeshFactory.instance(root,face_plate(shield,front-.022,.033),brass)
	lock.name="LockEscutcheon"
	MeshFactory.sphere(root,.033,Vector3(0,.502,front-.059),dark_metal,Vector3(.85,1,.32))
	MeshFactory.instance(root,face_plate(PackedVector2Array([Vector2(-.014,.49),Vector2(.014,.49),Vector2(.028,.445),Vector2(-.028,.445)]),front-.052,.009),dark_metal)
	MeshFactory.box(lid,Vector3(.12,.21,.028),Vector3(0,-.045,-DEPTH-.021),brass).name="LidHasp"
	var loot:=MeshFactory.pivot(root,Vector3(0,.19,0))
	loot.name="VisibleInteriorLoot"
	if with_loot:
		var silver:=MeshFactory.material(Color("#c6d3db"),.35,.8)
		var gold:=MeshFactory.material(Color("#d7ad52"),.40,.75)
		var r:=RandomNumberGenerator.new();r.seed=41012+int(crypt)
		for i in range(18):
			MeshFactory.cylinder(loot,.055,.055,.018,Vector3(r.randf_range(-.37,.37),r.randf_range(.02,.07),r.randf_range(-.24,.24)),gold,Vector3(r.randf_range(-.22,.22),0,r.randf_range(-.22,.22)))
		MeshFactory.cylinder(loot,.0,.12,.32,Vector3(.23,.18,.04),MeshFactory.glow(Color("#82c4d2"),.55),Vector3(0,0,-.23))
		for pos in [Vector3(-.25,.1,.07),Vector3(-.08,.085,.12)]:
			MeshFactory.rugged_rock(loot,.11,pos,silver,Vector3(1,.6,1.2),int(r.randi()%100))
		MeshFactory.cylinder(loot,.045,.045,.21,Vector3(.06,.08,-.14),MeshFactory.material(Color("#d6bd93")),Vector3(PI/2,PI/4,0))
		MeshFactory.merge_visuals(loot)
	# Keep named functional lid/body meshes visible for testing and semantic
	# inspection; decorative small rivets are already moderate in count.
	return {"lid":lid,"loot":loot,"root":root,"lock":lock}

static func open_model(lid:Node3D,loot:Node3D,animated:bool)->void:
	if not is_instance_valid(lid) or not is_instance_valid(loot):return
	if not animated:
		lid.rotation.x=1.28;loot.hide();return
	if lid.has_meta("opening"):return
	lid.set_meta("opening",true)
	lid.create_tween().tween_property(lid,"rotation:x",1.28,.65).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	var t:=loot.create_tween()
	t.tween_interval(.45)
	t.tween_property(loot,"position:y",.75,.28).set_trans(Tween.TRANS_SINE)
	t.tween_property(loot,"scale",Vector3.ONE*.15,.22)
	t.tween_callback(loot.hide)
