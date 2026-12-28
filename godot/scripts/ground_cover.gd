class_name ExpeditionGroundCover
extends RefCounted
## Pure decoration, no dynamic collision or terrain state changes. Instanced
## wildflowers and low grass share mesh/material, each spatial patch culls
## independently; the extra detail layer is only displayed on high/ultra.
static var blossom_mesh:Dictionary={}
static var flower_mat:ShaderMaterial

static func flowers(alpine:bool)->ArrayMesh:
	if blossom_mesh.has(alpine):return blossom_mesh[alpine]
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rng:=RandomNumberGenerator.new();rng.seed=30213 if alpine else 6731
	var stem_col:=Color("#748b55") if alpine else Color("#51774b")
	var petal:=Color("#b0b1db") if alpine else Color("#e5d7b6")
	var heart:=Color("#d8a654")
	for stem in range(5):
		var rad:=float(stem)*TAU/5.0
		var base:=Vector3(cos(rad)*.065,0,sin(rad)*.065)
		var h:=rng.randf_range(.15,.38)
		var top:=base+Vector3(cos(rad)*.04,h,sin(rad)*.04)
		var side:=Vector3(cos(rad),0,sin(rad))*.007
		var cross:=Vector3(-side.z,0,side.x)
		ExpeditionScenery.polygon(st,PackedVector3Array([base-side,base+side,top+side*.4,top-side*.4]),cross.normalized(),stem_col)
		ExpeditionScenery.polygon(st,PackedVector3Array([base-cross,base+cross,top+cross*.4,top-cross*.4]),side.normalized(),stem_col)
		for j in range(2):
			var angle:=rad+float(j)*PI
			var start:=base.lerp(top,.28+.16*j)
			var direction:=Vector3(cos(angle),.5,sin(angle)).normalized()
			var side_leaf:=Vector3(-direction.z,0,direction.x).normalized()*.022
			ExpeditionScenery.polygon(st,PackedVector3Array([start,start+direction*.075+side_leaf,start+direction*.135,start+direction*.075-side_leaf]),Vector3.UP,stem_col.lightened(.14))
		var petals:=5 if alpine else 6
		for i in range(petals):
			var a:=float(i)*TAU/petals
			var d:=Vector3(cos(a),0,sin(a));var q:=Vector3(-d.z,0,d.x)
			var sz:=.036 if alpine else .045
			var tint:=petal.lerp(petal.lightened(.25),rng.randf())
			ExpeditionScenery.polygon(st,PackedVector3Array([top+d*.012,top+d*sz*.77+q*.015+Vector3.UP*.009,top+d*sz+Vector3.UP*.014,top+d*sz*.77-q*.015+Vector3.UP*.009]),Vector3.UP,tint)
		for i in range(6):
			var a:=float(i)*TAU/6;var b:=float(i+1)*TAU/6
			ExpeditionScenery.polygon(st,PackedVector3Array([top+Vector3.UP*.008,top+Vector3(cos(a)*.014,.004,sin(a)*.014),top+Vector3(cos(b)*.014,.004,sin(b)*.014)]),Vector3.UP,heart)
	st.index()
	var out:=st.commit();blossom_mesh[alpine]=out
	return out

static func material()->ShaderMaterial:
	if flower_mat!=null:return flower_mat
	var sh:=Shader.new()
	sh.code="""shader_type spatial;
		render_mode cull_disabled;
		void vertex(){
			vec3 p=(MODEL_MATRIX*vec4(0.,0.,0.,1.)).xyz;
			float h=max(0.,VERTEX.y);
			VERTEX.x+=sin(TIME*1.6+p.x*.47+p.z*.23)*h*h*.28;
			VERTEX.z+=cos(TIME*1.2+p.x*.38-p.z*.7)*h*h*.17;
		}
		void fragment(){ALBEDO=COLOR.rgb;ROUGHNESS=.86;EMISSION=ALBEDO*.025;}
	"""
	flower_mat=ShaderMaterial.new();flower_mat.shader=sh
	return flower_mat

