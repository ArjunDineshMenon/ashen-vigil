"""Package original generated cutouts without altering their painted content.

Usage: python scripts/pack-depths.py ARCHITECTURE.png DETAILS.png VAULTS.png
"""
from pathlib import Path
from PIL import Image
import json
import shutil
import sys

out = Path('assets/graveyard')
source = out / 'source'
source.mkdir(exist_ok=True)
for path, name in zip(sys.argv[1:], ['architecture', 'details', 'vaults']):
    shutil.copy2(path, source / f'{name}.png')
    image = Image.open(path)
    assert max(image.size) <= 2048
    image.save(out / f'{name}.webp', quality=89, method=6)

# Bounds include the whole prop, including small deviations from the grid.
architecture = {
    'tower': [165, 0, 340, 627],
    'burial-bay': [720, 0, 440, 627],
    'pillar': [200, 627, 230, 627],
    'sealed-door': [675, 625, 550, 615],
}
details = {
    'bell': [30, 0, 255, 330],
    'sarcophagus': [320, 75, 350, 230],
    'pedestal': [687, 30, 215, 280],
    'iron-gate': [970, 0, 250, 322],
    'bones': [0, 400, 350, 180],
    'chain': [430, 300, 70, 335],
    'sconce': [705, 310, 180, 335],
    'balustrade': [925, 390, 325, 208],
    'masonry': [42, 650, 250, 235],
    'slabs': [346, 650, 252, 235],
    'rubble': [617, 700, 340, 200],
    'banner': [990, 612, 225, 315],
    'ladder': [100, 900, 115, 350],
    'bridge': [295, 1010, 350, 195],
    'memorial': [698, 900, 185, 340],
    'lantern': [1025, 910, 160, 340],
}
manifest = {}
for sheet, rects in [('architecture', architecture), ('details', details)]:
    image = Image.open(out / f'{sheet}.webp')
    for name, rect in rects.items():
        x, y, w, h = rect
        assert x+w <= image.width and y+h <= image.height, name
        manifest[name] = {'sheet': sheet, 'rect': rect}
(out / 'depths-sprites.json').write_text(json.dumps(manifest, indent=2)+'\n', encoding='utf-8')
print(json.dumps({'new_runtime_bytes': sum((out / n).stat().st_size for n in
    ['architecture.webp', 'details.webp', 'vaults.webp', 'depths-sprites.json'])}))
