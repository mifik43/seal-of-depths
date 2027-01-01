"""Strict additional native sweep of eight actual starting wing phases.
Does not replace the ordinary 20-fixture verifier and cannot authorize gameplay."""
import argparse,json,math,sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import check_animation_bvh as policy
from verify_native_flight_pose import GzipCapture,WING_BLOBS,require
def expected():
 rows={}
 for phase in range(8):
  rows[f'generic_0_0_1__30Hz__phase_{phase}']=(30,phase,list(range(33,110)))
  for style in range(4):rows[f'generic_{style}_1_1__60Hz__phase_{phase}']=(60,phase,list(range(195,219)))
 return rows
def main(argv):
 p=argparse.ArgumentParser();p.add_argument('--root',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args(argv)
 root=a.root.resolve();r=json.loads((root/'native-flight-pose-report.json').read_bytes());rows=expected()
 require(r.get('schema')=='sky0596-native-flight-pose-draft-v1','phase schema')
 require(all(r.get(k) is False for k in ('activation','productionEligible','receiptGenerated')),'phase stage off')
 require(r.get('phaseSweepFixtures')==40 and r.get('phaseSweepPaired')==1384 and r.get('phaseSweepAirTicks')==7128,'phase exact counts')
 variants=r['phaseSweepVariants'];require(len(variants)==40 and {v['id'] for v in variants}==set(rows),'phase exact fixture identities')
 files=set()
 for v in variants:
  hz,phase,ticks=rows[v['id']];require(v['hz']==hz and v['paired']==len(ticks) and v['airTicks']==(99 if hz==30 else 198) and v['wingGroups']==8,'phase fixture coverage '+v['id'])
  require(abs(math.remainder(v['initialPhase']-phase*math.tau/8,math.tau))<math.radians(.1),'phase actual seed '+v['id'])
  require(all(v.get(k) is True for k in ('groundedStart','groundedEnd','opened','folded','negativeStageGate')),'phase grounding/wing/gate '+v['id'])
  require(5<v['minLeft']<=v['maxLeft']<50 and 5<v['minRight']<=v['maxRight']<50,'phase signed knees '+v['id'])
  require(1.20<=v['maxHeight']<=1.40 and v['forwardTravel']>2 and v['sideTravel']>.40 and v['upTravel']>=1.20 and v['downTravel']>=1.15 and abs(v['finalY']-v['groundY'])<.10,'phase actual controller movement '+v['id'])
  resource='AuthoredHumans/wing_generic_'+v['id'].split('__')[0].removeprefix('generic_')+'_wingwrap'
  require(v['resource']==resource and v['resourceGitBlob']==WING_BLOBS[resource],'phase exact resource '+v['id'])
  files.update(f"{v['id']}__trajectory__{tick:04d}.bin.gz" for tick in ticks)
 folder=root/'phase-sweep-paired';require({p.name for p in folder.iterdir() if p.is_file()}==files and len(files)==1384,'phase exact file coverage')
 results=[]
 for name in sorted(files):
  item=policy.check(GzipCapture(folder/name));require(len(item['groups'])==8,'phase exact groups');results.append(item)
  if len(results)%50==0:print('Native phase sweep pairs:',len(results),'/',len(files),flush=True)
 g=[(a['capture'],x) for a in results for x in a['groups']]
 summary=dict(nativeCapturePairs=len(results),bodyWingGroupComparisons=len(g),rawAdded=sum(x['raw_added'] for _,x in g),rawRemoved=sum(x['raw_removed'] for _,x in g),meaningfulAdded=sum(x['meaningful_added'] for _,x in g),groupsWithMeaningful=sum(x['meaningful_added']>0 for _,x in g),maxNumericEnvelopeM=max(a['numeric_envelope_m'] for a in results),activation=False,productionEligible=False)
 a.output.write_text(json.dumps({'summary':summary,'all':results},indent=2))
 require(summary['bodyWingGroupComparisons']==11072 and summary['meaningfulAdded']==0 and summary['groupsWithMeaningful']==0 and summary['maxNumericEnvelopeM']<=1e-5,'native phase sweep new contacts')
 print('Phase sweep strict proof:',json.dumps(summary,sort_keys=True))
if __name__=='__main__':main(sys.argv[sys.argv.index('--')+1:])
