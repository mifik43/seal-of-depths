class_name ExpeditionGateArt
extends RefCounted
## Two independently hinged leaves, opening in the plane of the floor.
## The static closed collider stays in the gate opening; the open leaves rest
## along the physical jambs, instead of being moved above the arch.
static func build_pair(parent:Node3D,width:float,height:float,metal:Material,wood:Material,solid:bool)->Array[Node3D]:
	var leaves:Array[Node3D]=[]
	for side in [-1,1]:
		var inner_width:=width*.5-.035
		var hinge:=MeshFactory.pivot(parent,Vector3(side*width*.5,0,0))
		hinge.name="GateHingeLeft" if side<0 else "GateHingeRight"
		var leaf:=MeshFactory.pivot(hinge,Vector3(-side*inner_width*.5,0,0))
		leaf.name="GateLeaf"
		if solid:
			# Actual individual oak planks and bevel seams with iron bracing.
			var plank_count:int=6
			var plank_w:=inner_width/float(plank_count)
			for i in range(plank_count):
				var x:float=-inner_width*.5+(float(i)+.5)*plank_w
				MeshFactory.box(leaf,Vector3(plank_w-.014,height-.08,.21),Vector3(x,height*.5,0),wood)
			for y in [.24,height*.51,height-.24]:
				MeshFactory.box(leaf,Vector3(inner_width,.14,.275),Vector3(0,y,0),metal)
				for i in range(plank_count):
					for z in [-.147,.147]:
						MeshFactory.sphere(leaf,.034,Vector3(-inner_width*.5+(i+.5)*plank_w,y,z),metal)
			for x in [-inner_width*.5+.07,inner_width*.5-.07]:
				MeshFactory.box(leaf,Vector3(.095,height-.04,.27),Vector3(x,height*.5,0),metal)
			for z in [-.17,.17]:
				MeshFactory.sphere(leaf,.072,Vector3(-side*(inner_width*.5-.18),height*.48,z),metal)
		else:
			for i in range(5):
				var x:float=-inner_width*.5+.11+float(i)*(inner_width-.22)/4.0
				MeshFactory.box(leaf,Vector3(.13,height-.29,.14),Vector3(x,(height-.29)*.5,0),metal)
				MeshFactory.cylinder(leaf,0,.088,.23,Vector3(x,height-.175,0),metal)
			for y in [.20,height*.50,height-.34]:
				MeshFactory.box(leaf,Vector3(inner_width,.15,.17),Vector3(0,y,0),metal)
		# Three hinge barrels are fixed exactly at the real side of the door.
		for y in [.35,height*.49,height-.36]:
			MeshFactory.cylinder(hinge,.09,.09,.29,Vector3(0,y,0),metal)
			MeshFactory.box(hinge,Vector3(.27,.105,.18),Vector3(-side*.115,y,0),metal)
		leaves.append(hinge)
	return leaves

static func open_pair(leaves:Array[Node3D],animated:bool=true)->void:
	for i in range(leaves.size()):
		var h:=leaves[i]
		var angle:float=PI*.5 if i==0 else -PI*.5
		if animated:h.create_tween().tween_property(h,"rotation:y",angle,.86).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_IN_OUT)
		else:h.rotation.y=angle
