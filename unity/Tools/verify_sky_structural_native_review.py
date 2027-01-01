"""Verify stage-off native structural candidate artifacts; cannot issue release proof."""
import argparse,hashlib,json,subprocess,re,math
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
require(read(directory/'.structural-scene.success').decode().strip()=='Sky0596 structural native candidate review completed; actual-step-120=pass; activation=off; receipt=absent','expanded native marker')
raw=read(directory/'structural-safety-report.json');r=json.loads(raw);e=json.loads(read(directory/'structural-native-review.json'))
manifest=read(resources/'sky_manifest.json');proxy=read(resources/'structural_proxy_candidates.json');c=json.loads(proxy)
require(not any(x.is_file() and x.suffix!='.meta' for x in resources.glob('gameplay-native-receipt.*')),'unexpected release receipt')
require(e.get('schema')=='sky0596-structural-candidate-ci-v2' and e.get('reportSha256')==sha(raw),'native report digest')
require(r.get('schema')=='sky0596-structural-native-acceptance-v3','report schema')
for key,data in [('manifestSha256',manifest),('structuralProxySha256',proxy)]:require(r.get(key)==e.get(key)==sha(data),key)
require(r.get('nativePhysicsPass') is True and e.get('nativePhysicsPass') is True,'native physics failure')
require(r.get('activation') is False and e.get('activation') is False and r.get('releaseEligible') is False and e.get('productionEligible') is False,'activation or release eligibility')
entries=c.get('entries',[]);require(len(entries)==76 and len({x['id'] for x in entries})==76,'catalog coverage')
require(all(1<=len(x['boxes'])<=48 for x in entries),'mobile structural budget')
boxes=sum(len(x['boxes']) for x in entries);flags=sum(bool(x['hostBlockers']) for x in entries)
require(boxes==1608==e.get('structuralBoxes')==r.get('structuralBoxes'),'structural box count')
require(flags==e.get('hostReviewSites')==r.get('hostReviewSites'),'manual flag count')
for k,v in dict(sites=76,paths=94,arrivals=3,arrivalClear=3,arrivalCapTests=3,arrivalCapClear=3,landingTargets=185,landingConnected=185,entryApproaches=76,entryConnected=76,npc=22,npcClear=22,actions=34,actionClear=34,ascendingRoutes=24,stepLaneTests=120,stepLaneClear=120,failures=0).items():require(r.get(k)==v,k)
require(r.get('routeSamples',0)==124030 and r.get('routeSamples')==r.get('routeClear')==e.get('routeSamples'),'route lane samples')
require(r.get('guardTests',0)==41786 and r.get('guardTests')==r.get('guardClear')==e.get('guardTests'),'guard rays')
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
nodes={int(a):(float(x),float(y),float(z),float(q)) for a,x,y,z,q in re.findall(r'new Node\((\d+),([-\d.]+)f,([-\d.]+)f,([-\d.]+)f,qa\?([-\d.]+)f:',layout)}
ys={a:n[1] for a,n in nodes.items()}
require(len(ys)==76,'layout node IDs and QA radii')
expected=set();ascending={}
for a,b,w in re.findall(r'new Link\((\d+),(\d+),([-\d.]+)f\)',layout):
 a,b=int(a),int(b);w=float(w)
 if ys[a]>ys[b]:a,b=b,a
 expected.add((a,b,False,False))
 if ys[a]<ys[b]:ascending[(a,b)]=[-w/2+.55,-w/2+.63,0,w/2-.63,w/2-.55]
expected.update([(48,24,False,True),(25,66,False,True)])
expected.update((n,n,True,False) for n in (22,41,66))
require(len(expected)==94 and {(x['nodeA'],x['nodeB'],x['arrival'],x['rainbow']) for x in routes}==expected,'exact authored route IDs')
for k,total in [('samples',r['routeSamples']),('clear',r['routeClear']),('guards',r['guardTests']),('guardsClear',r['guardClear'])]:require(sum(x[k] for x in routes)==total,'route total '+k)

for x in routes:
 require(x.get('samples',0)>=201*5 and x.get('samples')==x.get('clear') and x.get('guards',0)>=2 and x.get('guards')==x.get('guardsClear') and (not x['arrival'] or x.get('capClear') is True),'route report '+str(x['nodeA']))
