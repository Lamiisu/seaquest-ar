"""Salin tekstur yang tertanam di model .glb menjadi file gambar biasa.

Kenapa: importer glTFast memasukkan tekstur .glb ke Unity TANPA kompresi
(1024x1024 RGBA = ~5,6 MB per tekstur, 27 tekstur = ~150 MB memori di layar scan).
File gambar biasa bisa dikompres Unity (ASTC) sehingga jauh lebih ringan.
Setelah ini jalankan menu Unity: SeaQuest/Optimasi Model 3D.

Pakai: python Tools/extract_model_textures.py
Hasil: Assets/_Project/Models/Textures/<model>_<peran>.jpg|png
"""
import json
import os
import struct

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MODELS = os.path.join(ROOT, "Assets", "_Project", "Models")
OUT = os.path.join(MODELS, "Textures")
EXT = {"image/jpeg": ".jpg", "image/png": ".png"}


def roles(gltf):
    """Peta indeks gambar -> peran (baseColor, metallicRoughness, normal, occlusion, emissive)."""
    result = {}
    textures = gltf.get("textures", [])
    for mat in gltf.get("materials", []):
        pbr = mat.get("pbrMetallicRoughness", {})
        slots = {
            "baseColor": pbr.get("baseColorTexture"),
            "metallicRoughness": pbr.get("metallicRoughnessTexture"),
            "normal": mat.get("normalTexture"),
            "occlusion": mat.get("occlusionTexture"),
            "emissive": mat.get("emissiveTexture"),
        }
        for role, ref in slots.items():
            if ref is not None:
                result.setdefault(textures[ref["index"]]["source"], role)
    return result


def extract(path):
    data = open(path, "rb").read()
    json_len = struct.unpack("<I", data[12:16])[0]
    gltf = json.loads(data[20:20 + json_len])
    bin_start = 20 + json_len + 8
    name = os.path.splitext(os.path.basename(path))[0]
    for i, image in enumerate(gltf.get("images", [])):
        view = gltf["bufferViews"][image["bufferView"]]
        start = bin_start + view.get("byteOffset", 0)
        blob = data[start:start + view["byteLength"]]
        role = roles(gltf).get(i, "tex%d" % i)
        target = os.path.join(OUT, "%s_%s%s" % (name, role, EXT.get(image.get("mimeType"), ".png")))
        with open(target, "wb") as f:
            f.write(blob)
        print("  ", os.path.relpath(target, ROOT), len(blob) // 1024, "KB")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for file in sorted(os.listdir(MODELS)):
        if file.lower().endswith(".glb"):
            print(file)
            extract(os.path.join(MODELS, file))
