"""Package existing artwork for Unity's native PNG texture importer."""
from pathlib import Path
from PIL import Image
import json

root = Path(__file__).resolve().parent.parent
target = root / 'unity/AshenVigil/Assets/Resources/Art'
target.mkdir(parents=True, exist_ok=True)
for name in ['atlas', 'sky', 'flames', 'architecture', 'details', 'vaults', 'undead', 'concept-no-castles']:
    with Image.open(root / f'assets/graveyard/{name}.webp') as im:
        im.save(target / f'{name}.png', optimize=True)
for name in ['leather', 'parchment']:
    with Image.open(root / f'assets/interface/{name}.webp') as im:
        im.save(target / f'{name}.png', optimize=True)
sprites = json.loads((root / 'assets/graveyard/sprites.json').read_text())
with Image.open(root / 'assets/graveyard/atlas.webp') as im:
    for name in ['earth', 'rock']:
        x,y,w,h = sprites[name]
        im.crop((x,y,x+w,y+h)).save(target / f'{name}-tile.png')
print('Packaged existing artwork as PNG textures; originals retained.')