static func clear(world:ExpeditionDungeon,p:Vector3,paths:Array,exclusions:Array)->bool:
	var c:=ExpeditionDungeon.world_cell(p)
	if not world.grid.region.has_point(c) or world.grid.is_point_solid(c):return false
	var q:=Vector2(p.x,p.z)
	for rect in exclusions:
		if rect.has_point(q):return false
	for points in paths:
		for i in range(points.size()-1):
			if Geometry2D.get_closest_point_to_segment(q,points[i],points[i+1]).distance_to(q)<2.05:return false
	for e in world.interactables:
		if Vector2(e.pos.x,e.pos.z).distance_squared_to(q)<2.1:return false
	return true

static func patch(parent:Node3D,center:Vector3,id:String,mesh:Mesh,mat:Material,transforms:Array[Transform3D],colors:Array[Color])->void:
	if transforms.is_empty():return
	var m:=MultiMesh.new();m.transform_format=MultiMesh.TRANSFORM_3D;m.use_colors=true;m.mesh=mesh
	m.instance_count=transforms.size()
	for i in range(transforms.size()):
		var t:=transforms[i];t.origin-=center
		m.set_instance_transform(i,t);m.set_instance_color(i,colors[i])
	var n:=MultiMeshInstance3D.new();n.multimesh=m;n.position=center;n.material_override=mat
	n.name="%s_%d_%d"%[id,int(center.x),int(center.z)]
	n.set_meta("vegetation_kind",id);n.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	n.visibility_range_end=54.0 if id=="grass" else 30.0 if id=="extra" else 45.0
	n.visibility_range_end_margin=7.0
	n.visible=id!="extra"
	m.visible_instance_count=ceili(m.instance_count*.55) if id=="flowers" else m.instance_count
	parent.add_child(n)

static func build(world:ExpeditionWilds,seed_value:int,paths:Array,exclusions:Array=[],alpine:bool=false,base_grass:bool=true)->void:
	var group:=Node3D.new();group.name="LivingGroundCover";world.add_child(group)
	var rng:=RandomNumberGenerator.new();rng.seed=seed_value
	var grass:=ExpeditionScenery.grass_mesh();var grasses:=ExpeditionScenery.grass_material()
	var bloom:=flowers(alpine);var blooms:=material()
	var limits:=Vector2(world.grid.region.size-Vector2i.ONE)*ExpeditionDungeon.CELL
	const CHUNK:=18
	for z in range(4,int(limits.y)-3,CHUNK):
		for x in range(4,int(limits.x)-3,CHUNK):
			var center:=Vector3(x+CHUNK*.5,0,z+CHUNK*.5)
			var normal_t:Array[Transform3D]=[];var normal_col:Array[Color]=[]
			var extra_t:Array[Transform3D]=[];var extra_col:Array[Color]=[]
			var flowers_t:Array[Transform3D]=[];var flowers_col:Array[Color]=[]
			# Random positions distributed across the chunk, so density reduction
			# thins rather than strips the landscape. Deterministic save/load.
			for i in range(104):
				var p:=Vector3(rng.randf_range(x,minf(x+CHUNK,limits.x-3)),0,rng.randf_range(z,minf(z+CHUNK,limits.y-3)))
				if not clear(world,p,paths,exclusions):continue
				p.y=world.ground_height(p)+.012
				if alpine and (p.y>4.5 or p.y<-.3):continue
				var size:=rng.randf_range(.68,1.35)
				var height:=rng.randf_range(.64,1.17)*(0.72 if alpine else 1.0)
				var basis:=Basis(Vector3.UP,rng.randf_range(0,TAU)).scaled(Vector3(size,height,size))
				var c:=Color("#8b986f").lerp(Color("#b4ad7e"),rng.randf()*.65)
				if i%13==0:
					flowers_t.append(Transform3D(basis,p));flowers_col.append(Color.WHITE.lerp(Color("#eac2da"),rng.randf()*.24))
				elif i%2==0 and base_grass:
					normal_t.append(Transform3D(basis,p));normal_col.append(c)
				else:
					extra_t.append(Transform3D(basis,p));extra_col.append(c)
			patch(group,center,"grass",grass,grasses,normal_t,normal_col)
			patch(group,center,"extra",grass,grasses,extra_t,extra_col)
			patch(group,center,"flowers",bloom,blooms,flowers_t,flowers_col)
