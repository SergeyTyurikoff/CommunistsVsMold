"""Summarize optional G1ART logs; no FPS inference from source images or missing samples."""
import argparse
import collections
import json
from pathlib import Path
import re
import statistics

FIELDS={'chapter','scene','cache','textures','cached_native_bytes','unity_allocated_bytes','median_ms','p95_ms','max_ms','sweep'}


def summarize(lines):
    groups=collections.defaultdict(list); loads={}; load_counts=collections.Counter(); trims=[]; sweeps=[]; boundaries={}; sweep_boundaries=set()
    for line in lines:
        match=re.search(r'G1ART (sample|load|trim|sweep) (.*)',line)
        if not match: continue
        kind,body=match.groups(); fields=dict(re.findall(r'(\w+)=([^\s]+)',body))
        if kind=='load':
            if {'name','size','format','native_bytes'}<=fields.keys():
                loads[fields['name']]=fields; load_counts[fields['name']]+=1
        elif kind=='trim':
            trims.append(fields)
            if 'boundary' in fields:
                boundary=fields['boundary']
                if boundary in boundaries: raise ValueError('duplicate trim boundary')
                boundaries[boundary]=fields.get('chapter')
        elif kind=='sweep':
            boundary=fields.get('boundary')
            if (boundary not in boundaries or fields.get('chapter')!=boundaries[boundary]
                    or boundary in sweep_boundaries or fields.get('state') not in ('started','deferred')):
                raise ValueError('sweep not uniquely associated with a chapter trim')
            sweep_boundaries.add(boundary); sweeps.append(fields)
        else:
            if not FIELDS<=fields.keys(): raise ValueError('incomplete sample')
            for k in ('textures','cached_native_bytes','unity_allocated_bytes'):
                fields[k]=int(fields[k]);
                if fields[k]<0: raise ValueError('negative size')
            for k in ('median_ms','p95_ms','max_ms'): fields[k]=float(fields[k])
            if not 0<=fields['median_ms']<=fields['p95_ms']<=fields['max_ms']: raise ValueError('invalid timings')
            if fields['cache'] not in ('True','False'): raise ValueError('unknown cache setting')
            groups[(fields['chapter'],fields['cache'])].append(fields)
    if not groups: raise ValueError('no G1ART samples: profiling must be enabled and run long enough')
    return {'scope':'sampled 120-frame windows; summary is not a continuous percentile or total GPU memory',
            'windows':[{'chapter':chapter,'cache':cache,'sample_windows':len(rows),
                        'median_of_window_medians_ms':statistics.median(r['median_ms'] for r in rows),
                        'worst_window_p95_ms':max(r['p95_ms'] for r in rows),
                        'max_sampled_frame_ms':max(r['max_ms'] for r in rows),
                        'peak_cached_textures':max(r['textures'] for r in rows),
                        'peak_cached_native_bytes':max(r['cached_native_bytes'] for r in rows),
                        'peak_unity_allocated_bytes':max(r['unity_allocated_bytes'] for r in rows)}
                       for (chapter,cache),rows in sorted(groups.items())],
            'latest_load_by_name':loads,'load_counts':dict(load_counts),'trim_events':trims,'sweep_events':sweeps}


def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('log',type=Path);args=p.parse_args()
    print(json.dumps(summarize(args.log.read_text(encoding='utf-8-sig',errors='replace').splitlines()),indent=2))


if __name__=='__main__': main()
