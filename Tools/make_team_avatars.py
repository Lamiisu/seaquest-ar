"""Potong foto tim jadi avatar bulat 512px untuk halaman About Us.
Sumber: Tools/foto_tim/*.jpg, hasil: Assets/_Project/Art/Tim/<nama>.png
Kotak potong (x, y, sisi) diatur manual per foto supaya wajah di tengah."""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
CROPS = {
    "lamis": (365, 495, 330),
    "adel": (355, 50, 540),
    "vey": (165, 5, 420),
}
SIZE, RING = 512, 14
CREAM = (255, 244, 214, 255)

for name, (x, y, s) in CROPS.items():
    img = Image.open(ROOT / "Tools/foto_tim" / f"{name}.jpg").convert("RGB")
    face = img.crop((x, y, x + s, y + s)).resize((SIZE, SIZE), Image.LANCZOS).convert("RGBA")
    big = SIZE * 4  # anti-alias masker
    mask = Image.new("L", (big, big), 0)
    ImageDraw.Draw(mask).ellipse((RING * 4, RING * 4, big - RING * 4, big - RING * 4), fill=255)
    mask = mask.resize((SIZE, SIZE), Image.LANCZOS)
    ring = Image.new("L", (big, big), 0)
    ImageDraw.Draw(ring).ellipse((0, 0, big, big), fill=255)
    ring = ring.resize((SIZE, SIZE), Image.LANCZOS)
    out = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    out.paste(Image.new("RGBA", (SIZE, SIZE), CREAM), (0, 0), ring)
    out.paste(face, (0, 0), mask)
    dest = ROOT / "Assets/_Project/Art/Tim" / f"{name}.png"
    out.save(dest)
    print(dest)
