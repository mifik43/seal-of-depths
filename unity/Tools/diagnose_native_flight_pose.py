"""Diagnostic-only comparisons of native temporary pose hypotheses; no acceptance override."""
import argparse,collections,gzip,json,sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import check_animation_bvh as policy
from verify_native_flight_pose import GzipCapture
def main(argv):
 p=argparse.ArgumentParser();p.add_argument('--root',type=Path,required=True);p.add_argument('--output',type=Path,required=True);a=p.parse_args(argv)
 files=sorted(a.root.glob('*.bin.gz')); summaries=collections.defaultdict(lambda:collections.Counter()); bad=[]
 # 77 ticks at 30Hz and 24 at 60Hz for four variants = 173; five hypotheses.
 assert len(files)==865, f'actual diagnostic pairs {len(files)} !=865'
 for path in files:
  key=path.name.removesuffix('.bin.gz');id,tick,hip=key.split('__trajectory__')[0],key.split('__trajectory__')[1].split('__hip_')[0],key.split('__hip_')[1]
  assert hip in {'0','-12','-20','-28','-36'}
  result=policy.check(GzipCapture(path));assert len(result['groups'])==8
  groups=result['groups'];meaningful=sum(g['meaningful_added'] for g in groups);row=summaries[hip];row['pairs']+=1;row['meaningful']+=meaningful;row['bad_groups']+=sum(g['meaningful_added']>0 for g in groups)
  if meaningful:bad.append({'variant':id,'tick':tick,'hip':hip,'meaningful':meaningful,'groups':[g for g in groups if g['meaningful_added']]})
 a.output.write_text(json.dumps({'diagnosticOnly':True,'trialSummaries':summaries,'failedHypotheses':bad},indent=2))
 print('Diagnostic native temporary hypotheses:',json.dumps(summaries,sort_keys=True))
if __name__=='__main__':main(sys.argv[sys.argv.index('--')+1:])
