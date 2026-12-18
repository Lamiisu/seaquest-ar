"""Marker hanya bagian karakter hewan, dipotong dari tangkapan ilustrasi kiri (418x503 px).

Untuk tiap hewan dicoba beberapa jarak tepi (padding), skala, dan penajaman, lalu dinilai
dengan arcoreimg. Dipilih skor tertinggi; kalau beda skornya <= 10, dipilih yang potongannya
paling rapat (paling "hewan saja").

Pakai: python animal_markers.py <folder_left> <folder_keluar>
Menulis juga marker_fractions.txt (lebar marker sebagai pecahan lebar halaman buku).
"""
import glob
import os
import subprocess
import sys
import tempfile

from PIL import Image, ImageFilter

root = os.path.join(os.path.dirname(__file__), "..", "Library", "PackageCache")
EXE = glob.glob(os.path.join(root, "com.unity.xr.arcore@*", "Tools~", "Windows", "arcoreimg.exe"))[0]

LEFT_FRACTION = 0.46   # lebar tangkapan kiri (418 px) = 46% lebar halaman
LEFT_WIDTH = 418

BOXES = {
    # (kiri, atas, kanan, bawah) di tangkapan 418x503: seluruh tubuh hewan + tepi.
    # Gabungan kotak manual dan hasil Tools/animal_bbox.py (pencilan gelembung dibuang).
    "02_ikan_badut": (70, 240, 382, 422),
    "03_ikan_kakatua": (40, 190, 378, 392),
    "04_ikan_kupu_kupu": (40, 175, 358, 407),
    "05_penyu_hijau": (20, 185, 368, 413),
    "06_bintang_laut": (45, 140, 328, 419),
    "07_gurita": (30, 150, 355, 447),
    "08_kuda_laut": (70, 165, 288, 444),
    "09_anemon_laut": (30, 180, 342, 447),
    "10_kerang_raksasa": (45, 165, 332, 412),
}


def score(path):
    out = subprocess.run([EXE, "eval-img", "--input_image_path=" + path], capture_output=True, text=True).stdout.strip()
    try:
        return int(out)
    except ValueError:
        return -1


src, dst = sys.argv[1], sys.argv[2]
os.makedirs(dst, exist_ok=True)
tmp = os.path.join(tempfile.mkdtemp(), "t.png")
fractions = []
for name, (x0, y0, x1, y1) in BOXES.items():
    base = Image.open(os.path.join(src, name + ".png")).convert("RGB")
    results = []
    for pad in (0,):
        box = (max(0, x0 - pad), max(0, y0 - pad), min(base.width, x1 + pad), min(base.height, y1 + pad))
        crop = base.crop(box)
        for s in (1.0, 1.5, 2.0):
            for sharpen in (False, True):
                im = crop.resize((round(crop.width * s), round(crop.height * s)), Image.LANCZOS) if s != 1.0 else crop.copy()
                if sharpen:
                    im = im.filter(ImageFilter.UnsharpMask(radius=2, percent=150, threshold=2))
                im.save(tmp)
                results.append((score(tmp), pad, box, im, f"pad {pad}, skala {s}{' + tajam' if sharpen else ''}"))
    best = max(r[0] for r in results)
    pick = min((r for r in results if r[0] >= best - 10), key=lambda r: (r[1], -r[0]))
    sc, pad, box, im, desc = pick
    im.save(os.path.join(dst, name + ".png"))
    frac = LEFT_FRACTION * (box[2] - box[0]) / LEFT_WIDTH
    fractions.append(f"{name}={frac:.4f}")
    print(f"{name:22s} skor {sc:3d}  ({desc}, {im.width}x{im.height}, lebar {frac * 29.7:.1f} cm)")

with open(os.path.join(dst, "marker_fractions.txt"), "w", encoding="utf8") as f:
    f.write("# Marker = karakter hewan saja. Pecahan lebar halaman buku (A4 landscape 29,7 cm).\n")
    f.write("\n".join(fractions) + "\n")
