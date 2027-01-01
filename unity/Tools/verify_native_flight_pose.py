"""Proposed independent Blender verification of ACTUAL Unity native paired meshes.
Keeps the exact host BVH triangle policy unchanged. No approval or release receipt."""
import argparse,gzip,json,sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import check_animation_bvh as exact_policy
def require(ok,detail):
 if not ok: raise ValueError('native flight proof: '+detail)
class GzipCapture:
 def __init__(self,path):self.path=path;self.stem=path.name.removesuffix('.bin.gz')
 def read_bytes(self):
  with gzip.open(self.path,'rb') as f:raw=f.read(32*1024*1024+1)
  require(len(raw)<=32*1024*1024,'paired capture bound '+self.stem)
  return raw
WING_BLOBS={"AuthoredHumans/wing_generic_0_0_0_wingwrap":"213dda4d3c1eb4ae9272ef0b22eade20f9479746","AuthoredHumans/wing_generic_0_0_1_wingwrap":"0a4253d90b3b18250a0f88b67a2ca7fbb51f7034","AuthoredHumans/wing_generic_0_1_0_wingwrap":"26f9447adea72954278d738f665079626f9cc056","AuthoredHumans/wing_generic_0_1_1_wingwrap":"be1af0f3c61f6b6074aad04ac69b40f80d7f3fd6","AuthoredHumans/wing_generic_1_0_0_wingwrap":"5f9857d559b7cbf82719f7ccca01fdea4aad6404","AuthoredHumans/wing_generic_1_0_1_wingwrap":"bdae18003488e4dfa097cea28c168110e5e0aafb","AuthoredHumans/wing_generic_1_1_0_wingwrap":"337f858e1ddd13019585206b2cfa2676149428e3","AuthoredHumans/wing_generic_1_1_1_wingwrap":"fc2810ebfc4d45b1a740bf87a1e7196554bea69d","AuthoredHumans/wing_generic_2_0_0_wingwrap":"811831b9e8fc557ee4e417fa4219585f8a048ea4","AuthoredHumans/wing_generic_2_0_1_wingwrap":"f72d84e5f132577e85c90dc927e71849c06e522c","AuthoredHumans/wing_generic_2_1_0_wingwrap":"254b378c362c17c40e23c851064424ed4c1c40af","AuthoredHumans/wing_generic_2_1_1_wingwrap":"ded155cded6fe5711725544ccecc62eaf24652ef","AuthoredHumans/wing_generic_3_0_0_wingwrap":"aaacb78207a7d4558a033151780b002707711e7e","AuthoredHumans/wing_generic_3_0_1_wingwrap":"935f384151e10ccf759176d080e5f10b751612f2","AuthoredHumans/wing_generic_3_1_0_wingwrap":"4feeb7e1675e4ac6bad0b88e7d65df02000dcd61","AuthoredHumans/wing_generic_3_1_1_wingwrap":"48618f849c7a183c61e5c2bebe5395d8c2d76d9e"}
def expected_rows():
 out={}
 for style in range(4):
  for armor in (0,1):
   for heavy in (0,1): out[f'generic_{style}_{armor}_{heavy}__30Hz']=(30,list(range(11,110))+[0,110,114,132])
  out[f'generic_{style}_1_1__60Hz']=(60,list(range(21,219))+[0,219,228,264])
 return out
def main(argv):
 p=argparse.ArgumentParser();p.add_argument('--root',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args(argv)
 root=a.root.resolve();r=json.loads((root/'native-flight-pose-report.json').read_bytes());expected=expected_rows()
 require(r.get('schema')=='sky0596-native-flight-pose-draft-v1','schema')
 require(all(r.get(k) is False for k in ('activation','productionEligible','receiptGenerated')),'unsafe stage')
 require(all(r.get(k)=='PENDING_REAL_GAMEPLAY_STAGE_OFF' for k in ('activeFlightControls','activeRecoveryRespawn')) and r.get('onlineAndSaves')=='PENDING_ISOLATED_GAMEPLAY_QA' and r.get('visualScreenshots')=='PENDING_NATIVE_RENDER','pending status')
 require(r.get('fixtures')==20 and r.get('paired')==2456 and r.get('airTicks')==2376,'native exact counts')
 variants=r['variants'];require(len(variants)==20 and {v['id'] for v in variants}==set(expected),'exact variant identities')
 expected_files=set()
 for v in variants:
  hz,ticks=expected[v['id']];require(v['hz']==hz and v['paired']==len(ticks) and v['airTicks']==(99 if hz==30 else 198) and v['wingGroups']==8,'actual variant coverage '+v['id'])
  require(all(v.get(k) is True for k in ('groundedStart','groundedEnd','opened','folded','negativeStageGate')),'grounding/wing/gate '+v['id'])
  require(5<v['minLeft']<=v['maxLeft']<50 and 5<v['minRight']<=v['maxRight']<50,'actual signed knees '+v['id'])
  require(1.20<=v['maxHeight']<=1.40 and v['forwardTravel']>2 and v['sideTravel']>.40 and v['upTravel']>=1.20 and v['downTravel']>=1.15 and abs(v['finalY']-v['groundY'])<.10,'actual controller movement '+v['id'])
  require(v['resource']=='AuthoredHumans/wing_generic_'+v['id'].split('__')[0].removeprefix('generic_')+'_wingwrap','exact resource '+v['id'])
  require(v.get('resourceGitBlob')==WING_BLOBS[v['resource']],'exact loaded Unity resource bytes '+v['id'])
  expected_files.update(f"{v['id']}__trajectory__{tick:04d}.bin.gz" for tick in ticks)
 folder=root/'paired';actual={x.name for x in folder.iterdir() if x.is_file()}
 require(actual==expected_files and len(actual)==2456,'exact native capture file coverage')
 results=[]
 for name in sorted(expected_files):
  result=exact_policy.check(GzipCapture(folder/name));require(len(result['groups'])==8,'body/wing group count');results.append(result)
  if len(results)%50==0:print('Native paired captures checked:',len(results),'/',len(expected_files),flush=True)
 g=[(a['capture'],x) for a in results for x in a['groups']]
 summary=dict(nativeCapturePairs=len(results),bodyWingGroupComparisons=len(g),rawAdded=sum(x['raw_added'] for _,x in g),rawRemoved=sum(x['raw_removed'] for _,x in g),meaningfulAdded=sum(x['meaningful_added'] for _,x in g),groupsWithMeaningful=sum(x['meaningful_added']>0 for _,x in g),maxNumericEnvelopeM=max(a['numeric_envelope_m'] for a in results),activation=False,productionEligible=False,activeFlightControls='PENDING_REAL_GAMEPLAY_STAGE_OFF',activeRecoveryRespawn='PENDING_REAL_GAMEPLAY_STAGE_OFF')
 # Keep all per-group raw pair counts and exact numerical policy evidence, even failures.
 a.output.write_text(json.dumps({'summary':summary,'all':results},indent=2))
 require(summary['bodyWingGroupComparisons']==19648 and summary['meaningfulAdded']==0 and summary['groupsWithMeaningful']==0 and summary['maxNumericEnvelopeM']<=1e-5,'native comparative new contacts')
 print(json.dumps(summary,sort_keys=True))
if __name__=='__main__':main(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:])
