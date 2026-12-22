"""Check the shipped sprite sheet index. Run from the repository root."""
from pathlib import Path
from hashlib import sha256
import json
from PIL import Image

root = Path(__file__).resolve().parents[1]
folder = root / "assets/cats/mili"


def normalized(image):
    # Transparent pixels have one identity. Assign each other color a number
    # by order of first appearance to ignore palette swaps.
    palette = {}
    values = memoryview(image.tobytes()).cast("I")
    return bytes(0 if not x >> 24 else palette.setdefault(x, len(palette) + 1)
                 for x in values)


def inspect():
    actions = json.loads((folder / "actions.json").read_text())
    raw, shapes, groups, names = set(), set(), set(), set()
    total = 0
    for action in actions:
        if action['id'] in names:
            raise ValueError(action['id'])
        names.add(action['id'])
        sequence = []
        for name in action["frames"]:
            with Image.open(folder / name) as source:
                image = source.convert("RGBA")
            if image.size != (96, 96) or not image.getbbox():
                raise ValueError(name)
            total += 1
            raw.add(sha256(image.tobytes()).digest())
            signature = min(normalized(image), normalized(image.transpose(Image.Transpose.FLIP_LEFT_RIGHT)))
            key = sha256(signature).digest()
            shapes.add(key)
            if key not in sequence:
                sequence.append(key)
        if len(sequence) < 2:
            raise ValueError(f"No movement in {action['id']}")
        groups.add(tuple(sequence))
    print(f"{len(actions)} actions, {len(groups)} distinct sequences")
    print(f"{total} listed frames, {len(raw)} unique RGBA frames, {len(shapes)} after mirror and palette normalization")
    if len(groups) < 150 or len(shapes) < 1500:
        raise ValueError("v3 art target missed")


if __name__ == "__main__":
    inspect()
