"""Reproducible, original tiny MLP policies for two RPG companions.
No external data, cloud service, commercial model, or player information.
Requires numpy only for training; Godot inference is standalone.
"""
import numpy as np
from pathlib import Path
import json
rng=np.random.default_rng(4137)
# [hero HP, enemy HP, enemy distance, focus, active combat, threat, nearby]
def label(x, role):
 hp,enemy,dist,focus,combat,threat,near=x.T
 if role=="guardian":
  return np.select([(combat>.5)&(threat>.55)&(hp<.60)&(focus>.10)&(near>.5),
                    (combat>.5)&(dist<.42)&(focus>.07)&(near>.5)], [2,1], default=0)
 return np.select([(combat>.5)&(hp<.66)&(focus>.18)&(near>.5),
                   (combat>.5)&(dist<.50)&(focus>.08)&(near>.5)], [3,1], default=0)
models={}
for n,role in enumerate(("guardian","mystic")):
 x=rng.random((40000,7));y=label(x,role);one=np.eye(4)[y]
 # deliberately balance training samples so rare defensive actions matter.
 counts=np.bincount(y,minlength=4);weights=np.array([1.0/max(1,counts[i]) for i in y]);weights=np.sqrt(weights);weights*=len(weights)/weights.sum()
 w1=rng.normal(0,.35,(7,18));b1=np.zeros(18);w2=rng.normal(0,.3,(18,4));b2=np.zeros(4)
 for ep in range(1600):
  ix=rng.choice(len(x),1024,replace=False,p=weights/weights.sum())
  z=x[ix]@w1+b1;h=np.maximum(0,z);o=h@w2+b2
  p=np.exp(o-o.max(axis=1,keepdims=True));p/=p.sum(axis=1,keepdims=True)
  d=(p-one[ix])/len(ix);dh=(d@w2.T)*(z>0)
  w2-=.18*h.T@d;b2-=.18*d.sum(axis=0);w1-=.18*x[ix].T@dh;b1-=.18*dh.sum(axis=0)
 test=rng.random((8000,7));pred=(np.maximum(0,test@w1+b1)@w2+b2).argmax(axis=1);acc=(pred==label(test,role)).mean()
 print(role,"held-out accuracy",round(float(acc),4));assert acc>.85
 models[role]={"w1":w1.round(6).tolist(),"b1":b1.round(6).tolist(),"w2":w2.round(6).tolist(),"b2":b2.round(6).tolist()}
out=Path(__file__).resolve().parents[1]/"scripts/companion_weights.gd"
out.write_text("class_name ExpeditionCompanionWeights\nextends RefCounted\n## Original trained 7→18→4 MLP policies. See tooling/train_companions.py.\nconst MODELS:="+json.dumps(models,separators=(",",":"))+"\n",encoding="utf-8")
