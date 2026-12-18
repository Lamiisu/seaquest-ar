"""Buang latar putih dan bayangan abu-abu dari export ilustrasi Figma, lalu pangkas.

Hanya piksel netral terang yang tersambung ke pinggir gambar yang dibuang, jadi putih di
dalam hewan (garis ikan badut, mata) tetap ada.
Pakai: python remove_white.py <folder_masuk> <folder_keluar>
"""
import os
import sys
from collections import deque

from PIL import Image


def run(src, dst):
    im = Image.open(src).convert("RGBA")
    w, h = im.size
    px = im.load()

    def is_bg(x, y):
        r, g, b, a = px[x, y]
        if a < 20:
            return True
        return max(r, g, b) - min(r, g, b) <= 9 and min(r, g, b) >= 135

    seen = bytearray(w * h)
    q = deque()
    for x in range(w):
        q.extend([(x, 0), (x, h - 1)])
    for y in range(h):
        q.extend([(0, y), (w - 1, y)])
    while q:
        x, y = q.popleft()
        i = y * w + x
        if seen[i] or not is_bg(x, y):
            continue
        seen[i] = 1
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx]:
                q.append((nx, ny))
    alpha = im.getchannel("A")
    cut = Image.frombytes("L", (w, h), bytes(0 if s else 255 for s in seen))
    from PIL import ImageChops
    im.putalpha(ImageChops.multiply(alpha, cut))
    box = im.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()
    im.crop(box).save(dst)
    return im.crop(box).size


if __name__ == "__main__":
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(dst, exist_ok=True)
    for f in sorted(os.listdir(src)):
        if f[0].isdigit() and f.endswith(".png"):
            print(f, run(os.path.join(src, f), os.path.join(dst, f)))
