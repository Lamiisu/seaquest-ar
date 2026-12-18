"""Potong karakter hewan dari latar biru buku (tanpa pustaka tambahan selain Pillow).

Latar berupa gradasi halus, tepi hewan tajam: banjiri dari pinggir gambar selama beda warna
antar piksel tetangga kecil, sisanya dianggap hewan. Diambil bagian terbesar, lubang diisi.
Pakai: python cutout.py <folder_masuk> <folder_keluar> [toleransi]
"""
import os
import sys
from collections import deque

from PIL import Image, ImageFilter


def flood(px, w, h, tol, anchor_tol):
    bg = bytearray(w * h)
    q = deque()
    for x in range(w):
        q.append((x, 0, px[x, 0])); q.append((x, h - 1, px[x, h - 1]))
    for y in range(h):
        q.append((0, y, px[0, y])); q.append((w - 1, y, px[w - 1, y]))
    for x, y, _ in q:
        bg[y * w + x] = 1
    while q:
        x, y, seed = q.popleft()
        c = px[x, y]
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not bg[ny * w + nx]:
                n = px[nx, ny]
                if (max(abs(n[i] - c[i]) for i in range(3)) <= tol
                        and max(abs(n[i] - seed[i]) for i in range(3)) <= anchor_tol):
                    bg[ny * w + nx] = 1
                    q.append((nx, ny, seed))
    return bg


def largest(fg, w, h):
    seen = bytearray(w * h)
    best = []
    for s in range(w * h):
        if fg[s] and not seen[s]:
            comp, q = [], [s]
            seen[s] = 1
            while q:
                i = q.pop()
                comp.append(i)
                x, y = i % w, i // w
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    j = ny * w + nx
                    if 0 <= nx < w and 0 <= ny < h and fg[j] and not seen[j]:
                        seen[j] = 1
                        q.append(j)
            if len(comp) > len(best):
                best = comp
    return set(best)


def cut(path, tol, anchor_tol):
    im = Image.open(path).convert("RGB")
    w, h = im.size
    px = im.filter(ImageFilter.MedianFilter(3)).load()
    bg = flood(px, w, h, tol, anchor_tol)
    fg = bytearray(0 if bg[i] else 1 for i in range(w * h))
    mask = Image.new("L", (w, h), 0)
    mask.putdata([0] * (w * h))
    data = [0] * (w * h)
    for i in largest(fg, w, h):
        data[i] = 255
    mask.putdata(data)
    # rapikan tepi: buka (buang serabut tipis) lalu haluskan
    mask = mask.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(0.7))
    out = im.convert("RGBA")
    out.putalpha(mask)
    return out.crop(mask.getbbox())


if __name__ == "__main__":
    src, dst = sys.argv[1], sys.argv[2]
    tol = int(sys.argv[3]) if len(sys.argv) > 3 else 6
    os.makedirs(dst, exist_ok=True)
    for f in sorted(os.listdir(src)):
        if f.endswith(".png") and "_x" not in f:
            o = cut(os.path.join(src, f), tol, 60)
            o.save(os.path.join(dst, f))
            print(f, o.size)