# Exact actual CharacterController.Move evidence on every lane of all ascending
# paths; no static intended-riser contact is accepted without corresponding move.
require(len(ascending)==24,'ascending authored path count')
steps=r.get('stepReports',[]);diagnostics=r.get('routeDiagnostics',[])
require(len(steps)==120 and e.get('ascendingRoutes')==24 and e.get('stepLaneTests')==e.get('stepLaneClear')==120,'actual controller lane evidence')
def close(a,b,t=.003):return abs(float(a)-float(b))<=t
def key(a,b,lane):
 require((a,b) in ascending,'unexpected step route')
 options=[j for j,x in enumerate(ascending[(a,b)]) if close(lane,x)]
 require(len(options)==1,'unexpected controller lane')
 return a,b,options[0]
by_step={}
for x in steps:
 k=key(x['nodeA'],x['nodeB'],x['lane']);require(k not in by_step,'duplicate controller lane')
 by_step[k]=x
 require(x.get('passed') is True and x.get('grounded') is True and x.get('moves') and x.get('contactCount')==len(x.get('contacts',[]))>0,'actual move evidence '+str(k))
 require(0<x.get('actualRise',0)<=.35 and 0<x.get('analyticRise',0)<=.161 and close(x['actualRise'],x['analyticRise'],.02),'actual rise '+str(k))
 require(close(x['riserRun'],1.10,.035) and x['riserCollider']==x['routeCollider'] and x['initialSupport'] in (x['lowerDeck'],x['routeCollider']) and x['finalSupport']==x['routeCollider'],'exact intended riser support '+str(k))
 start,end,goal,actual=(x.get(j) for j in ('fourthTreadStart','fourthTreadEnd','goalRun','finalRun'))
 require(all(isinstance(j,(float,int)) and math.isfinite(j) for j in (start,end,goal,actual)),'finite fourth tread '+str(k))
 aa,bb=nodes[k[0]],nodes[k[1]]
 total_rise=bb[1]-aa[1];treads=round(total_rise/x['actualRise'])
 require(treads>=5 and close(x['actualRise']*treads,total_rise,.01),'measured profile stair count '+str(k))
 expected_width=(math.hypot(bb[0]-aa[0],bb[2]-aa[2])-aa[3]-bb[3])/treads
 require(close(end-start,expected_width,.003) and close(start,1.10+3*(end-start),.003) and close(x['fourthTreadY'],aa[1]+4*x['actualRise'],.035),'fourth authored profile '+str(k))
 window=end-start-.33
 require(start>1.10 and window>=.008 and close(goal,start+min(.04,window*.5),.001),'safe authored fourth tread target '+str(k))
 require(start+.002<=actual<=end-.33-.002 and close(actual,goal,.002) and close(x['finalFloorY'],x['fourthTreadY'],.035),'settled on exact fourth tread '+str(k))
 require(x['finalRun']>=x['goalRun']-.03 and x['finalFloorY']-.06<=x['finalFootY']<=x['finalFloorY']+.24,'movement endpoints '+str(k))
 require(all(h['colliderId'] in (x['routeColliderId'],x['lowerDeckId']) for h in x['contacts']),'unexpected actual contact '+str(k))
 require(any(h['tick']==101 and h['colliderId']==x['routeColliderId'] and h['normalY']>=.64 and close(h['pointY'],x['finalFootY'],.10) and close(h['pointY'],x['finalFloorY'],.035) for h in x['contacts']),'final upward route contact '+str(k))
require(set(by_step)=={(a,b,j) for a,b in ascending for j in range(5)},'full step lane identity')
for x in routes:
 expected_steps=5 if (x['nodeA'],x['nodeB']) in ascending else 0
 require(x.get('stepLaneTests')==x.get('stepLaneClear')==expected_steps,'per-route actual controller check')
require(len(diagnostics)==r.get('stepTransitionContacts')==e.get('stepTransitionContacts')==sum(x.get('stepTransitionContacts',0) for x in routes),'transition evidence count')
for x in diagnostics:
 require(x.get('verifiedTransition') is True,'unresolved route diagnostic')
 st=by_step[key(x['nodeA'],x['nodeB'],x['lane'])]
 require(1.10-.38-.015<=x['run']<1.10 and x['supportId'] in (st['routeColliderId'],st['lowerDeckId']) and x['blockers'] and all(z==st['routeCollider'] for z in x['blockers']),'unexpected riser overlap '+str(x))
# Do not create structural approval file or native gameplay receipt.
print(json.dumps({'tree':tree,'nativePhysicsPass':True,'reportSha256':sha(raw),'manifestSha256':sha(manifest),'structuralProxySha256':sha(proxy),'hostReviewSites':flags,'productionEligible':False,'activation':False,'receiptGenerated':False},sort_keys=True))
