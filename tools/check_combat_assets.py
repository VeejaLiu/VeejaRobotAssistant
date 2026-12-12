#!/usr/bin/env python3
"""Static check only: no tModLoader/runtime claims."""
from pathlib import Path
from PIL import Image
import hashlib
import json
import re
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
art = root / 'Content/Combat'
from combat_components import rows
from combat_ui_text import STRINGS

items = {row[0] for row in rows} | {'CombatFolded'}
expected = items | {'CombatSentinel','CombatBubbles','CombatMeters','CombatChargerTile',
                    'CombatSpark','CombatReturnDisc','CombatFoldedTier2','CombatFoldedTier3'}
actual = {p.stem for p in art.glob('*.png')}
assert actual == expected, sorted(expected ^ actual)
measure = {}
for p in art.glob('*.png'):
    im = Image.open(p).convert('RGBA')
    alpha = im.getchannel('A')
    assert alpha.getbbox() and set(alpha.getdata()) <= {0,255}, p
    assert im.width % 2 == 0 and im.height % 2 == 0, p
    for y in range(0, im.height, 2):
        for x in range(0, im.width, 2):
            assert len(set(im.crop((x,y,x+2,y+2)).getdata())) == 1, (p,x,y)
    measure[p.stem] = im.size
assert measure['CombatSentinel'] == (80,72*16)
assert measure['CombatBubbles'] == (24,24*5)
assert measure['CombatMeters'] == (36,14)
assert measure['CombatChargerTile'] == (36,36)
atlas = Image.open(art/'CombatSentinel.png').convert('RGBA')
for i in range(16):
    f=atlas.crop((0,72*i,80,72*(i+1)))
    x0,y0,x1,y1=f.getchannel('A').getbbox()
    assert x0 > 0 and y0 > 0 and x1 < 80 and y1 < 72, i

loc_files=[root/f'Localization/{lang}_Mods.VeejaRobotAssistant.hjson' for lang in ('en-US','zh-Hans')]
for loc in loc_files:
    source=loc.read_text()
    for k in items:
        assert len(re.findall(rf'(?m)^\t{k}: {{\n\t\tDisplayName: .+\n\t\tTooltip: .+',source)) == 1, (loc,k)
    s=source.split('\nCombat: {\n',1)[1]
    matches=re.findall(r'(?m)^\t(\w+): (".*")$',s)
    assert len(matches)==len(STRINGS) and {k for k,_ in matches}==set(STRINGS), loc
    for k,v in matches:
        assert json.loads(v), (loc,k)

targets=list(art.glob('*.png')) + [art/'CombatComponents.cs'] + loc_files
def digests():
    return {p:hashlib.sha256(p.read_bytes()).digest() for p in targets}
before=digests()
for script in ('combat_components.py','combat_ui_text.py','draw_combat_art.py'):
    subprocess.run([sys.executable,str(root/'tools'/script)],check=True,timeout=5)
assert before==digests(), 'Generated files must be in sync and byte-identical.'
print(f'OK: {len(actual)} PNGs, 16 unclipped frames, {len(items)} item names/tooltips per language, deterministic regeneration.')
