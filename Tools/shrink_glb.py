"""Perkecil tekstur di file GLB (mis. hasil Hunyuan3D 4K) agar APK dan web ringan.

Pakai:  python shrink_glb.py <masuk.glb> <keluar.glb> [ukuran_maks=1024]
Gambar diubah ke ukuran maksimal tersebut; JPEG tetap JPEG (kualitas 85), PNG tetap PNG.
"""
import io
import json
import struct
import sys

from PIL import Image


def read_glb(path):
    data = open(path, "rb").read()
    magic, version, _ = struct.unpack_from("<4sII", data, 0)
    if magic != b"glTF" or version != 2:
        raise ValueError("bukan GLB versi 2")
    off, gltf, binc = 12, None, b""
    while off < len(data):
        length, ctype = struct.unpack_from("<I4s", data, off)
        chunk = data[off + 8: off + 8 + length]
        if ctype == b"JSON":
            gltf = json.loads(chunk.decode("utf-8"))
        elif ctype == b"BIN\x00":
            binc = chunk
        off += 8 + length
    return gltf, binc


def write_glb(path, gltf, binc):
    js = json.dumps(gltf, separators=(",", ":")).encode("utf-8")
    js += b" " * ((4 - len(js) % 4) % 4)
    binc += b"\x00" * ((4 - len(binc) % 4) % 4)
    total = 12 + 8 + len(js) + 8 + len(binc)
    with open(path, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, total))
        f.write(struct.pack("<I4s", len(js), b"JSON")); f.write(js)
        f.write(struct.pack("<I4s", len(binc), b"BIN\x00")); f.write(binc)


def main(src, dst, max_size=1024):
    gltf, binc = read_glb(src)
    views = gltf["bufferViews"]
    image_views = {img["bufferView"]: img for img in gltf.get("images", []) if "bufferView" in img}

    # Ganti isi bufferView gambar, lalu susun ulang seluruh buffer.
    new_chunks = []
    for i, bv in enumerate(views):
        start = bv.get("byteOffset", 0)
        raw = binc[start: start + bv["byteLength"]]
        if i in image_views:
            img = Image.open(io.BytesIO(raw))
            fmt = "PNG" if image_views[i].get("mimeType") == "image/png" else "JPEG"
            if max(img.size) > max_size:
                img.thumbnail((max_size, max_size), Image.LANCZOS)
            out = io.BytesIO()
            if fmt == "JPEG":
                img.convert("RGB").save(out, "JPEG", quality=85, optimize=True)
            else:
                img.save(out, "PNG", optimize=True)
            raw = out.getvalue()
        new_chunks.append(raw)

    buf = bytearray()
    for bv, raw in zip(views, new_chunks):
        buf += b"\x00" * ((4 - len(buf) % 4) % 4)
        bv["byteOffset"] = len(buf)
        bv["byteLength"] = len(raw)
        buf += raw
    gltf["buffers"][0]["byteLength"] = len(buf)
    write_glb(dst, gltf, bytes(buf))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 1024)
