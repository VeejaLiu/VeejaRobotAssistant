#!/usr/bin/env python3
"""Static check only: no tModLoader/runtime claims."""
from pathlib import Path
from PIL import Image
import tempfile
import shutil
import re
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
art = root / 'Content/Robots/Combat'
from combat_components import rows
from combat_ui_text import STRINGS

items = {row[0] for row in rows} | {'CombatFolded'}
expected = items | {'CombatSentinel','CombatSentinelTier2','CombatSentinelTier3','CombatBubbles',
                    'CombatSpark','CombatReturnDisc','CombatFoldedTier2','CombatFoldedTier3'}
actual = {p.stem for p in art.glob('*.png')}
assert actual - {'LogicCircuit','NanoMatrix'} == expected, sorted(expected ^ actual)
chips = [row for row in rows if row[3]]
assert len(chips) == 8
for branch in ("Fire", "Supply", "Armor", "Repair"):
    low, high = [row for row in chips if row[3] == branch]
    assert low[4] == 1 and low[5][0] == "m:BlankBoard"
    assert high[4] == 2 and high[5] == ["m:" + low[0], "g:GoldTier:5", f"g:{branch}Gem:3"]
for loc in (root / "Localization").glob("*.hjson"):
    source = loc.read_text(encoding="utf-8")
    for key, *_ in chips:
        assert len(re.findall(rf'(?m)^\t{key}: {{\n\t\tDisplayName: .+\n\t\tTooltip: .+', source)) == 1, (loc, key)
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
assert all(measure[k] == (42, 42) for k, *_ in chips)
assert len({(art / (k + '.png')).read_bytes() for k, *_ in chips}) == 8
assert measure['CombatBubbles'] == (24,24*4)
for name in ('CombatSentinel','CombatSentinelTier2','CombatSentinelTier3'):
    assert measure[name] == (80,72*24)
    atlas = Image.open(art/(name+'.png')).convert('RGBA')
    frames=set()
    for i in range(24):
        f=atlas.crop((0,72*i,80,72*(i+1)))
        x0,y0,x1,y1=f.getchannel('A').getbbox()
        assert x0 > 0 and y0 > 0 and x1 < 80 and y1 < 72, (name,i)
        frames.add(f.tobytes())
    assert len(frames)==24, name

loc_files=[root/f'Localization/{lang}_Mods.VeejaRobotAssistant.hjson' for lang in ('en-US','zh-Hans')]
for loc in loc_files:
    source=loc.read_text(encoding='utf-8')
    for k in items:
        assert len(re.findall(rf'(?m)^\t{k}: {{\n\t\tDisplayName: .+\n\t\tTooltip:\s+\S+',source)) == 1, (loc,k)
    s=source.split('\nCombat: {\n',1)[1]
    matches=re.findall(r'(?m)^\t(\w+):\s+(.+)$',s.split('\n}',1)[0])
    assert len(matches)==len(STRINGS) and {k for k,_ in matches}==set(STRINGS), loc

# Regenerate in isolation so validation never rewrites the developer's localization or art.
with tempfile.TemporaryDirectory() as tmp:
    sandbox=Path(tmp)
    (sandbox/'tools').mkdir()
    (sandbox/'Content/Robots/Combat/Equipment').mkdir(parents=True)
    for script in ('combat_components.py','draw_combat_art.py'):
        shutil.copy(root/'tools'/script,sandbox/'tools')
    subprocess.run([sys.executable,'-X','utf8','-c',
                    'import combat_components as c, draw_combat_art as a; c.write_components(); a.main()'],
                   cwd=sandbox/'tools',check=True,timeout=15)
    for name in expected:
        with Image.open(art/(name+'.png')) as src, Image.open(sandbox/'Content/Robots/Combat'/(name+'.png')) as gen:
            assert src.size==gen.size and src.convert('RGBA').tobytes()==gen.convert('RGBA').tobytes(), name
    assert (art/'Equipment/CombatComponents.cs').read_text(encoding='utf-8') == (sandbox/'Content/Robots/Combat/Equipment/CombatComponents.cs').read_text(encoding='utf-8')
print(f'OK: 72 distinct unclipped frames, {len(items)} item names/tooltips per language, deterministic regeneration.')
