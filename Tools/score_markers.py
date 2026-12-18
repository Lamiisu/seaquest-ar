"""Nilai kualitas gambar marker dengan arcoreimg (skor 0-100, Google menyarankan >= 75).

Pakai: python score_markers.py <file_atau_folder> [...]
"""
import glob
import os
import subprocess
import sys

EXE = os.path.join(os.path.dirname(__file__), "..", "Library", "PackageCache")
exe = glob.glob(os.path.join(EXE, "com.unity.xr.arcore@*", "Tools~", "Windows", "arcoreimg.exe"))[0]

paths = []
for a in sys.argv[1:]:
    paths += sorted(glob.glob(os.path.join(a, "*.png")) + glob.glob(os.path.join(a, "*.jpg"))) if os.path.isdir(a) else [a]

for p in paths:
    r = subprocess.run([exe, "eval-img", "--input_image_path=" + p], capture_output=True, text=True)
    print(f"{os.path.basename(p):32s} {r.stdout.strip() or r.stderr.strip()[-80:]}")
