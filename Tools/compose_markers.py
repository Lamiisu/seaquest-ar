"""Susun marker kaya detail bergaya buku: karakter hewan asli di atas dasar laut bertekstur.

Vuforia mencari sudut dan tepi tajam berkontras tinggi, jadi ditambahkan karang bercabang,
batu bersegi, kerikil, rumput laut, gelembung bergaris, garis luar hewan, dan tekstur badan.
Tiap hewan memakai benih acak sendiri supaya gambarnya tidak mirip satu sama lain.
Pakai: python compose_markers.py <folder_potongan> <folder_keluar>
"""
import math
import os
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

S = 2  # supersampling
NAVY = (9, 30, 56)
CORAL = [(255, 107, 74), (255, 150, 90), (255, 196, 150), (232, 78, 110), (250, 224, 190)]
WEED = [(60, 160, 100), (130, 200, 90), (34, 110, 80)]
ROCK = [(38, 66, 92), (86, 118, 140), (150, 170, 178), (24, 44, 66)]
PEBBLE = [(250, 232, 196), (150, 112, 70), (214, 180, 130), (96, 70, 52), (255, 250, 235)]

# bintik/sisik di badan: (warna gelap, warna terang)
SKIN = {
    "02_ikan_badut": ((150, 52, 10), (255, 190, 110)),
    "03_ikan_kakatua": ((6, 70, 100), (160, 245, 232)),
    "04_ikan_kupu_kupu": ((168, 108, 0), (255, 244, 170)),
    "05_penyu_hijau": ((36, 52, 18), (200, 214, 130)),
    "06_bintang_laut": ((160, 48, 20), (255, 206, 160)),
    "07_gurita": ((100, 28, 18), (255, 170, 130)),
    "08_kuda_laut": ((112, 64, 8), (255, 222, 140)),
    "09_anemon_laut": ((120, 16, 66), (255, 196, 220)),
    "10_kerang_raksasa": ((146, 112, 70), (255, 252, 236)),
}


def gradient(w, h):
    im = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(im)
    top, mid, bot = (34, 138, 184), (14, 84, 134), (5, 36, 68)
    for y in range(h):
        t = y / h
        a, b, k = (top, mid, t * 2) if t < 0.5 else (mid, bot, (t - 0.5) * 2)
        d.line([(0, y), (w, y)], fill=tuple(int(a[i] + (b[i] - a[i]) * k) for i in range(3)))
    rays = Image.new("L", (w, h), 0)
    rd = ImageDraw.Draw(rays)
    for x in range(int(w * 0.1), w, int(w * 0.23)):
        rd.polygon([(x, 0), (x + w * 0.07, 0), (x - w * 0.12, h), (x - w * 0.22, h)], fill=34)
    im.paste(Image.new("RGB", (w, h), (200, 240, 255)), (0, 0), rays)
    return im


def branch(d, rng, x, y, ang, length, width, depth, color):
    x2 = x + math.cos(ang) * length
    y2 = y - math.sin(ang) * length
    d.line([(x, y), (x2, y2)], fill=NAVY, width=int(width + 7 * S))
    d.line([(x, y), (x2, y2)], fill=color, width=int(width))
    r = width / 2
    d.ellipse([x2 - r, y2 - r, x2 + r, y2 + r], fill=color)
    for _ in range(int(length / (22 * S))):
        t = rng.random()
        px, py = x + (x2 - x) * t, y + (y2 - y) * t
        q = rng.uniform(2.5, 4.5) * S
        d.ellipse([px - q, py - q, px + q, py + q], fill=rng.choice([NAVY, (255, 244, 224)]))
    if depth > 0:
        for sign in (1, -1):
            branch(d, rng, x2, y2, ang + sign * rng.uniform(0.35, 0.75), length * rng.uniform(0.62, 0.8),
                   width * 0.74, depth - 1, color)


def rock(d, rng, cx, cy, r):
    n = rng.randint(7, 10)
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n + rng.uniform(-0.2, 0.2)
        k = rng.uniform(0.65, 1.1)
        pts.append((cx + math.cos(a) * r * k, cy + math.sin(a) * r * k * 0.72))
    hub = (cx + rng.uniform(-0.25, 0.25) * r, cy + rng.uniform(-0.3, 0.1) * r)
    for i in range(n):
        d.polygon([hub, pts[i], pts[(i + 1) % n]], fill=rng.choice(ROCK))
        d.line([hub, pts[i]], fill=NAVY, width=3 * S)
    d.line(pts + [pts[0]], fill=NAVY, width=4 * S)


