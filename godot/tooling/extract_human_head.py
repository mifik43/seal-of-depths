import numpy as np
from pathlib import Path
import sys
src=Path(sys.argv[1])
out=Path(__file__).resolve().parents[1] / 'assets' / 'character-head-hm08.obj'
v=[]; vt=[]; faces=[]; g=''
for l in src.open():
 p=l.split()
 if not p:continue
 if p[0]=='v':v.append(list(map(float,p[1:4])))
 elif p[0]=='vt':vt.append(list(map(float,p[1:3])))
 elif p[0]=='g':g=p[1]
 elif p[0]=='f' and g=='body':faces.append([tuple(int(i)-1 for i in item.split('/')[:2]) for item in p[1:]])
v=np.asarray(v)
faces=[f for f in faces if all(v[i,1]>6.0 for i,j in f)]
used=sorted({i for f in faces for i,j in f}); used_uv=sorted({j for f in faces for i,j in f})
mapping={i:k+1 for k,i in enumerate(used)}; uvmapping={i:k+1 for k,i in enumerate(used_uv)}
pts=v.copy(); pts[:,0]*=.115; pts[:,1]=(pts[:,1]-7.24)*.115; pts[:,2]=-(pts[:,2]-.64)*.115
normals=np.zeros_like(pts)
for f in faces:
 # reverse orientation after reflect Z
 ii=[i for i,j in f][::-1]
 n=np.cross(pts[ii[1]]-pts[ii[0]],pts[ii[2]]-pts[ii[0]])
 for i in ii:normals[i]+=n
normals/=np.maximum(np.linalg.norm(normals,axis=1)[:,None],1e-12)
with out.open('w') as w:
 w.write('# Derived head-only anatomy from MakeHuman hm08 basemesh (CC0), 2020.\n# Source and terms: https://github.com/makehumancommunity/makehuman/blob/master/LICENSE.ASSETS.md\n# Modified for Seal of Depths: neck cut, scale and orientation, recalculated normals.\no HumanHead\n')
 for i in used:w.write('v %.6f %.6f %.6f\n'%tuple(pts[i]))
 for j in used_uv:w.write('vt %.6f %.6f\n'%tuple(vt[j]))
 for i in used:w.write('vn %.6f %.6f %.6f\n'%tuple(normals[i]))
 w.write('s 1\n')
 for f in faces:w.write('f '+' '.join(f'{mapping[i]}/{uvmapping[j]}/{mapping[i]}' for i,j in reversed(f))+'\n')
print(out, len(used),len(faces))
