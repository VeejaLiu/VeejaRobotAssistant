"""Verify the shipped badge or render it with Pillow on any desktop OS."""
import argparse
import hashlib
from pathlib import Path

mod = Path(__file__).resolve().parents[1]
badge = mod / "tools/robot_badge.png"
frame = mod.parents[1] / "branding/mini-frame.png"
target = mod / "icon_small.png"

# GDI+ and Pillow resample differently. Accept the exact original release
# only while both of its source files also match.
original = {
    badge: "f6d79519d3a85d706c596e05fea97df0b63c3c063e132478f92cf3faeda14e4f",
    frame: "c89154cc39362d33ff5abb2ee6b683b11318916d7d6d7e003fd60fb6db5ae6b5",
    target: "164b28670c07c94e85a09e0a04e4f29bf92587c95602f31cf647291d352147eb",
}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Verify without writing files")
    args = parser.parse_args()
    if args.check and all(hashlib.sha256(p.read_bytes()).hexdigest() == digest
                          for p, digest in original.items()):
        print("PASS original badge, frame and icon")
        return
    try:
        from PIL import Image
    except ImportError:
        parser.error("Install Pillow 10 or later to render or compare updated artwork.")
    art = Image.open(badge).convert("RGBA")
    border = Image.open(frame).convert("RGBA")
    if art.size != (120, 120) or border.size != (30, 30):
        parser.error("Expected a 120×120 badge and a 30×30 frame")
    icon = Image.new("RGBA", border.size, (30, 0, 106, 255))
    icon.alpha_composite(art.resize((28, 26), Image.Resampling.LANCZOS), (0, 1))
    icon.paste(border, (0, 0), border.getchannel("A").point(lambda a: 255 if a else 0))
    if not args.check:
        icon.save(target)
    actual = Image.open(target).convert("RGBA")
    if actual.size != icon.size or actual.tobytes() != icon.tobytes():
        parser.error("Icon differs. Re-run without --check to regenerate it.")
    print("PASS icon_small.png")


if __name__ == "__main__":
    main()
