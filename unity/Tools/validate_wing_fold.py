"""Independent Blender triangle-BVH check of production host wing captures.
Run CampaignOutfit --sky-roster with SOD_WING_DUMP and SOD_WING_BODY_POSES=1,
then blender -b --python-exit-code 1 --python this.py -- <capture folder>.
The upper 32cm socket deliberately joins the feathers to the shoulder;
contacts below the socket are rejected. This is not a native Unity test.
"""
import json
from pathlib import Path
import sys
from mathutils.bvhtree import BVHTree
from mathutils import Vector


def triangles(data):
    return [f[i:i+3] for f in data['faces'] for i in range(0,len(f),3)]


def check(body, meshes):
    bv=[Vector(v) for v in body['vertices']]
    bf=triangles(body)
    cap=max(v[1] for w in meshes for v in w['vertices'])
    lower=[f for f in bf if sum(bv[v].y for v in f)/3 < cap-.32]
    bt=BVHTree.FromPolygons(bv,lower,all_triangles=True)
    vs=[]; fs=[]
    for wing in meshes:
        off=len(vs)
        vs.extend(Vector(v) for v in wing['vertices'])
        fs.extend(tuple(off+v for v in f) for f in triangles(wing))
    wt=BVHTree.FromPolygons(vs,fs,all_triangles=True)
    return len(bt.overlap(wt))


def main(root):
    root=Path(root); failures=[]; count=0; poses=0; ids=set()
    for p in sorted(root.glob('*.json')):
        if p.stem.endswith('-motion'):
            entries=json.loads(p.read_text())
            if len(entries)!=6:raise ValueError('Expected six movement snapshots '+p.stem)
            for row in entries:
                count+=1;poses+=1
                hits=check(row['body'],row['meshes'])
                if hits: failures.append((p.stem,row['frame'],hits))
        else:
            d=json.loads(p.read_text());ids.add(p.stem)
            for row in d['frames']:
                if row['frame'] not in (0,89):continue
                count+=1;hits=check(d['body'],row['meshes'])
                if hits: failures.append((p.stem,row['frame'],hits))
    if len(ids)!=22 or poses!=6*len(ids) or count!=8*len(ids):raise ValueError(f'Incomplete roster {len(ids)} / {count} / {poses}')
    print(f'Wing contact validation: {len(ids)} bodies; {count-poses} folded captures; {poses} movement captures; {len(failures)} non-socket collisions.')
    if failures:raise ValueError(f'Non-socket intersections: {failures}')

if __name__=='__main__':
    if '--' not in sys.argv:raise SystemExit('Pass wing capture directory after --')
    main(sys.argv[sys.argv.index('--')+1])
