"""Verify stage-off native structural candidate artifacts; cannot issue release proof."""
import argparse,hashlib,json,subprocess,re
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('--repo',type=Path,default=Path('.'));p.add_argument('--expected-tree',required=True)
a=p.parse_args();root=a.repo.resolve()
def require(ok,detail):
 if not ok: raise SystemExit('structural native review failed: '+detail)
require(len(a.expected_tree)==40 and all(c in '0123456789abcdef' for c in a.expected_tree),'exact expected tree')
tree=subprocess.check_output(['git','-C',str(root),'rev-parse','HEAD^{tree}'],text=True).strip();require(tree==a.expected_tree,'wrong source tree')
directory=root/'unity/Builds/Sky0596-native-review'
resources=root/'unity/Assets/Resources/Sky0596'
def read(path):
 require(path.is_file(),'missing '+str(path.relative_to(root)))
 return path.read_bytes()
def sha(b):return hashlib.sha256(b).hexdigest()
require(read(directory/'.native-scene.success').decode().strip()=='Sky0596 native-review completed; architecture=76; routes=94; floor-rays=18800; arrivals=3; npc-bodies=22; wingwrap-binaries=22; activation=off','base native marker')
require(read(directory/'.structural-scene.success').decode().strip()=='Sky0596 structural native candidate review completed; activation=off; receipt=absent','expanded native marker')
raw=read(directory/'structural-safety-report.json');r=json.loads(raw);e=json.loads(read(directory/'structural-native-review.json'))
manifest=read(resources/'sky_manifest.json');proxy=read(resources/'structural_proxy_candidates.json');c=json.loads(proxy)
require(not any(x.is_file() and x.suffix!='.meta' for x in resources.glob('gameplay-native-receipt.*')),'unexpected release receipt')
require(e.get('schema')=='sky0596-structural-candidate-ci-v1' and e.get('reportSha256')==sha(raw),'native report digest')
require(r.get('schema')=='sky0596-structural-native-acceptance-v2','report schema')
for key,data in [('manifestSha256',manifest),('structuralProxySha256',proxy)]:require(r.get(key)==e.get(key)==sha(data),key)
require(r.get('nativePhysicsPass') is True and e.get('nativePhysicsPass') is True,'native physics failure')
require(r.get('activation') is False and e.get('activation') is False and r.get('releaseEligible') is False and e.get('productionEligible') is False,'activation or release eligibility')
entries=c.get('entries',[]);require(len(entries)==76 and len({x['id'] for x in entries})==76,'catalog coverage')
require(all(1<=len(x['boxes'])<=48 for x in entries),'mobile structural budget')
boxes=sum(len(x['boxes']) for x in entries);flags=sum(bool(x['hostBlockers']) for x in entries)
require(boxes==1608==e.get('structuralBoxes')==r.get('structuralBoxes'),'structural box count')
require(flags==e.get('hostReviewSites')==r.get('hostReviewSites'),'manual flag count')
for k,v in dict(sites=76,paths=94,arrivals=3,arrivalClear=3,arrivalCapTests=3,arrivalCapClear=3,landingTargets=185,landingConnected=185,entryApproaches=76,entryConnected=76,npc=22,npcClear=22,actions=34,actionClear=34,failures=0).items():require(r.get(k)==v,k)
require(r.get('routeSamples',0)>=94*201*5 and r.get('routeSamples')==r.get('routeClear')==e.get('routeSamples'),'route lane samples')
require(r.get('guardTests',0)>=94*2 and r.get('guardTests')==r.get('guardClear')==e.get('guardTests'),'guard rays')
sites=r.get('siteReports',[]);routes=r.get('routeReports',[])
require(len(sites)==76 and {x['id'] for x in sites}==set(range(1,77)),'site report coverage')
by_id={x['id']:x for x in entries}
for x in sites:
 require(x.get('city')==(0 if x['id']<=40 else 1 if x['id']<=58 else 2),'site city '+str(x['id']))
 require(x.get('freeCells',0)>0 and x.get('reachedCells',0)>0 and x.get('gridSamples',0)>=x['freeCells'] and x.get('landingTargets',0)>=1,'site grid coverage '+str(x['id']))
 require(x.get('proxyBoxes')==len(by_id[x['id']]['boxes']) and x.get('hostFlags')==by_id[x['id']]['hostBlockers'],'site proxy/host flags '+str(x['id']))
 require(x.get('landingTargets')==x.get('landingConnected') and x.get('npcTargets')==x.get('npcConnected') and x.get('actionTargets')==x.get('actionConnected') and x.get('entryApproachConnected') is True,'site connectivity '+str(x['id']))
for k,total in dict(landingTargets=185,landingConnected=185,npcTargets=22,npcConnected=22,actionTargets=34,actionConnected=34).items():require(sum(x[k] for x in sites)==total,'site total '+k)
require(len(routes)==94 and sum(bool(x.get('arrival')) for x in routes)==3 and len({(x['nodeA'],x['nodeB'],x['arrival']) for x in routes})==94,'route report coverage')
# Derive exact authored route identities and stair orientation from the
# known source tree; no network or dynamic scene assumptions.
layout=read(root/'unity/Assets/Scripts/Runtime/RealmSkyTravelLayout.cs').decode()
ys={int(a):float(y) for a,x,y,z in re.findall(r'new Node\((\d+),([-\d.]+)f,([-\d.]+)f,([-\d.]+)f,',layout)}
require(len(ys)==76,'layout node IDs')
expected=set()
for a,b in re.findall(r'new Link\((\d+),(\d+),[-\d.]+f\)',layout):
 a,b=int(a),int(b)
 if ys[a]>ys[b]:a,b=b,a
 expected.add((a,b,False,False))
expected.update([(48,24,False,True),(25,66,False,True)])
expected.update((n,n,True,False) for n in (22,41,66))
require(len(expected)==94 and {(x['nodeA'],x['nodeB'],x['arrival'],x['rainbow']) for x in routes}==expected,'exact authored route IDs')
for k,total in [('samples',r['routeSamples']),('clear',r['routeClear']),('guards',r['guardTests']),('guardsClear',r['guardClear'])]:require(sum(x[k] for x in routes)==total,'route total '+k)

for x in routes:
 require(x.get('samples',0)>=201*5 and x.get('samples')==x.get('clear') and x.get('guards',0)>=2 and x.get('guards')==x.get('guardsClear') and (not x['arrival'] or x.get('capClear') is True),'route report '+str(x['nodeA']))
# Do not create structural approval file or native gameplay receipt.
print(json.dumps({'tree':tree,'nativePhysicsPass':True,'reportSha256':sha(raw),'manifestSha256':sha(manifest),'structuralProxySha256':sha(proxy),'hostReviewSites':flags,'productionEligible':False,'activation':False,'receiptGenerated':False},sort_keys=True))
