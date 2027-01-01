"""Independent BVH validation of player/legacy wing motion captures.
Run CampaignOutfit --wing-generic-verify with SOD_GENERIC_WING_DUMP set;
then blender -b --python-exit-code 1 --python this.py -- <capture folder>.
The upper 32cm shoulder socket is intentional, all lower contacts fail.
"""
import json,sys
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree

def triangles(mesh):return [tuple(f[i:i+3]) for f in mesh['faces'] for i in range(0,len(f),3)]

def check(body,meshes):
    bv=[Vector(v) for v in body['vertices']]
    cap=max(v[1] for w in meshes for v in w['vertices'])
    lower=[f for f in triangles(body) if sum(bv[j].y for j in f)/3<cap-.32]
    bt=BVHTree.FromPolygons(bv,lower,all_triangles=True);vs=[];faces=[]
    for w in meshes:
        off=len(vs);vs.extend(Vector(v) for v in w['vertices']);faces.extend(tuple(off+j for j in f) for f in triangles(w))
    return len(bt.overlap(BVHTree.FromPolygons(vs,faces,all_triangles=True)))

def main(root):
    expected={f'wing_generic_{s}_{a}_{p}-motion' for s in range(4) for a in range(2) for p in range(2)}
    files=sorted(Path(root).glob('*-motion.json'));assert {p.stem for p in files}==expected
    failures=[];total=0
    for p in files:
        samples=json.loads(p.read_text());assert {q['frame'] for q in samples}=={0,89,100,115,145,190,220}
        for q in samples:
            total+=1;hits=check(q['body'],q['meshes'])
            if hits:failures.append((p.stem,q['frame'],hits))
    print(f'Generic wings: 16 style/armor/power fits, {total} folded/movement captures, {len(failures)} non-socket collisions.')
    if failures:raise ValueError(f'Contact failures: {failures}')

if __name__=='__main__':
    if '--' not in sys.argv:raise SystemExit('Pass wing capture directory after --')
    main(sys.argv[sys.argv.index('--')+1])
