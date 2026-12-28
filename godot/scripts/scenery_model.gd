class_name ExpeditionScenery
extends RefCounted
## Low-cost authored procedural geometry for the familiar regions. No new
## collision or quest nodes: rock relief is millimetres/centimetres deep;
## trails and plants use existing navigation and terrain profiles.
const GRASS_TEX:=preload("res://assets/terrain-grass.webp")
const GRASS_NORMAL:=preload("res://assets/normal-grass.webp")
const GRASS_ROUGHNESS:=preload("res://assets/roughness-grass.webp")
const ROCK_TEX:=preload("res://assets/material-stone-v1.webp")
static func ground_material()->StandardMaterial3D:
	var mat:=MeshFactory.material(Color("#f0eee3"),.97,0,GRASS_TEX,Vector3(23,19,1))
	mat.normal_enabled=true;mat.normal_texture=GRASS_NORMAL;mat.normal_scale=.62
	mat.roughness_texture=GRASS_ROUGHNESS
	return mat

static func natural_ground()->ShaderMaterial:
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode diffuse_burley;
		uniform sampler2D ground_color : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
		uniform sampler2D ground_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
		uniform sampler2D ground_rough : filter_linear_mipmap_anisotropic, repeat_enable;
		varying vec3 world_pos;
		float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float n(vec2 p){vec2 i=floor(p);vec2 f=fract(p); f=f*f*(3.0-2.0*f);
			return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
		void vertex(){world_pos=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;}
		void fragment(){vec2 uv=world_pos.xz*.25;
			float a=n(world_pos.xz*.10);float b=n(world_pos.xz*.9);
			vec3 leaf=texture(ground_color,uv).rgb;
			vec3 soil=leaf*vec3(1.09,.98,.89);
			ALBEDO=mix(leaf*vec3(.94,1.07,.92),soil,smoothstep(.33,.75,a+b*.16))*(.77+.39*a+.08*b);
			NORMAL_MAP=texture(ground_normal,uv).rgb; NORMAL_MAP_DEPTH=.68;
			ROUGHNESS=mix(.88,1.0,texture(ground_rough,uv).r);}
	"""
	var mat:=ShaderMaterial.new();mat.shader=shader
	mat.set_shader_parameter("ground_color",GRASS_TEX)
	mat.set_shader_parameter("ground_normal",GRASS_NORMAL)
	mat.set_shader_parameter("ground_rough",GRASS_ROUGHNESS)
	return mat

static func plaster_material()->ShaderMaterial:
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		varying vec3 wp;
		float h(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float n(vec2 p){vec2 i=floor(p);vec2 f=fract(p);f=f*f*(3.0-2.0*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}
		void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;}
		void fragment(){vec2 p=vec2(wp.x+wp.z,wp.y);
			float broad=n(p*1.6);float grain=n(p*37.);
			float grime=exp(-abs(fract(wp.y*.32)-.10)*9.)*.14;
			ALBEDO=mix(vec3(.43,.36,.25),vec3(.76,.67,.50),broad*.70+.15)*(0.90+.17*grain-grime);
			ROUGHNESS=.96;}
	"""
	var mat:=ShaderMaterial.new();mat.shader=shader
	return mat

static func roof_material(terracotta:bool)->ShaderMaterial:
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		uniform vec3 base_tint : source_color = vec3(.32,.23,.19);
		float hash(vec2 p){return fract(sin(dot(p,vec2(125.1,311.7)))*43758.54);}
		void fragment(){
			vec2 uv=UV*vec2(9.0,12.0);float row=floor(uv.x);
			uv.y+=mod(row,2.0)*.5;
			vec2 f=fract(uv);float v=hash(floor(uv));
			float groove=smoothstep(.01,.08,f.y)*(1.0-smoothstep(.88,.99,f.y));
			float edge=smoothstep(.02,.13,f.x);
			float text=sin(f.y*3.14159)*.32+.68;
			ALBEDO=base_tint*(.72+.57*v)*(.64+.36*groove)*(.76+.24*edge)*text;
			ROUGHNESS=.91;
		}
	"""
	var mat:=ShaderMaterial.new();mat.shader=shader
	mat.set_shader_parameter("base_tint",Color("#99513d") if terracotta else Color("#646d72"))
	return mat

static func mesh_material(mat:Material,parent:Node3D,st:SurfaceTool,name_value:String)->MeshInstance3D:
	st.index()
	var instance:=MeshFactory.instance(parent,st.commit(),mat)
	instance.name=name_value
	return instance

static func polygon(st:SurfaceTool,points:PackedVector3Array,normal:Vector3,tint:Color,uvs:PackedVector2Array=PackedVector2Array())->void:
	if points.size()<3:return
	for i in range(1,points.size()-1):
		var ids:=[0,i,i+1]
		var test:Vector3=(points[i+1]-points[0]).cross(points[i]-points[0])
		if test.dot(normal)<0:ids=[0,i+1,i]
		for idx in ids:
			st.set_color(tint)
			st.set_normal(normal.normalized())
			st.set_uv(uvs[idx] if uvs.size()>idx else Vector2(points[idx].x+points[idx].z,points[idx].y))
			st.add_vertex(points[idx])

static func masonry(world:ExpeditionDungeon,stone:StandardMaterial3D,height:float=3.65)->void:
	# Battered, beveled stone blocks on only exposed wall faces. All relief
	# is batched into one mesh; closed gate cells never receive a wall overlay.
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rng:=RandomNumberGenerator.new();rng.seed=8305+world.grid.region.size.x
	var region:=world.grid.region
	var blocks:int=0
	for z in range(region.position.y,region.end.y):
		for x in range(region.position.x,region.end.x):
			var c:=Vector2i(x,z)
			if not world.grid.is_point_solid(c):continue
			if world is ExpeditionCrypt:
				if c==ExpeditionCrypt.DEEP_GATE or ExpeditionCrypt.DEEP_MAP[z][x]==".":continue
			elif ExpeditionDungeon.walkable(c):continue
			for dir in [Vector2i(1,0),Vector2i(-1,0),Vector2i(0,1),Vector2i(0,-1)]:
				var adjacent:Vector2i=c+dir
				if not region.has_point(adjacent) or world.grid.is_point_solid(adjacent):continue
				var n:=Vector3(dir.x,0,dir.y)
				var axis:=Vector3(-n.z,0,n.x)
				var face:=ExpeditionDungeon.cell_position(c)+n*2.0
				for row in range(6):
					var y:=float(row)*height/6.0
					var rowheight:float=height/6.0-.032
					var divisions:=3 if row%2==0 else 4
					var cursor:float=-1.98
					for j in range(divisions):
						var width:float=(3.96-cursor-1.98)/float(divisions-j)
						if j<divisions-1:width*=rng.randf_range(.83,1.14)
						var h:float=rowheight*rng.randf_range(.92,1.0)
						var center:=face+axis*(cursor+width*.5)+Vector3.UP*(y+h*.5+.013)
						cursor+=width
						var rx:float=width*.5-.014;var ry:float=h*.5
						var bevel:float=.045
						var cut:float=rng.randf_range(.04,.085)
						var corners:=PackedVector2Array([Vector2(-rx+bevel,-ry),Vector2(rx-bevel,-ry),Vector2(rx,-ry+cut),Vector2(rx,ry-cut),Vector2(rx-bevel,ry),Vector2(-rx+bevel,ry),Vector2(-rx,ry-cut),Vector2(-rx,-ry+cut)])
						var outer:=PackedVector3Array();var inner:=PackedVector3Array()
						var depth:float=rng.randf_range(.034,.083)
						var tint:=Color.WHITE.lerp(Color("#82989a"),rng.randf_range(.0,.32))
						for k in range(corners.size()):
							var p:Vector2=corners[k]
							outer.append(center+axis*p.x+Vector3.UP*p.y+n*.006)
							var sk:=Vector2(p.x*(1.0-.055/maxf(.2,rx)),p.y*.86)
							inner.append(center+axis*sk.x+Vector3.UP*sk.y+n*depth)
						var uv:=PackedVector2Array()
						for p in corners:uv.append(Vector2((center-face).dot(axis)*.26+p.x*.26+.5,1.0-(center.y+p.y)/height))
						polygon(st,inner,n,tint,uv)
						blocks+=1
						for k in range(8):
							var l:=(k+1)%8
							var slope:Vector3=n+(outer[k]-center).normalized()*.75
							polygon(st,PackedVector3Array([outer[k],outer[l],inner[l],inner[k]]),slope,tint.darkened(.16),PackedVector2Array([uv[k],uv[l],uv[l]+Vector2(.01,.05),uv[k]+Vector2(.01,.05)]))
	if blocks==0:return
	st.generate_tangents()
	var mat:=stone.duplicate() as StandardMaterial3D
	mat.albedo_color=Color("#b7bab0")
	mat.vertex_color_use_as_albedo=true
	mat.uv1_scale=Vector3(1.0,1.10,1)
	mesh_material(mat,world,st,"BeveledMasonryRelief")

static func append_branch(st:SurfaceTool,a:Vector3,b:Vector3,ra:float,rb:float,seed:float)->void:
	var direction:Vector3=(b-a).normalized()
	var side:Vector3=direction.cross(Vector3.FORWARD).normalized()
	if side.length_squared()<.3:side=direction.cross(Vector3.RIGHT).normalized()
	var other:Vector3=direction.cross(side).normalized()
	const N:=9
	for i in range(N):
		var rad:=float(i)*TAU/N;var next:=float(i+1)*TAU/N
		var axis:=side*cos(rad)+other*sin(rad)
		var axis2:=side*cos(next)+other*sin(next)
		var bark1:=1.0+.12*sin(rad*4+seed)
		var bark2:=1.0+.12*sin(next*4+seed)
		polygon(st,PackedVector3Array([a+axis*ra*bark1,b+axis*rb*bark1,b+axis2*rb*bark2,a+axis2*ra*bark2]),(axis+axis2).normalized(),Color.WHITE,
			PackedVector2Array([Vector2(float(i)/N,0),Vector2(float(i)/N,(b-a).length()*.7),Vector2(float(i+1)/N,(b-a).length()*.7),Vector2(float(i+1)/N,0)]))

static func leaf(st:SurfaceTool,origin:Vector3,length:float,width:float,direction:Vector3,tint:Color)->void:
	var f:=direction.normalized()
	var across:=f.cross(Vector3.UP).normalized()
	if across.length_squared()<.1:across=Vector3.RIGHT
	var bend:=across.cross(f).normalized()
	var tip:=origin+f*length+Vector3.UP*length*.04
	var mid:=origin+f*length*.48
	var ridge:=mid+bend*width*.24
	var l:=mid+across*width
	var r:=mid-across*width
	polygon(st,PackedVector3Array([origin,l,ridge]),bend,tint.darkened(.07))
	polygon(st,PackedVector3Array([l,tip,ridge]),bend,tint)
	polygon(st,PackedVector3Array([origin,ridge,r]),bend,tint.lightened(.05))
	polygon(st,PackedVector3Array([r,ridge,tip]),bend,tint.lightened(.08))

static func leaf_cloud(st:SurfaceTool,rng:RandomNumberGenerator,center:Vector3,radius:float,count:int,pine:bool=false,snow:bool=false)->void:
	# Pointed, curled leaves with colour variation. Irregular real geometry,
	# not spheres nor billboard trees. Larger outer cards form canopy edge.
	for i in range(count):
		var theta:=rng.randf_range(0,TAU);var z:=rng.randf_range(-1,1)
		var dist:=pow(rng.randf(),.44)*radius
		var pos:=center+Vector3(cos(theta)*sqrt(1.0-z*z)*dist,z*dist*.7,sin(theta)*sqrt(1.0-z*z)*dist)
		var color:=Color("#35594a").lerp(Color("#92ad72"),rng.randf_range(.0,.9)) if pine else Color("#355c2c").lerp(Color("#a0b45d"),rng.randf_range(.02,.92))
		if snow and z>.3 and rng.randf()<.46:color=Color("#d1e0e3").lerp(Color("#9fb8ba"),rng.randf_range(0,.35))
		var direction:=Vector3(rng.randf_range(-1,1),rng.randf_range(-.5,.4),rng.randf_range(-1,1))
		var length:=rng.randf_range(.32,.61) if pine else rng.randf_range(.26,.56)
		var width:=length*rng.randf_range(.115,.19) if pine else length*rng.randf_range(.24,.40)
		leaf(st,pos,length,width,direction,color)

static func tree(root:Node3D,h:float,wood:StandardMaterial3D,seed_value:int,pine:bool=false)->void:
	var rng:=RandomNumberGenerator.new();rng.seed=seed_value
	var trunks:=SurfaceTool.new();trunks.begin(Mesh.PRIMITIVE_TRIANGLES)
	var greens:=SurfaceTool.new();greens.begin(Mesh.PRIMITIVE_TRIANGLES)
	var radius:=h*.076
	var lean:=Vector3(rng.randf_range(-.24,.24),0,rng.randf_range(-.23,.23))
	var stem:=[Vector3.ZERO,Vector3(0,h*.22,0),Vector3(lean.x,h*.57,lean.z),Vector3(lean.x*1.8,h*.87,lean.z*.85),Vector3(lean.x*2.5,h,lean.z)]
	for i in range(4):
		var ra:float=radius*pow(1.0-float(i)/4.3,.8)
		var rb:float=radius*pow(1.0-float(i+1)/4.3,.8)
		append_branch(trunks,stem[i],stem[i+1],ra,rb,float(i)*.27)
	for i in range(6):
		var ang:=TAU*float(i)/6+rng.randf_range(-.3,.3)
		var foot:=Vector3(cos(ang)*radius*2.6,.03,sin(ang)*radius*2.6)
		append_branch(trunks,Vector3(0,radius*.85,0),foot,radius*.53,.035,float(i))
	if pine:
		for row in range(5):
			var height:=h*(.36+float(row)*.13)
			var spread:float=h*.315*(1.0-float(row)*.16)
			for branch_idx in range(5):
				var a:=TAU*float(branch_idx)/5+float(row)*.57
				var start:=Vector3(lean.x*.6,height,lean.z*.6)
				var middle:=start+Vector3(cos(a)*spread*.72,-spread*.14,sin(a)*spread*.72)
				var end:=start+Vector3(cos(a)*spread,-spread*.28,sin(a)*spread)
				append_branch(trunks,start,middle,radius*.30*(1-float(row)*.11),radius*.13,a)
				append_branch(trunks,middle,end,radius*.13,.012,a)
				for k in range(3):
					var t:float=.35+float(k)*.29
					var clump:=start.lerp(end,t)+Vector3.UP*.15
					leaf_cloud(greens,rng,clump,spread*.38,12,true,row>1)
		leaf_cloud(greens,rng,Vector3(lean.x*2.4,h-.15,lean.z),h*.14,55,true,true)
	else:
		for i in range(7):
			var a:=TAU*float(i)/7+rng.randf_range(-.32,.32)
			var start:=Vector3(lean.x,h*(.50+rng.randf_range(0,.18)),lean.z)
			var length:=h*rng.randf_range(.20,.32)
			var mid:=start+Vector3(cos(a)*length*.56,length*.51,sin(a)*length*.56)
			var end:=start+Vector3(cos(a)*length,length*rng.randf_range(.80,1.10),sin(a)*length)
			append_branch(trunks,start,mid,radius*.52,radius*.25,float(i))
			append_branch(trunks,mid,end,radius*.25,.028,float(i))
			for j in [-1,1]:
				var angle:=a+float(j)*.70
				var twig:=mid+Vector3(cos(angle)*length*.73,length*.38,sin(angle)*length*.73)
				append_branch(trunks,mid,twig,radius*.18,.018,float(i+j))
				leaf_cloud(greens,rng,twig,h*.14,42)
			leaf_cloud(greens,rng,end,h*.205,76)
		leaf_cloud(greens,rng,Vector3(lean.x*1.8,h*.94,lean.z),h*.24,112)
	trunks.generate_tangents()
	var bark:=wood.duplicate() as StandardMaterial3D
	bark.albedo_color=Color("#8b7662")
	mesh_material(bark,root,trunks,"GnarlyTrunkAndBranches")
	var mat:=StandardMaterial3D.new();mat.albedo_color=Color("#b2cc91") if not pine else Color("#b0c9bb")
	mat.vertex_color_use_as_albedo=true;mat.vertex_color_is_srgb=true;mat.cull_mode=BaseMaterial3D.CULL_DISABLED
	mat.roughness=.92
	var leaves:=mesh_material(mat,root,greens,"ShapedLeafCanopy")
	# Leaf canopy still receives light. Limiting detailed foliage's shadow
	# casting helps mobile/WebGL; trunk remains a genuine occluder.
	leaves.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_ON

static func mountain(parent:Node3D,center:Vector3,radius:float,height:float,seed_value:int,snow:bool)->void:
	var rng:=RandomNumberGenerator.new();rng.seed=seed_value
	const N:=18
	var rim:Array[Vector3]=[]
	var profile:Array[float]=[]
	for i in range(N):
		profile.append(rng.randf_range(.73,1.18))
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var prev:=PackedVector3Array()
	for row in range(6):
		var t:=float(row)/5
		var radial:=pow(1.0-t,.78)*radius
		var ring:=PackedVector3Array()
		for i in range(N):
			var angle:=float(i)*TAU/N
			var ratio:float=profile[i]*(.94+.10*sin(angle*3.0+row))
			ring.append(Vector3(cos(angle)*radial*ratio+t*t*radius*.14,height*t+sin(angle*5.0+row)*height*.055*(1-t),sin(angle)*radial*ratio*.83-t*t*radius*.12))
		if row>0:
			for i in range(N):
				var j:=(i+1)%N
				var normal:=Vector3(prev[i].x+prev[j].x,radius*.60,prev[i].z+prev[j].z).normalized()
				var tint:=Color("#596c62").lerp(Color("#899182"),rng.randf_range(.08,.84)) if not snow else Color("#6a747a").lerp(Color("#9ba7ae"),rng.randf_range(.03,.85))
				if snow and row>=4:tint=tint.lerp(Color("#d1dce0"),.72 if row==4 else .94)
				polygon(st,PackedVector3Array([prev[i],prev[j],ring[j],ring[i]]),normal,tint)
		prev=ring
	var mat:=StandardMaterial3D.new();mat.vertex_color_use_as_albedo=true;mat.roughness=.98
	var model:=mesh_material(mat,parent,st,"DistantRockRidge")
	model.position=center;model.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

static func circular_loft(parent:Node3D,profile:Array,mat:Material,label:String)->MeshInstance3D:
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	const N:=32
	for row in range(profile.size()-1):
		var a:Vector2=profile[row];var b:Vector2=profile[row+1]
		for i in range(N):
			var x:=TAU*float(i)/N;var y:=TAU*float(i+1)/N
			var p:=Vector3(cos(x),0,sin(x));var q:=Vector3(cos(y),0,sin(y))
			var n:=Vector3((p.x+q.x)*(b.y-a.y),a.x-b.x,(p.z+q.z)*(b.y-a.y)).normalized()
			if n.length_squared()<.1:n=Vector3.UP
			polygon(st,PackedVector3Array([p*a.x+Vector3.UP*a.y,q*a.x+Vector3.UP*a.y,q*b.x+Vector3.UP*b.y,p*b.x+Vector3.UP*b.y]),n,Color.WHITE,
				PackedVector2Array([Vector2(float(i)/N*4,a.y),Vector2(float(i+1)/N*4,a.y),Vector2(float(i+1)/N*4,b.y),Vector2(float(i)/N*4,b.y)]))
	st.generate_tangents();return mesh_material(mat,parent,st,label)

static func water_material()->ShaderMaterial:
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode cull_disabled;
		varying vec3 wp;
		void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;}
		void fragment(){
			float w=sin(wp.x*8.6+wp.z*6.4-TIME*3.1)*.5+.5;
			float b=sin(wp.z*18.0-wp.x*3.8+TIME*3.7)*.5+.5;
			float c=sin(wp.x*27.0+wp.z*21.0-TIME*1.17)*.5+.5;
			ALBEDO=mix(vec3(.07,.22,.28),vec3(.36,.58,.60),w*.47+b*.18+c*.06);
			ROUGHNESS=.20;METALLIC=.17;SPECULAR=.65;
			NORMAL_MAP=vec3(.5+(b-.5)*.24,.5+(w-.5)*.25,.97);NORMAL_MAP_DEPTH=.8;}
	"""
	var mat:=ShaderMaterial.new();mat.shader=shader
	return mat

static func fountain(root:Node3D,stone:StandardMaterial3D)->void:
	# The original square blocker remains (hidden) for movement tests.
	var body:=MeshFactory.solid_box(root,Vector3(2.55,.52,2.55),Vector3(0,.26,0),stone)
	body.get_child(0).hide()
	var profile:=[Vector2(1.30,.025),Vector2(1.31,.13),Vector2(1.21,.17),Vector2(1.23,.39),Vector2(1.35,.49),Vector2(1.35,.60),Vector2(1.24,.65),Vector2(1.12,.60),Vector2(1.10,.50),Vector2(.92,.22),Vector2(.22,.19)]
	circular_loft(root,profile,stone,"CarvedBasin")
	var water:=water_material()
	MeshFactory.cylinder(root,1.12,1.12,.024,Vector3(0,.48,0),water)
	circular_loft(root,[Vector2(.43,.17),Vector2(.43,.31),Vector2(.29,.50),Vector2(.20,.66),Vector2(.22,1.08),Vector2(.34,1.27),Vector2(.34,1.42),Vector2(.51,1.47),Vector2(.73,1.62),Vector2(.75,1.73),Vector2(.67,1.78),Vector2(.52,1.68),Vector2(.20,1.50)],stone,"ScallopedFountainColumn")
	MeshFactory.cylinder(root,.57,.57,.02,Vector3(0,1.69,0),water)
	var jets:=SurfaceTool.new();jets.begin(Mesh.PRIMITIVE_TRIANGLES)
	for i in range(7):
		var angle:=float(i)*TAU/7
		var path:=PackedVector3Array()
		for j in range(17):
			var t:=float(j)/16
			var radial:=.16+t*.87
			path.append(Vector3(cos(angle)*radial,1.90+sin(t*PI)*.18-1.43*t*t,sin(angle)*radial))
		ExpeditionChestModel.tube(jets,path,.0145)
	mesh_material(water,root,jets,"FallingWaterJets").cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

static func flame(parent:Node3D,p:Vector3,height:float,radius:float)->void:
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var profile:=[Vector2(.55,0),Vector2(1.0,.22),Vector2(.82,.43),Vector2(.43,.7),Vector2(.18,.88),Vector2(.0,1.0)]
	const N:=12
	for j in range(profile.size()-1):
		for i in range(N):
			var a:=TAU*float(i)/N;var b:=TAU*float(i+1)/N
			var x:=Vector3(cos(a),0,sin(a));var y:=Vector3(cos(b),0,sin(b))
			var r:Vector2=profile[j];var s:Vector2=profile[j+1]
			var va:=x*r.x*radius+Vector3.UP*r.y*height
			var vb:=y*r.x*radius+Vector3.UP*r.y*height
			var vc:=y*s.x*radius+Vector3.UP*s.y*height
			var vd:=x*s.x*radius+Vector3.UP*s.y*height
			polygon(st,PackedVector3Array([va,vb,vc,vd]),(x+y).normalized(),Color.WHITE,PackedVector2Array([Vector2(float(i)/N,r.y),Vector2(float(i+1)/N,r.y),Vector2(float(i+1)/N,s.y),Vector2(float(i)/N,s.y)]))
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode unshaded,cull_disabled,blend_add,depth_draw_never,shadows_disabled;
		void vertex(){float f=UV.y; VERTEX.x+=sin(TIME*9.0+f*6.0)*f*f*.056;VERTEX.z+=cos(TIME*7.7+f*3.0)*f*f*.041;}
		void fragment(){float h=UV.y;vec3 hot=vec3(1.0,.86,.37);vec3 tip=vec3(.88,.16,.022);
			ALBEDO=mix(hot,tip,smoothstep(.18,1.,h));ALPHA=(1.-h*.70)*.86;}
	"""
	var mat:=ShaderMaterial.new();mat.shader=shader
	var instance:=mesh_material(mat,parent,st,"AnimatedFlame")
	instance.position=p;instance.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
