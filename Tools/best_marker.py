"""Coba beberapa skala/penajaman tiap marker, simpan versi dengan skor arcoreimg tertinggi.

Pakai: python best_marker.py <folder_masuk> <folder_keluar>
"""
import glob
import os
import subprocess
import sys
import tempfile

from PIL import Image, ImageFilter

root = os.path.join(os.path.dirname(__file__), "..", "Library", "PackageCache")
EXE = glob.glob(os.path.join(root, "com.unity.xr.arcore@*", "Tools~", "Windows", "arcoreimg.exe"))[0]


def score(path):
    out = subprocess.run([EXE, "eval-img", "--input_image_path=" + path], capture_output=True, text=True).stdout.strip()
    try:
        return int(out)
    except ValueError:
        return -1


src, dst = sys.argv[1], sys.argv[2]
os.makedirs(dst, exist_ok=True)
tmp = tempfile.mkdtemp()
for p in sorted(glob.glob(os.path.join(src, "*.png"))):
    base = Image.open(p).convert("RGB")
    best = (-1, None, "")
    for s in (0.75, 1.0, 1.25, 1.5, 2.0):
        for sharpen in (False, True):
            im = base.resize((round(base.width * s), round(base.height * s)), Image.LANCZOS) if s != 1.0 else base.copy()
            if sharpen:
                im = im.filter(ImageFilter.UnsharpMask(radius=2, percent=120, threshold=2))
            t = os.path.join(tmp, "t.png")
            im.save(t)
            sc = score(t)
            if sc > best[0]:
                best = (sc, im, f"skala {s}{' + tajam' if sharpen else ''}")
    if best[1] is None:
        print(f"{os.path.basename(p):26s} gagal dinilai arcoreimg")
        continue
    best[1].save(os.path.join(dst, os.path.basename(p)))
    print(f"{os.path.basename(p):26s} skor {best[0]:3d}  ({best[2]}, {best[1].width}x{best[1].height})")
