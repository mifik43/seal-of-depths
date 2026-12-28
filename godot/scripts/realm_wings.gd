class_name ExpeditionRealmWings
extends RefCounted
## Feather vanes have thickness, tapered shafts and layered geometry.
static func build(parent:Node3D)->Node3D:
	var root:=MeshFactory.pivot(parent,Vector3(0,.35,.30))
	root.name="QuestWings"
	var ivory:=MeshFactory.material(Color("#e1e9e9"),.52,.04)
	var blue:=MeshFactory.material(Color("#7fa8c3"),.46,.16)
	var gold:=MeshFactory.material(Color("#bba06a"),.36,.65)
	for side in [-1,1]:
		var wing:=MeshFactory.pivot(root,Vector3(side*.22,0,0))
		wing.name="LeftWing" if side<0 else "RightWing"
		for i in range(13):
			var t:=float(i)/12.
			var anchor:=Vector3(side*(.15+t*1.14),.28+sin(t*PI)*.5,.04+t*.24)
			var tip:=Vector3(side*(.65+t*1.72),-.62+t*.77,.12+t*.3)
			var dir:=tip-anchor
			var feather:=MeshFactory.pivot(wing,(anchor+tip)*.5)
			feather.basis=Basis(Quaternion(Vector3.UP,dir.normalized()))
			MeshFactory.sphere(feather,1.0,Vector3.ZERO,ivory if i%3!=0 else blue,Vector3(.095,dir.length()*.5,.027))
			MeshFactory.cylinder(feather,.009,.016,dir.length()*.88,Vector3(0,0,.026),gold)
		for i in range(8):
			var t:=float(i)/7.
			MeshFactory.sphere(wing,.21,Vector3(side*(.30+t*.95),.38+sin(t*PI)*.50,.08+t*.12),blue if i%3==0 else ivory,Vector3(1.4,.62,.45))
		MeshFactory.sphere(wing,.24,Vector3.ZERO,gold,Vector3(.75,1.15,.42))
	return root

static func pose(root:Node3D,clock:float,ascent:bool)->void:
	if not is_instance_valid(root):return
	for wing in root.get_children():
		var side:float=-1. if wing.name=="LeftWing" else 1.
		wing.rotation.y=side*(.35+sin(clock*(10. if ascent else 1.8))*(.65 if ascent else .08))
		wing.rotation.z=side*(.15+cos(clock*(10. if ascent else 1.8))*(.38 if ascent else .025))
