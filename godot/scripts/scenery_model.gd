class_name ExpeditionScenery
extends RefCounted
## Low-cost authored procedural geometry for the familiar regions. No new
## collision or quest nodes: rock relief is millimetres/centimetres deep;
## trails and plants use existing navigation and terrain profiles.
const GRASS_TEX:=preload("res://assets/terrain-grass.webp")
const GRASS_NORMAL:=preload("res://assets/normal-grass.webp")
const GRASS_ROUGHNESS:=preload("res://assets/roughness-grass.webp")
const ROCK_TEX:=preload("res://assets/material-stone-v1.webp")
const BROADLEAF_TEX:=preload("res://assets/foliage-broadleaf.webp")
const PINE_TEX:=preload("res://assets/foliage-pine.webp")
static var cached_contact:ShaderMaterial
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
			float a=n(world_pos.xz*.10);float b=n(world_pos.xz*.9);float macro=n(world_pos.xz*.032);
			vec3 leaf=texture(ground_color,uv).rgb;
			vec3 soil=leaf*vec3(1.09,.98,.89);
			ALBEDO=mix(leaf*vec3(.90,1.09,.86),soil,smoothstep(.26,.76,a+b*.24))*(.74+.38*a+.12*b)*(.79+.44*macro);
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
			NORMAL_MAP=vec3(.5+sin(f.x*6.28318)*.14,.5+cos(f.y*6.28318)*.16,.96);NORMAL_MAP_DEPTH=.65;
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
						var tint:=Color.WHITE.lerp(Color("#809496"),rng.randf_range(.0,.31))
						if row==0:tint=tint.darkened(.24)
						elif row==1:tint=tint.darkened(.07)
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

static func sprig_card(st:SurfaceTool,origin:Vector3,length:float,width:float,direction:Vector3,angle:float,tint:Color)->void:
	# Several detailed, alpha-cutout leaves on a stalk; each bent card is
	# oriented in actual 3D space, not billboarding toward the player.
	var f:=direction.normalized()
	var across:=f.cross(Vector3.UP).normalized()
	if across.length_squared()<.1:across=Vector3.RIGHT
	across=across.rotated(f,angle)
	var bend:=across.cross(f).normalized()
	var tip:=origin+f*length+Vector3.UP*length*.045
	var left:=origin-across*width*.5
	var right:=origin+across*width*.5
	var upper_left:=tip-across*width*.5
	var upper_right:=tip+across*width*.5
	var ridge:=origin+f*length*.51+bend*width*.10
	polygon(st,PackedVector3Array([left,right,ridge]),bend,tint,PackedVector2Array([Vector2(0,1),Vector2(1,1),Vector2(.5,.5)]))
	polygon(st,PackedVector3Array([right,upper_right,ridge]),bend,tint,PackedVector2Array([Vector2(1,1),Vector2(1,0),Vector2(.5,.5)]))
	polygon(st,PackedVector3Array([upper_right,upper_left,ridge]),bend,tint,PackedVector2Array([Vector2(1,0),Vector2(0,0),Vector2(.5,.5)]))
	polygon(st,PackedVector3Array([upper_left,left,ridge]),bend,tint,PackedVector2Array([Vector2(0,0),Vector2(0,1),Vector2(.5,.5)]))

