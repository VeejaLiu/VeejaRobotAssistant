"""Validate shipped robot PNGs without third-party Python dependencies."""
from pathlib import Path
import struct
import zlib


def read_png(path):
    data = path.read_bytes()
    assert data[:8] == b"\x89PNG\r\n\x1a\n", path
    offset, compressed = 8, bytearray()
    while offset < len(data):
        size = struct.unpack_from(">I", data, offset)[0]
        kind = data[offset + 4:offset + 8]
        chunk = data[offset + 8:offset + 8 + size]
        if kind == b"IHDR":
            width, height, depth, color, _, _, interlace = struct.unpack(">IIBBBBB", chunk)
        elif kind == b"IDAT":
            compressed.extend(chunk)
        offset += size + 12
    assert depth == 8 and color in (2, 6) and interlace == 0, (path, "Expected RGB8/RGBA8, noninterlaced")
    channels = 4 if color == 6 else 3
    rows = zlib.decompress(compressed)
    stride, previous, pixels = width * channels, bytearray(width * channels), bytearray()
    assert len(rows) == (stride + 1) * height
    for y in range(height):
        start = y * (stride + 1)
        mode, row = rows[start], bytearray(rows[start + 1:start + 1 + stride])
        for x in range(stride):
            left = row[x - channels] if x >= channels else 0
            up = previous[x]
            corner = previous[x - channels] if x >= channels else 0
            if mode == 1:
                prediction = left
            elif mode == 2:
                prediction = up
            elif mode == 3:
                prediction = (left + up) // 2
            elif mode == 4:
                p = left + up - corner
                distances = (abs(p - left), abs(p - up), abs(p - corner))
                prediction = (left, up, corner)[distances.index(min(distances))]
            else:
                assert mode == 0, mode
                prediction = 0
            row[x] = (row[x] + prediction) & 255
        if channels == 4:
            pixels.extend(row)
        else:
            for x in range(0, stride, 3):
                pixels.extend(row[x:x+3])
                pixels.append(255)
        previous = row
    return (width, height), bytes(pixels)


if __name__ == "__main__":
    root = Path(__file__).resolve().parents[1]
    expected = {
        "Content/NPCs/GardenSentinelRobot.png": ((80, 36 * 72), 12),
        "Content/NPCs/WoodlandSentinelRobot.png": ((80, 32 * 72), 11),
        "Content/Items/GardenSentinelRemote.png": ((46, 44), 12),
        "Content/Items/WoodlandSentinelRemote.png": ((42, 44), 11),
        "icon.png": ((80, 80), 9),
    }
    for name, (dimensions, max_colors) in expected.items():
        actual, pixels = read_png(root / name)
        assert actual == dimensions, (name, actual, dimensions)
        alphas = set(pixels[3::4])
        assert alphas <= {0, 255}, (name, "Nonbinary alpha", alphas)
        colors = {pixels[i:i+3] for i in range(0, len(pixels), 4) if pixels[i+3]}
        assert len(colors) <= max_colors, (name, "Palette exceeded", len(colors))
        print(f"PASS {name}: {actual[0]}x{actual[1]}, binary alpha, {len(colors)} colors")
