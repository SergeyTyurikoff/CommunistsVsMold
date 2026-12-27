"""Read-only validation of the three-file Standalone art experiment against a known Git base."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
from PIL import Image

ART='CommunistsVsMold/Assets/Games1/Resources/Games1Art/'
SELECTED=('gallery','service','wagon')


def expected_override(original):
    start=original.index(b'    buildTarget: Standalone\n')
    end=original.index(b'  - serializedVersion:',start)
    block=original[start:end]
    if block.count(b'    overridden: 0\n')!=1 or b'    textureFormat: -1\n' not in block or b'    textureCompression: 1\n' not in block:
        raise ValueError('baseline must be the expected auto-format normal-compression non-overridden Standalone block')
    return original[:start]+block.replace(b'    overridden: 0\n',b'    overridden: 1\n')+original[end:]


def estimate(w,h):
    if w<1 or h<1: raise ValueError('invalid dimensions')
    return {'rgba32_bytes':w*h*4,'bc1_payload_bytes':((w+3)//4)*((h+3)//4)*8}


def inspect(repo, base, proxy):
    git=lambda *args: subprocess.check_output(['git','-C',str(repo),*args])
    changes=set(git('diff','--name-only',base,'--',ART).decode().splitlines())
    changes.update(git('ls-files','--others','--exclude-standard','--',ART).decode().splitlines())
    intended={ART+n+'.png.meta' for n in SELECTED}
    if changes!=intended: raise ValueError(f'unexpected art changes: {sorted(changes.symmetric_difference(intended))}')
    rows={r['name']:r for r in proxy['rows']}
    if len(rows)!=len(proxy['rows']): raise ValueError('duplicate proxy records')
    result=[]
    for name in SELECTED:
        path=ART+name+'.png'; meta=path+'.meta'; data=(repo/path).read_bytes()
        original=git('show',f'{base}:{path}'); source_sha=hashlib.sha256(data).hexdigest()
        if data!=original or source_sha!=rows[name]['source_sha256']: raise ValueError(f'{name}: source bytes differ')
        if (repo/meta).read_bytes()!=expected_override(git('show',f'{base}:{meta}')): raise ValueError(f'{name}: unexpected importer settings')
        with Image.open(repo/path) as img:
            if img.convert('RGBA').getchannel('A').getextrema()!=(255,255): raise ValueError('transparent source')
            w,h=img.size
        sizes=estimate(w,h)
        if rows[name]['size']!=[w,h] or any(rows[name][k]!=v for k,v in sizes.items()): raise ValueError('proxy dimensions/payload differ')
        result.append({'name':name,'sha256':source_sha,'size':[w,h],**sizes,'potential_difference_bytes':sizes['rgba32_bytes']-sizes['bc1_payload_bytes']})
    return {'scope':'source bytes and import scope only, hypothetical BC1 payload, not Unity memory or FPS',
            'source_tree':git('rev-parse','HEAD^{tree}').decode().strip(),'baseline_tree':git('rev-parse',base+'^{tree}').decode().strip(),
            'verified':True,'rows':result,'one_background_difference_bytes':max(r['potential_difference_bytes'] for r in result),
            'all_three_difference_bytes':sum(r['potential_difference_bytes'] for r in result),
            'runtime_verified':False}


def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('repository',type=Path);p.add_argument('baseline');p.add_argument('proxy',type=Path);args=p.parse_args()
    print(json.dumps(inspect(args.repository.resolve(),args.baseline,json.loads(args.proxy.read_text())),indent=2))


if __name__=='__main__': main()
