"""Offline BC1/DXT1 proxy of five opaque game backgrounds; never edits source art.
Not Unity's compressor or a GPU-memory measurement. Requires ImageMagick, Pillow, numpy.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import subprocess
import tempfile
import numpy as np
from PIL import Image, ImageDraw

NAMES = ('gallery', 'service', 'gates', 'station', 'wagon')


def compare(source, work):
    with Image.open(source) as image:
        rgb = image.convert('RGB')
        if image.convert('RGBA').getchannel('A').getextrema() != (255, 255):
            raise ValueError(f'{source}: not opaque')
    w, h = rgb.size
    dds = work / (source.stem + '.dds')
    subprocess.run(['magick', str(source), '-alpha', 'off', '-define', 'dds:mipmaps=0',
                    '-define', 'dds:compression=dxt1', str(dds)], check=True)
    raw = dds.read_bytes()
    if raw[:4] != b'DDS ' or raw[84:88] != b'DXT1' or struct.unpack_from('<II', raw, 12) != (h,w):
        raise ValueError('not the requested same-size DXT1 stream')
    with Image.open(dds) as decoded:
        proxy = decoded.convert('RGB')
    # The 1280x720 canvas, 1:1 crop, not a rescaled full preview.
    a = np.asarray(rgb.resize((1280,720), Image.Resampling.BILINEAR), dtype=np.float32)
    b = np.asarray(proxy.resize((1280,720), Image.Resampling.BILINEAR), dtype=np.float32)
    delta = a-b
    rmse = float(np.sqrt(np.mean(delta**2)))
    grey = a.mean(axis=2)
    # Select a high-detail 224x160 region by mean gradient, away from border.
    scores = []
    for y in range(40,510,80):
        for x in range(40,1010,112):
            crop = grey[y:y+160,x:x+224]
            score = np.abs(np.diff(crop,axis=0)).mean()+np.abs(np.diff(crop,axis=1)).mean()
            scores.append((float(score),x,y))
    _,x,y=max(scores)
    roi=(x,y,x+224,y+160)
    blocks=((w+3)//4)*((h+3)//4)*8
    if len(raw)!=128+blocks:
        raise ValueError(f'unexpected DDS bytes {len(raw)} vs {128+blocks}')
    result={'name':source.stem,'size':[w,h],'source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),
            'rgba32_bytes':w*h*4,'bc1_payload_bytes':blocks,'dds_bytes':len(raw),
            'display_rgb_mae':float(np.abs(delta).mean()),'display_rgb_rmse':rmse,
            'display_psnr_db':float(20*np.log10(255/rmse)) if rmse else None,
            'detail_crop_xywh':[x,y,224,160], 'detail_rgb_mae':float(np.abs(delta[y:y+160,x:x+224]).mean())}
    return result, Image.fromarray(a.astype('uint8')).crop(roi), Image.fromarray(b.astype('uint8')).crop(roi)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('art',type=Path);parser.add_argument('out',type=Path)
    args=parser.parse_args(); art=args.art.resolve(); out=args.out.resolve()
    if out == art or art in out.parents:
        raise ValueError('output cannot be inside the source art directory')
    out.mkdir(parents=True,exist_ok=False)
    sheet=Image.new('RGB',(480, len(NAMES)*192),'#eeeeee'); draw=ImageDraw.Draw(sheet)
    rows=[]
    with tempfile.TemporaryDirectory() as temp:
        for i,name in enumerate(NAMES):
            row,a,b=compare(art/(name+'.png'),Path(temp));rows.append(row)
            y=i*192;draw.text((8,y+5),name+' A original',fill='black');draw.text((244,y+5),'B BC1 proxy',fill='black')
            sheet.paste(a,(8,y+25));sheet.paste(b,(244,y+25))
    sheet.save(out/'art-ab-crops.png')
    totals={key:sum(row[key] for row in rows) for key in ('rgba32_bytes','bc1_payload_bytes')}
    (out/'art-ab.json').write_text(json.dumps({'scope':'offline BC1 proxy, not Unity import or VRAM', 'rows':rows,'totals':totals},indent=2)+'\n')
    print(json.dumps(totals))


if __name__=='__main__': main()