static func leaf_cloud(st:SurfaceTool,rng:RandomNumberGenerator,center:Vector3,radius:float,count:int,pine:bool=false,snow:bool=false)->void:
	# One card contains a complete original botanical sprig with multiple
	# veined leaf blades or needle bunches. Density increases the natural
	# contour while triangles and drawcalls fall compared with separate
	# oversized diamond-shaped leaves.
	var cards:=maxi(6,roundi(count*(.68 if pine else .53)))
	for i in range(cards):
		var theta:=rng.randf_range(0,TAU);var z:=rng.randf_range(-1,1)
		var dist:=pow(rng.randf(),.34)*radius
		var pos:=center+Vector3(cos(theta)*sqrt(1.0-z*z)*dist,z*dist*.70,sin(theta)*sqrt(1.0-z*z)*dist)
		var tint:=Color("#c1cead").lerp(Color("#fff7e2"),rng.randf_range(.15,.95))
		if pine:tint=Color("#b7c8c0").lerp(Color("#f4f4e3"),rng.randf())
		if snow and z>.3 and rng.randf()<.4:tint=Color("#d8e6e5")
		var direction:=Vector3(rng.randf_range(-1,1),rng.randf_range(-.65,.45),rng.randf_range(-1,1))
		if pine:
			direction=Vector3(pos.x*.8+direction.x*.8,direction.y*.4-.20,pos.z*.8+direction.z*.8)
		var length:=rng.randf_range(.36,.73) if pine else rng.randf_range(.43,.75)
		var width:=length*rng.randf_range(.60,.82)
		sprig_card(st,pos-direction.normalized()*length*.20,length,width,direction,rng.randf_range(-1.25,1.25),tint)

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
	bark.albedo_color=Color("#9c8067")
	bark.uv1_scale=Vector3(1.4,1.6,1)
	bark.normal_scale=1.02
	mesh_material(bark,root,trunks,"GnarlyTrunkAndBranches")
	var mat:=StandardMaterial3D.new();mat.albedo_color=Color("#e6f0da")
	mat.albedo_texture=PINE_TEX if pine else BROADLEAF_TEX
	mat.vertex_color_use_as_albedo=true;mat.vertex_color_is_srgb=true;mat.cull_mode=BaseMaterial3D.CULL_DISABLED
	mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA_SCISSOR
	mat.alpha_scissor_threshold=.43
	mat.roughness=.89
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

