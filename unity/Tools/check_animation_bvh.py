import sys,json,struct
from pathlib import Path
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
def read(path):
 raw=path.read_bytes();off=0;magic,=struct.unpack_from('<I',raw,off);off+=4;assert magic==0x31564c46;poses=[]
 for i in range(2):
  count,=struct.unpack_from('<I',raw,off);off+=4;assert count==9;meshes=[]
  for j in range(count):
   n,k=struct.unpack_from('<II',raw,off);off+=8
   verts=np.frombuffer(raw,'<f4',n*3,off).reshape(-1,3).copy();off+=n*12
   faces=np.frombuffer(raw,'<i4',k,off).reshape(-1,3).copy();off+=k*4
   meshes.append((verts,faces))
  poses.append(meshes)
 assert off==len(raw);return poses
def tree(v,f):return BVHTree.FromPolygons([Vector(x) for x in v],f.tolist(),all_triangles=True,epsilon=0)
def check(path):
 new,old=read(path);nv,nf=new[0];ov,of=old[0];assert np.array_equal(nf,of)
 bm=np.linalg.norm(nv-ov,axis=1)
 wm=[np.linalg.norm(n[0]-o[0],axis=1) for n,o in zip(new[1:],old[1:])]
 wing_max=max(float(d.max()) for d in wm);q90=float(np.quantile(bm,.90))
 env=min(1e-5,max(2e-7,2*max(wing_max,q90)+1e-7))
 body_new=tree(nv,nf);body_old=tree(ov,of);tri=nv[nf];area=.5*np.linalg.norm(np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]),axis=1);groups=[]
 for j,((wn,wf),(wo,wfo)) in enumerate(zip(new[1:],old[1:])):
  assert np.array_equal(wf,wfo)
  npairs=set(body_new.overlap(tree(wn,wf)));opairs=set(body_old.overlap(tree(wo,wfo)));added=npairs-opairs;removed=opairs-npairs
  motion={q:max(float(bm[nf[q[0]]].max()),float(wm[j][wf[q[1]]].max())) for q in added};meaningful={q for q,d in motion.items() if d>env};affected={q[0]for q in meaningful}
  groups.append({'group':j,'old_pairs':len(opairs),'new_pairs':len(npairs),'delta':len(npairs)-len(opairs),'raw_added':len(added),'raw_removed':len(removed),'sub_envelope_added':len(added)-len(meaningful),'meaningful_added':len(meaningful),'max_added_triangle_motion_m':max(motion.values(),default=0),'affected_body_triangle_area_upper_bound_m2':float(area[list(affected)].sum()) if affected else 0,'worst_meaningful_pair':max(meaningful,key=lambda q:motion[q]) if meaningful else None})
 return {'capture':path.stem,'body_vertex_motion_max_m':float(bm.max()),'body_vertex_motion_q90_m':q90,'wing_vertex_motion_max_m':wing_max,'numeric_envelope_m':env,'groups':groups}
def main(root,out):
 paths=sorted(Path(root).glob('*.bin'));res=[]
 for p in paths:
  res.append(check(p))
  if len(res)%10==0:print('checked',len(res),'/',len(paths),'meaningful',sum(g['meaningful_added'] for q in res for g in q['groups']),flush=True)
 g=[(q['capture'],x)for q in res for x in q['groups']]
 summary={'captures':len(res),'comparisons':len(g),'old_pairs':sum(x['old_pairs']for _,x in g),'new_pairs':sum(x['new_pairs']for _,x in g),'raw_added':sum(x['raw_added']for _,x in g),'raw_removed':sum(x['raw_removed']for _,x in g),'sub_envelope_added':sum(x['sub_envelope_added']for _,x in g),'meaningful_added':sum(x['meaningful_added']for _,x in g),'groups_with_net_increase':sum(x['delta']>0 for _,x in g),'groups_with_meaningful':sum(x['meaningful_added']>0 for _,x in g),'max_relative_wing_motion_m':max(q['wing_vertex_motion_max_m']for q in res),'max_envelope_m':max(q['numeric_envelope_m']for q in res)}
 summary['worst']=sorted(g,key=lambda p:(p[1]['meaningful_added'],p[1]['max_added_triangle_motion_m']),reverse=True)[:12]
 Path(out).write_text(json.dumps({'summary':summary,'all':res},indent=2));print(json.dumps(summary,indent=2),flush=True)
if __name__=='__main__':main(*sys.argv[sys.argv.index('--')+1:])
