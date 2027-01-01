"""Verify actual stage-off visual capture evidence. This never approves gameplay or release."""
import argparse,hashlib,json,math,subprocess,re
from pathlib import Path
from PIL import Image

def require(ok,detail):
 if not ok: raise ValueError('native visual review failed: '+detail)
def sha(b):return hashlib.sha256(b).hexdigest()
def xyz(v):return all(isinstance(v.get(k),(float,int)) and math.isfinite(v[k]) for k in ('x','y','z'))
def point(v):return tuple(float(v[k]) for k in ('x','y','z'))
def verify_image(path,row):
 require(path.is_file() and sha(path.read_bytes())==row['sha256'],'exact PNG digest '+row['file'])
 with Image.open(path) as image:
  require(image.format=='PNG' and image.size==(1024,768) and row['width']==1024 and row['height']==768,'actual PNG dimensions')
  pixels=list(image.convert('RGB').getdata())
  colors=len(set(pixels));bases=(pixels[(768-1)*1024],pixels[0])
  changes=[sum(sum(abs(a-b) for a,b in zip(p,base))>18 for p in pixels) for base in bases]
  require(row['changedPixels']>=1024*768//100,'blank actual PNG')
  if row['kind']!='native-grid-cutaway':require(colors>=64,'flat ordinary actual PNG')
  else:require(row['site']==48 and row['cutaway'] is True and row['proxyOverlay'] is True,'exact semantic cutaway identity')
  # Texture readback and PNG decoder use opposite Y origins on some devices.
  require(colors==row['colors'] and row['changedPixels'] in changes,'PNG pixel proof differs from actual camera readback')
 return row['sha256']
def grid_color(kind,c):
 r,g,b=c
 if kind=='reached':return g>=100 and g>=r+35 and g>=b+25
 if kind=='disconnected':return r>=120 and r>=g+40 and r>=b+35
 if kind=='blocked':return b>=100 and b>=g+35 and r>=g+25 and b>=r-20
 if kind=='deck':return min(c)>=180 and max(c)-min(c)<=60
 if kind=='sky':return b>=r+20 and g>=r+10 and b>=g+15
 if kind=='gold-outline':return r>=150 and g>=110 and g>=b+55 and r>=g-20
 return False
def local_key(p):return tuple(round(x,5) for x in point(p))
def verify_grid_semantics(path,row,pocket):
 require(row['kind']=='native-grid-cutaway' and row['site']==pocket['site']==48 and row['orthographic'] is True,'exact cutaway camera')
 require(abs(row['orthographicSize']-6.5*1.15)<.001 and xyz(pocket['center']),'actual cutaway scale and center')
 center=point(pocket['center']);position=point(row['position']);target=point(row['target'])
 require(max(abs(target[i]-center[i]) for i in range(3))<.001 and abs(position[0]-center[0])<.001 and abs(position[2]-center[2])<.001 and position[1]>center[1],'actual north-up orthographic projection')
 expected={}
 for kind,key,n in (('reached','reachedLocal',578),('disconnected','disconnectedLocal',21),('blocked','blockedLocal',118)):
  require(len(pocket[key])==n,'semantic native lattice count '+kind)
  for q in pocket[key]:
   k=local_key(q);require(k not in expected,'duplicate native semantic cell');expected[k]=kind
 expected[(0.,0.,6.25)]='deck';expected[(0.,0.,7.2)]='sky'
 require(len(expected)==719,'native semantic marker set')
 witnesses=row.get('gridPixelWitnesses',[]);require(len(witnesses)==719,'all native per-cell RGB witnesses')
 seen=set();pixels_seen=set();size=row['orthographicSize']
 for w in witnesses:
  require(xyz(w['local']),'finite grid local coordinate')
  k=local_key(w['local']);xy=(w['pixelX'],w['pixelY'])
  require(k in expected and expected[k]==w['classification'] and k not in seen,'native semantic identity')
  require(all(isinstance(q,int) and not isinstance(q,bool) for q in xy) and xy not in pixels_seen and 3<=xy[0]<1021 and 3<=xy[1]<765,'unique valid projected grid pixel')
  xx=math.floor((.5+k[0]/(2*size*1024/768))*1024);yy=math.floor((.5+k[2]/(2*size))*768)
  require(abs(xy[0]-xx)<=1 and abs(xy[1]-yy)<=1,'native camera projection mismatch')
  require(isinstance(w['matchingPixels'],int) and 6<=w['matchingPixels']<=49,'insufficient actual semantic pixels')
  seen.add(k);pixels_seen.add(xy)
 require(seen==set(expected),'complete native semantic witness coordinates')
 with Image.open(path) as im:
  require(im.size==(1024,768) and im.format=='PNG','actual semantic PNG')
  rgb=im.convert('RGB');px=rgb.load()
  require(row['goldOutlinePixels']>=20 and sum(grid_color('gold-outline',c) for c in rgb.getdata())==row['goldOutlinePixels'],'actual gold collider outline pixels')
  # One consistent image orientation over all 719 witnesses. Never pick
  # different Y flips for different cells.
  def evidence(flip):
   for w in witnesses:
    x,y=w['pixelX'],w['pixelY'];kind=w['classification']
    count=sum(grid_color(kind,px[xx,767-yy if flip else yy]) for yy in range(y-3,y+4) for xx in range(x-3,x+4))
    if count!=w['matchingPixels'] or count<6:return False
   return True
  require(evidence(True) or evidence(False),'actual PNG semantic colors do not match every native projected marker')
def main():
 p=argparse.ArgumentParser();p.add_argument('--repo',type=Path,default=Path('.'));p.add_argument('--expected-tree',required=True);a=p.parse_args()
 root=a.repo.resolve();require(re.fullmatch('[0-9a-f]{40}',a.expected_tree),'exact source tree')
 require(subprocess.check_output(['git','-C',str(root),'rev-parse','HEAD^{tree}'],text=True).strip()==a.expected_tree,'wrong source tree')
 base=root/'unity/Builds/Sky0596-native-review';out=base/'acceptance';res=root/'unity/Assets/Resources/Sky0596'
 require((base/'.structural-scene.success').read_text().strip()=='Sky0596 structural native candidate review completed; actual-step-120=pass; activation=off; receipt=absent','actual structural marker')
 require((out/'.visual-capture.success').read_text().strip()=='Sky0596 actual native visual captures=130; sites=58; manual-review=pending; flight-respawn=pending; activation=off; receipt=absent','actual visual marker')
 raw=(base/'structural-safety-report.json').read_bytes();s=json.loads(raw);v=json.loads((out/'visual-review.json').read_bytes());catalog=json.loads((res/'structural_proxy_candidates.json').read_bytes())
 require(v.get('schema')=='sky0596-visual-capture-v1' and v.get('structuralPass') is True and s.get('nativePhysicsPass') is True and s.get('failures')==0,'structural native proof')
 require(v['structuralReportSha256']==sha(raw) and v['manifestSha256']==s['manifestSha256']==sha((res/'sky_manifest.json').read_bytes()) and v['structuralProxySha256']==s['structuralProxySha256']==sha((res/'structural_proxy_candidates.json').read_bytes()),'source/report digests')
 require(not any(x.is_file() and x.suffix!='.meta' for x in res.glob('gameplay-native-receipt.*')),'unexpected gameplay receipt')
 require(v.get('captureEvidenceComplete') is True and not v.get('error') and all(v.get(k) is False for k in ('activation','productionEligible','receiptGenerated','manualApproved')),'capture incomplete or unsafe approval')
 require(v.get('graphicsType') not in ('','Null',None) and v.get('graphicsDevice') and v.get('pipeline') not in ('none','',None),'actual graphics device unavailable')
 require(v.get('pipelineSource') in ('EXACT_PROJECT_GENERATED_ASSET','EXACT_PROJECT_BUILDER_TRANSIENT') and v.get('pipelineRestored') is True and v.get('pipelineBuilderGit')=='4a4c37aabfb41bfae4b0050ed2dd77f3754a3df8','actual project URP provenance and restore')
 require(v.get('flightStatus')==v.get('respawnStatus')=='PENDING_REAL_GAMEPLAY_STAGE_OFF' and v.get('wingPoseStatus')=='PENDING_ACTUAL_RUNTIME_WING_VISUAL' and v.get('runtimeReason'),'explicit real runtime pending')
 require(all(v.get(k)==n for k,n in dict(hostReviewSites=58,sites=58,plannedFrames=130,capturedFrames=130,nativeBodies=22,physicalBands=11,budgetViews=2,pocketViews=1).items()),'native capture counts')
 flags={e['id']:e['hostBlockers'] for e in catalog['entries'] if e['hostBlockers']}
 require(len(flags)==58 and all(e['approved'] is False for e in catalog['entries']),'candidate flags intact')
 native={x['id']:x for x in s['siteReports'] if x['hostReviewRequired']}
 sites=v.get('siteReports',[]);require(len(sites)==58 and {x['id'] for x in sites}==set(flags)==set(native),'exact individual sites')
 expected={}
 for x in sites:
  i=x['id'];q=native[i];prefix=f'site{i:02d}'
  require(x.get('approved') is False and x.get('visualStatus')=='PENDING_MANUAL' and x.get('flightStatus')==x.get('respawnStatus')=='PENDING_REAL_GAMEPLAY_STAGE_OFF','manual and runtime remain pending')
  require(x['hostFlags']==flags[i]==q['hostFlags'] and x['proxyBoxes']==q['proxyBoxes']<=48 and x['freeCells']==q['freeCells'] and x['reachedCells']==q['reachedCells'],'native site geometry/flags '+str(i))
  bounds=x.get('nativeProxyBounds',[])
  require(len(bounds)==x['proxyBoxes'] and all(all(xyz(b[k]) for k in ('localCenter','localSize','worldCenter','worldSize')) and all(z>0 for z in point(b['worldSize'])) and all(z>0 for z in point(b['localSize'])) and all(math.isfinite(b['rotation'][k]) for k in ('x','y','z','w')) for b in bounds),'actual native proxy bounds '+str(i))
  require(x['nativeMirror'] in (-1,1) and xyz(x['center']) and xyz(x['entry']) and len(x['landings'])==q['landingTargets'] and len(x['npcIds'])==len(x['npcAnchors'])==q['npcTargets'] and len(x['actionIds'])==len(x['actionAnchors'])==q['actionTargets'] and all(xyz(p) for p in x['landings']+x['npcAnchors']+x['actionAnchors']),'native individual anchors '+str(i))
  for kind in ('guest','top'):expected[f'frames/{prefix}-{kind}.png']=(i,kind,0,0)
  if i in (13,31):expected[f'frames/{prefix}-budget.png']=(i,'budget-proxy',0,0)
  if i==48:expected[f'frames/{prefix}-grid.png']=(i,'native-grid-cutaway',0,0)
 for i,o,m in ((41,41,-1),(41,41,1),(42,54,-1),(45,46,-1),(45,50,1),(47,51,-1),(48,24,1),(66,25,1),(66,25,-1),(66,66,-1),(66,66,1)):
  expected[f'frames/site{i:02d}-band-{"M" if m<0 else "P"}-{o:02d}.png']=(i,'physical-band',o,m)
 rows=v.get('frames',[]);require(len(rows)==130 and len(expected)==130 and {x['file'] for x in rows}==set(expected),'exact frame coverage')
 reported_files={x['file'] for site in sites for x in site['frames']};require(reported_files==set(expected) and sum(len(site['frames']) for site in sites)==130,'per site frame coverage')
 by_file={x['file']:x for x in rows};require(all(by_file[x['file']]==x and x['site']==site['id'] for site in sites for x in site['frames']),'per site frame identity')
 require({str(x.relative_to(out)) for x in (out/'frames').glob('*.png')}==set(expected),'no missing/extra PNG')
 for row in rows:
  i,kind,o,m=expected[row['file']]
  require((row['site'],row['kind'],row['other'],row['sourceMirrorCase'])==(i,kind,o,m) and row['nativeMirror']==next(x['nativeMirror'] for x in sites if x['id']==i),'frame origin identity')
  require(row['status']=='CAPTURED_MANUAL_PENDING' and not row['reason'] and row['renderMethod']=='Unity URP SingleCameraRequest' and row['visibleSiteRenderers']>0 and xyz(row['position']) and xyz(row['target']) and point(row['position'])!=point(row['target']),'actual camera evidence')
  require(row['proxyOverlay']==(kind in ('top','budget-proxy','native-grid-cutaway')) and row['cutaway']==(kind=='native-grid-cutaway'),'diagnostic overlay identity')
  if kind=='top':require(set(next(x['npcIds'] for x in sites if x['id']==i))<=set(row['npcFrustum']),'native site NPC body anchors outside top camera frustum')
  if kind!='native-grid-cutaway':require(not row.get('gridPixelWitnesses') and row.get('goldOutlinePixels',0)==0,'unexpected semantic grid marker on ordinary frame')
  verify_image(out/row['file'],row)
 for i in flags:
  prefix=f'frames/site{i:02d}';require(by_file[prefix+'-guest.png']['sha256']!=by_file[prefix+'-top.png']['sha256'],'duplicate guest/top evidence')
 pocket_raw=(out/'site48-grid.json').read_bytes();pocket=json.loads(pocket_raw)
 require(v['pocketSha256']==sha(pocket_raw) and pocket.get('site')==48 and pocket.get('free')==599 and pocket.get('reached')==578 and pocket.get('disconnected')==21 and pocket.get('blocked')==118 and pocket.get('sampled')==717 and abs(pocket.get('gridRadius',0)-6.05)<.001 and abs(pocket.get('gridStep',0)-.4)<.001 and pocket.get('status')=='PENDING_MANUAL','native pocket counts, no review waiver')
 sets=[]
 for k,n in (('freeLocal',599),('reachedLocal',578),('disconnectedLocal',21),('blockedLocal',118)):
  cells=pocket[k];require(len(cells)==n and all(xyz(q) and abs(q['y'])<.001 and abs(q['x']/.4-round(q['x']/.4))<.001 and abs(q['z']/.4-round(q['z']/.4))<.001 for q in cells),'native sampled coordinate '+k)
  t={point(q) for q in cells};require(len(t)==n,'unique native cells '+k);sets.append(t)
 require(sets[1].isdisjoint(sets[2]) and sets[0]==sets[1]|sets[2] and sets[0].isdisjoint(sets[3]),'native free/reached/disconnected/blocked identity')
 lattice={(i,j) for i in range(-16,17) for j in range(-16,17) if math.hypot(i*.4,j*.4)<=6.05}
 actual={(round(x/.4),round(z/.4)) for x,y,z in sets[0]|sets[3]}
 require(len(lattice)==717 and actual==lattice,'exact sampled native in-radius partition')
 require(point(pocket['center'])==point(next(x['center'] for x in sites if x['id']==48)),'native cutaway site frame identity')
 verify_grid_semantics(out/'frames/site48-grid.png',by_file['frames/site48-grid.png'],pocket)
 print(json.dumps({'tree':a.expected_tree,'nativeCaptureEvidenceComplete':True,'frames':130,'sites':58,'manualApproval':False,'flightRespawn':'PENDING_REAL_GAMEPLAY_STAGE_OFF','activation':False,'productionEligible':False},sort_keys=True))
if __name__=='__main__':main()