static func natural_trail()->ShaderMaterial:
	# Faded dirt tracks follow physical terrain, with irregular grass
	# shoulders instead of hovering wooden/stone-textured rectangles.
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode cull_disabled,blend_mix,depth_draw_never;
		uniform sampler2D ground_detail : source_color, filter_linear_mipmap, repeat_enable;
		varying vec3 wp;
		float h(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
		float n(vec2 p){vec2 i=floor(p);vec2 f=fract(p);f=f*f*(3.0-2.0*f);return mix(mix(h(i),h(i+vec2(1,0)),f.x),mix(h(i+vec2(0,1)),h(i+vec2(1,1)),f.x),f.y);}
		void vertex(){wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;}
		void fragment(){
			vec3 gravel=texture(ground_detail,wp.xz*.60).rgb;
			float dirt=n(wp.xz*4.);float broad=n(wp.xz*.35);
			vec3 earth=mix(vec3(.26,.17,.095),vec3(.55,.41,.26),dirt*.58+broad*.42);
			float tracks=1.-abs(abs(UV.x-.5)-.20)*3.1;
			ALBEDO=(earth*.73+gravel*.27)*(.91+.12*clamp(tracks,0.,1.));
			float edge=min(UV.x,1.-UV.x);
			ALPHA=smoothstep(.04,.23,edge+(n(wp.xz*5.)-.5)*.11);
			ROUGHNESS=.96;
		}
	"""
	var mat:=ShaderMaterial.new();mat.shader=shader
	mat.set_shader_parameter("ground_detail",GRASS_TEX)
	return mat

static func contact_material()->ShaderMaterial:
	if cached_contact!=null:return cached_contact
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode unshaded,blend_mix,depth_draw_never,cull_disabled,shadows_disabled;
		void fragment(){
			float r=length((UV-.5)*2.);
			ALBEDO=vec3(.068,.073,.065);
			ALPHA=(1.-smoothstep(.20,1.,r))*.35;
		}
	"""
	cached_contact=ShaderMaterial.new();cached_contact.shader=shader
	return cached_contact

static func contact(root:Node3D,world:ExpeditionDungeon,pos:Vector3,radius:float,stretch:float=1.0)->void:
	# A tiny local ambient-occlusion patch conforms to the real ground.
	# Particularly useful on compatibility WebGL, where screen-space AO
	# isn't available. It is not a collider and goes away with its prop.
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	const N:=4
	for z in range(N):
		for x in range(N):
			var pts:=PackedVector3Array();var uvs:=PackedVector2Array()
			for offset in [Vector2(0,0),Vector2(1,0),Vector2(1,1),Vector2(0,1)]:
				var uv:Vector2=(Vector2(x,z)+offset)/N
				var sample:=pos+Vector3((uv.x-.5)*radius*2,0,(uv.y-.5)*radius*2*stretch)
				sample.y=world.ground_height(sample)+.025
				pts.append(sample-pos);uvs.append(uv)
			polygon(st,pts,Vector3.UP,Color.WHITE,uvs)
	var instance:=mesh_material(contact_material(),root,st,"SoftContactOcclusion"+str(root.get_child_count()))
	instance.position=pos if root==world else Vector3.ZERO
	instance.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

static func floor_relief(world:ExpeditionDungeon,floor_mat:StandardMaterial3D)->void:
	# Coarse worn flagstones actually have raised faces and chipped bevels.
	# Their height remains below 4cm, leaving collision/progression as before.
	# Batch the whole room layer to a single draw call.
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rng:=RandomNumberGenerator.new();rng.seed=712443+world.grid.region.size.x
	var region:=world.grid.region
	var stones:=0
	var wet:Array[Vector3]=[]
	var rubble:Array[Vector3]=[]
	for z in range(region.position.y,region.end.y):
		for x in range(region.position.x,region.end.x):
			var c:=Vector2i(x,z)
			var walkable:bool=ExpeditionCrypt.DEEP_MAP[z][x]=="." if world is ExpeditionCrypt else ExpeditionDungeon.walkable(c)
			if not walkable:continue
			var center:=ExpeditionDungeon.cell_position(c)
			var edge:=0
			for i in range(3):
				for j in range(4):
					var loc:=center+Vector3(-1.333+float(i)*1.333,0,-1.5+float(j))
					var sx:=.638;var sz:=.477
					var h:=rng.randf_range(.017,.039)
					var bevel:=rng.randf_range(.045,.085)
					var top_y:=h
					var points:=PackedVector2Array([Vector2(-sx+bevel,-sz),Vector2(sx-bevel,-sz),Vector2(sx,-sz+bevel),Vector2(sx,sz-bevel),Vector2(sx-bevel,sz),Vector2(-sx+bevel,sz),Vector2(-sx,sz-bevel),Vector2(-sx,-sz+bevel)])
					var inner:=PackedVector3Array();var outer:=PackedVector3Array()
					var uv:=PackedVector2Array()
					for p in points:
						var outp:=loc+Vector3(p.x,.006,p.y)
						outer.append(outp)
						inner.append(loc+Vector3(p.x*.91,top_y,p.y*.90))
						uv.append(Vector2(outp.x*.22,outp.z*.22))
					var tint:=Color.WHITE.lerp(Color("#75938a"),rng.randf_range(.02,.38))
					var rim:=false
					for d in [Vector2i(-1,0),Vector2i(1,0),Vector2i(0,-1),Vector2i(0,1)]:
						if not region.has_point(c+d) or world.grid.is_point_solid(c+d):
							if (d.x==-1 and i==0) or (d.x==1 and i==2) or (d.y==-1 and j==0) or (d.y==1 and j==3):rim=true
					if rim:tint=tint.darkened(.19);edge+=1
					polygon(st,inner,Vector3.UP,tint,uv)
					for k in range(8):
						var l:=(k+1)%8
						var n:Vector3=Vector3.UP+(outer[k]-loc).normalized()*.9
						polygon(st,PackedVector3Array([outer[k],outer[l],inner[l],inner[k]]),n,tint.darkened(.20),PackedVector2Array([uv[k],uv[l],uv[l]+Vector2(.01,.01),uv[k]+Vector2(.01,.01)]))
					stones+=1
			if edge>0:
				if rng.randf()<.11 and wet.size()<20:wet.append(center+Vector3(.32,.048,-.18))
				for dir in [Vector2i(-1,0),Vector2i(1,0),Vector2i(0,-1),Vector2i(0,1)]:
					if region.has_point(c+dir) and world.grid.is_point_solid(c+dir) and rng.randf()<.21 and rubble.size()<35:
						rubble.append(center+Vector3(dir.x*1.72,.035,dir.y*1.72))
	if stones==0:return
	st.generate_tangents()
	var mat:=floor_mat.duplicate() as StandardMaterial3D
	mat.uv1_scale=Vector3.ONE;mat.vertex_color_use_as_albedo=true
	mat.albedo_color=Color("#b3beb6")
	mesh_material(mat,world,st,"WornFlagstoneFloor")
	# Flat, sparse damp areas and small loose fragments in wall margins.
	var water:=water_material()
	var puddles:=SurfaceTool.new();puddles.begin(Mesh.PRIMITIVE_TRIANGLES)
	for p in wet:
		var radius:=rng.randf_range(.23,.66)
		for j in range(14):
			var a:=float(j)*TAU/14;var b:=float(j+1)*TAU/14
			var r0:=radius*(.76+.18*sin(float(j)*1.8))
			var r1:=radius*(.76+.18*sin(float(j+1)*1.8))
			var q:=p+Vector3(cos(a)*r0,0,sin(a)*r0*.72)
			var q1:=p+Vector3(cos(b)*r1,0,sin(b)*r1*.72)
			polygon(puddles,PackedVector3Array([p,q,q1]),Vector3.UP,Color.WHITE,PackedVector2Array([Vector2(.5,.5),Vector2(cos(a)*.5+.5,sin(a)*.5+.5),Vector2(cos(b)*.5+.5,sin(b)*.5+.5)]))
	if not wet.is_empty():
		mesh_material(water,world,puddles,"DampStonePuddles").cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var small:=MeshFactory.pivot(world);small.name="WallMarginRubble"
	for i in range(rubble.size()):
		var p:Vector3=rubble[i]
		var size:=rng.randf_range(.048,.15)
		MeshFactory.rugged_rock(small,size,p+Vector3(0,size*.35,0),floor_mat,Vector3(1.4,.48,.8),i+712)
	MeshFactory.merge_visuals(small)

static func grass_mesh()->ArrayMesh:
	# Multimesh uses a tuft of curved narrow blades rather than one prism.
	# One atlas-free low-poly tuft = 12 crossed curved triangles.
	var st:=SurfaceTool.new();st.begin(Mesh.PRIMITIVE_TRIANGLES)
	var rng:=RandomNumberGenerator.new();rng.seed=8842
	for i in range(6):
		var a:=rng.randf_range(0,TAU)
		var side:=Vector3(cos(a),0,sin(a))
		var direction:=Vector3(-sin(a),0,cos(a))
		var base:=side*rng.randf_range(.015,.070)
		var h:=rng.randf_range(.27,.44)
		var mid:=base+Vector3.UP*h*.48+direction*.06
		var tip:=base+Vector3.UP*h+direction*.14
		polygon(st,PackedVector3Array([base-side*.021,base+side*.021,mid+side*.014,mid-side*.014]),direction,Color("#5a813e"))
		polygon(st,PackedVector3Array([mid-side*.014,mid+side*.014,tip]),direction,Color("#77994c"))
	return st.commit()

static func grass_material()->ShaderMaterial:
	var shader:=Shader.new()
	shader.code="""shader_type spatial;
		render_mode cull_disabled;
		varying vec3 wp;
		void vertex(){
			wp=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;
			float h=max(0.,VERTEX.y);
			float bend=sin(TIME*1.75+wp.x*.7+wp.z*.43)+sin(TIME*2.7+wp.z*.61)*.37;
			VERTEX.x+=bend*h*h*.32;VERTEX.z+=cos(TIME*1.35+wp.x*.6)*h*h*.16;
		}
		void fragment(){ALBEDO=COLOR.rgb;ROUGHNESS=.96;}
	"""
	var mat:=ShaderMaterial.new();mat.shader=shader
	return mat
