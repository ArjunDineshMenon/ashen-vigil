"""Package generated artwork without changing its painted content.

Usage: python scripts/pack-art.py ATLAS.png SKY.png CONCEPT.png [FLAMES.png]
Pillow is an authoring dependency only; the browser needs no Python packages.
"""
from pathlib import Path
from PIL import Image
import json
import sys

atlas_path, sky_path, concept_path = map(Path, sys.argv[1:4])
out = Path('assets/graveyard')
out.mkdir(parents=True, exist_ok=True)
atlas = Image.open(atlas_path).convert('RGBA')
assert max(atlas.size) <= 2048
atlas.save(out / 'atlas.webp', quality=88, method=6)
Image.open(sky_path).convert('RGB').save(out / 'sky.webp', quality=86, method=6)
Image.open(concept_path).convert('RGB').save(out / 'concept-no-castles.webp', quality=90, method=6)
if len(sys.argv)>4:
    Image.open(sys.argv[4]).convert('RGBA').save(out / 'flames.webp',quality=87,method=6)
names = ['tree','tree-narrow','rock','earth','grave','cross','statue','arch',
         'coffin','chest','grass','roots','torso','head','arm','leg']
rects = {}
for index, name in enumerate(names):
    col, row = index % 4, index // 4
    x0, y0 = round(col*atlas.width/4), round(row*atlas.height/4)
    x1, y1 = round((col+1)*atlas.width/4), round((row+1)*atlas.height/4)
    cell = atlas.crop((x0,y0,x1,y1))
    box = cell.getchannel('A').point(lambda a: 255 if a>24 else 0).getbbox()
    if box:
        a,b,c,d = box
        rects[name] = [x0+a,y0+b,c-a,d-b]
# Use the fully opaque interior of the swatches for seamless clipped patterns.
rects['rock'] = [660,42,235,240]
rects['earth'] = [972,48,235,235]
(out / 'sprites.json').write_text(json.dumps(rects, indent=2)+'\n',encoding='utf-8')
runtime = ['atlas.webp','sky.webp','sprites.json'] + (['flames.webp'] if (out/'flames.webp').exists() else [])
print(json.dumps({'atlas':atlas.size,'runtime_bytes':sum((out/n).stat().st_size for n in runtime), 'sprites':len(rects)}))
