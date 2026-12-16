"""Render the unassigned chassis on the same 2x pixel grid as folded workers."""
from pathlib import Path
from PIL import Image, ImageDraw

palette = {
    'k': '#17192e', 'd': '#353954', 'm': '#626d86', 's': '#9aaec0',
    'h': '#e0edf1', 'b': '#793f34', 'c': '#ca7043', 'o': '#ffa95b',
    'v': '#21263d', 'y': '#ffe394',
}
image = Image.new('RGBA', (20, 18))
draw = ImageDraw.Draw(image)


def box(x, y, right, bottom, color):
    draw.rectangle((x, y, right, bottom), fill=palette[color])


# Recessed feet and copper shoulder couplings.
for x in (3, 11):
    box(x, 13, x + 5, 17, 'k')
    box(x + 1, 14, x + 4, 16, 'm')
    box(x + 1, 14, x + 4, 14, 's')
    box(x + 1, 16, x + 4, 16, 'd')
for x in (0, 15):
    box(x, 9, x + 4, 14, 'k')
    box(x + 1, 8, x + 3, 15, 'k')
    box(x + 1, 9, x + 3, 13, 'b')
    box(x + 1, 9, x + 3, 10, 'o')
    box(x + 1, 10, x + 2, 12, 'c')
    box(x + 1, 13, x + 3, 14, 'm')
    box(x + 1, 13, x + 2, 13, 'h')
box(4, 7, 15, 15, 'k')
box(5, 9, 14, 14, 'm')
box(6, 10, 13, 13, 's')
box(7, 10, 12, 14, 'd')
box(8, 11, 11, 13, 'b')
box(9, 11, 10, 13, 'o')
box(8, 12, 11, 12, 'o')
box(9, 12, 10, 12, 'y')
# Beveled silver shell and inactive visor.
box(2, 2, 17, 8, 'k')
box(3, 1, 16, 9, 'k')
box(5, 0, 14, 10, 'k')
box(3, 3, 16, 7, 'm')
box(4, 2, 15, 8, 's')
box(5, 1, 14, 2, 'h')
box(6, 2, 14, 2, 's')
box(4, 3, 15, 7, 'k')
box(5, 4, 14, 6, 'v')
box(5, 4, 8, 4, 'd')
box(6, 9, 13, 9, 'm')
for x in (2, 16):
    box(x, 4, x + 1, 6, 'c')
    box(x, 4, x + 1, 4, 'o')
out = Path(__file__).resolve().parents[1] / 'Content/Robots/Shared/BlankRobot.png'
image.resize((40, 36), Image.Resampling.NEAREST).save(out)