def weed(d, rng, x, y, height, color):
    pts, phase = [], rng.uniform(0, 6)
    for i in range(15):
        pts.append((x + math.sin(i * 0.8 + phase) * 16 * S, y - height * i / 14))
    for i in range(14):
        w = int((16 - i) * S)
        d.line([pts[i], pts[i + 1]], fill=NAVY, width=w + 5 * S)
        d.line([pts[i], pts[i + 1]], fill=color, width=w)
        if i % 2:
            side = 1 if (i // 2) % 2 else -1
            px, py = pts[i]
            leaf = [(px, py), (px + side * 34 * S, py - 22 * S), (px + side * 12 * S, py + 4 * S)]
            d.polygon(leaf, fill=color, outline=NAVY, width=3 * S)


def shell(d, rng, cx, cy, r, color):
    base = (cx, cy + r * 0.6)
    pts = [(cx + math.cos(math.pi * (1 - i / 7)) * r, cy - math.sin(math.pi * (0.08 + i / 7 * 0.84)) * r)
           for i in range(8)]
    d.polygon([base] + pts, fill=color, outline=NAVY, width=3 * S)
    for p in pts[1:-1]:
        d.line([base, p], fill=NAVY, width=3 * S)


def little_star(d, rng, cx, cy, r, color):
    rot = rng.uniform(0, 1)
    pts = []
    for i in range(10):
        a = rot + i * math.pi / 5
        k = r if i % 2 == 0 else r * 0.42
        pts.append((cx + math.cos(a) * k, cy + math.sin(a) * k))
    d.polygon(pts, fill=color, outline=NAVY, width=3 * S)


def scene(w, h, rng, skip_star):
    im = gradient(w, h)
    d = ImageDraw.Draw(im)
    floor = h * 0.78
    # titik dan gelembung di air, tidak seragam
    for _ in range(70):
        x, y = rng.uniform(0, w), rng.uniform(0, floor)
        r = rng.uniform(3, 7) * S
        d.polygon([(x, y - r), (x + r * 0.6, y), (x, y + r), (x - r * 0.6, y)], fill=rng.choice([(190, 232, 245), (8, 52, 86)]))
    for _ in range(14):
        x = rng.choice([rng.uniform(0, w * 0.22), rng.uniform(w * 0.78, w), rng.uniform(0, w)])
        y = rng.uniform(0, h * 0.2) if w * 0.22 < x < w * 0.78 else rng.uniform(0, floor)
        r = rng.uniform(9, 24) * S
        d.ellipse([x - r, y - r, x + r, y + r], outline=(215, 244, 255), width=4 * S)
        d.ellipse([x - r * 0.5, y - r * 0.55, x - r * 0.1, y - r * 0.15], fill=(240, 252, 255))
    # pasir
    edge = [(i * w / 12, floor + rng.uniform(-18, 22) * S) for i in range(13)]
    d.polygon([(0, h)] + edge + [(w, h)], fill=(224, 192, 140))
    d.line(edge, fill=NAVY, width=4 * S)
    for _ in range(420):
        x, y = rng.uniform(0, w), rng.uniform(floor + 14 * S, h)
        r = rng.uniform(3, 10) * S
        pts = [(x + math.cos(a) * r * rng.uniform(0.6, 1.2), y + math.sin(a) * r * rng.uniform(0.5, 0.9))
               for a in (0, 1.4, 2.6, 3.9, 5.2)]
        d.polygon(pts, fill=rng.choice(PEBBLE), outline=NAVY)
    # batu dan karang di kiri-kanan
    for side in (0, 1):
        for i in range(3):
            x = rng.uniform(0.0, 0.2) * w + side * 0.8 * w
            rock(d, rng, x, floor + rng.uniform(-10, 60) * S, rng.uniform(55, 105) * S)
        for i in range(3):
            x = (0.05 + i * 0.07 + rng.uniform(-0.02, 0.02)) * w
            x = w - x if side else x
            tall = h * rng.uniform(0.10, 0.19) * (1.25 if i == 0 else 1.0)
            branch(d, rng, x, floor + 20 * S, math.pi / 2 + rng.uniform(-0.25, 0.25), tall,
                   rng.uniform(20, 28) * S, 3, rng.choice(CORAL))
        for i in range(2):
            x = rng.uniform(0.01, 0.1) * w
            x = w - x if side else x
            weed(d, rng, x, floor + 10 * S, h * rng.uniform(0.35, 0.6), rng.choice(WEED))
    for _ in range(5):
        rock(d, rng, rng.uniform(0.22, 0.78) * w, rng.uniform(floor + 40 * S, h), rng.uniform(22, 44) * S)
    for _ in range(9):
        x, y = rng.uniform(0.08, 0.92) * w, rng.uniform(floor + 35 * S, h - 25 * S)
        kind = rng.choice(["shell", "shell", "weed"] if skip_star else ["shell", "star", "weed"])
        if kind == "shell":
            shell(d, rng, x, y, rng.uniform(20, 36) * S, rng.choice(CORAL))
        elif kind == "star":
            little_star(d, rng, x, y, rng.uniform(20, 32) * S, rng.choice(CORAL))
        else:
            weed(d, rng, x, y + 18 * S, rng.uniform(60, 110) * S, rng.choice(WEED))
    return im


def textured(animal, name, rng):
    """Tambah sisik/bintik tajam di dalam siluet, tanpa menutupi detail gelap (mata, garis)."""
    dark, light = SKIN[name]
    w, h = animal.size
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    step = max(w, h) / 17
    row = 0
    y = step * 0.5
    while y < h:
        x = (row % 2) * step * 0.5
        while x < w:
            px, py = x + rng.uniform(-0.2, 0.2) * step, y + rng.uniform(-0.2, 0.2) * step
            r = step * rng.uniform(0.2, 0.34)
            color = rng.choice([dark, dark, light]) + (235,)
            if name in ("02_ikan_badut", "03_ikan_kakatua", "04_ikan_kupu_kupu"):
                d.line([(px - r, py - r), (px + r * 0.7, py), (px - r, py + r)], fill=color, width=max(3, int(step * 0.09)))
            elif name in ("05_penyu_hijau", "10_kerang_raksasa", "08_kuda_laut"):
                pts = [(px + math.cos(a) * r, py + math.sin(a) * r) for a in
                       (rng.uniform(0, 1), rng.uniform(1.7, 2.7), rng.uniform(3.4, 4.2), rng.uniform(4.9, 5.8))]
                d.polygon(pts, fill=color)
            else:
                pts = [(px + math.cos(i * 2.094 + px) * r, py + math.sin(i * 2.094 + px) * r) for i in range(3)]
                d.polygon(pts, fill=color)
            x += step
        y += step * 0.85
        row += 1
    inner = animal.getchannel("A").filter(ImageFilter.MinFilter(9))
    lum = animal.convert("L")
    # hanya di bagian yang tidak gelap dan tidak putih murni
    keep = lum.point(lambda v: 255 if 55 < v < 236 else 0).filter(ImageFilter.MinFilter(7))
    layer.putalpha(ImageChops.multiply(ImageChops.multiply(layer.getchannel("A"), inner), keep))
    out = animal.copy()
    out.alpha_composite(layer)
    out.putalpha(animal.getchannel("A"))
    return out


def compose(name, cut_path, seed):
    rng = random.Random(seed)
    animal = Image.open(cut_path).convert("RGBA")
    portrait = animal.height > animal.width * 1.15
    W, H = (960, 1100) if portrait else (1200, 900)
    w, h = W * S, H * S
    im = scene(w, h, rng, name == "06_bintang_laut").convert("RGBA")

    k = min(w * 0.64 / animal.width, h * 0.62 / animal.height)
    animal = animal.resize((int(animal.width * k), int(animal.height * k)), Image.LANCZOS)
    animal = animal.filter(ImageFilter.UnsharpMask(radius=3, percent=130, threshold=2))
    animal = textured(animal, name, rng)

    x = (w - animal.width) // 2
    y = int(h * 0.44 - animal.height / 2)
    alpha = Image.new("L", (w, h), 0)
    alpha.paste(animal.getchannel("A").point(lambda v: 255 if v > 128 else 0), (x, y))
    small = alpha.resize((w // 4, h // 4), Image.NEAREST)
    white = (small.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(3))
             .resize((w, h), Image.BICUBIC).point(lambda v: 255 if v > 110 else 0))
    navy = (small.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(2))
            .resize((w, h), Image.BICUBIC).point(lambda v: 255 if v > 118 else 0))
    im.paste((236, 248, 255), (0, 0), white)
    im.paste(NAVY, (0, 0), navy)
    im.alpha_composite(animal, (x, y))
    return im.convert("RGB").resize((W * 4 // 3, H * 4 // 3), Image.LANCZOS)  # 1600 px untuk cetak tajam


def main():
    src, dst = sys.argv[1], sys.argv[2]
    only = sys.argv[3:]
    os.makedirs(dst, exist_ok=True)
    for i, name in enumerate(sorted(SKIN)):
        if only and name not in only:
            continue
        out = compose(name, os.path.join(src, name + ".png"), 100 + i * 17)
        path = os.path.join(dst, name + ".jpg")
        out.save(path, quality=92)
        print(name, out.size, os.path.getsize(path) // 1024, "KB")


if __name__ == "__main__":
    main()
