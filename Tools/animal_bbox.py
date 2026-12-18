"""Cari kotak pembatas karakter hewan secara otomatis di tangkapan ilustrasi kiri.

Latar halaman buku biru (hue 190-250). Piksel yang bukan biru, atau biru-kehijauan terang
(ikan kakatua), dianggap bagian hewan. Area judul (atas) dan pasir (bawah) diabaikan.
Pakai: python animal_bbox.py <folder_left>  -> mencetak BOXES untuk animal_markers.py
"""
import colorsys
import os
import sys

from PIL import Image

TOP, BOTTOM = 145, 440   # di bawah tagline, di atas pasir
MARGIN = 12

src = sys.argv[1]
for f in sorted(os.listdir(src)):
    if not f.endswith(".png"):
        continue
    im = Image.open(os.path.join(src, f)).convert("RGB")
    w, h = im.size
    px = im.load()
    xs, ys = [], []
    for y in range(TOP, min(BOTTOM, h)):
        for x in range(w):
            r, g, b = (c / 255 for c in px[x, y])
            hh, s, v = colorsys.rgb_to_hsv(r, g, b)
            hue = hh * 360
            blue_bg = 185 <= hue <= 255 and not (v > 0.75 and s > 0.55 and hue < 200)
            if s < 0.25 and v > 0.85:      # krem/putih (kerang, garis ikan badut)
                blue_bg = False
            if s < 0.25 and v < 0.85:
                blue_bg = True             # sinar cahaya pucat / gelembung
            if not blue_bg:
                xs.append(x)
                ys.append(y)
    # buang pencilan: ambil persentil 0,5% - 99,5%
    xs.sort(); ys.sort()
    k = max(1, len(xs) // 200)
    x0, x1 = xs[k], xs[-k]
    y0, y1 = ys[k], ys[-k]
    box = (max(0, x0 - MARGIN), max(0, y0 - MARGIN), min(w, x1 + MARGIN), min(h, y1 + MARGIN))
    print(f'    "{f[:-4]}": {box},')
