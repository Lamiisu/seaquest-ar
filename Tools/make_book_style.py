"""Aset gaya buku untuk aplikasi.

Ornamen digambar persis dari bentuk SVG di Figma (frame 00 Sampul Depan), karena ekspor PNG-nya
berlatar putih. Ilustrasi hewan disalin dari _figma_export/transparan.
Keluaran: Assets/_Project/Resources/Style/*.png
"""
import os

from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "_Project", "Resources", "Style")
SS = 4  # supersampling


def hx(c, a=255):
    return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def vgradient(size, top, bottom, y0=0, y1=None):
    w, h = size
    y1 = h if y1 is None else y1
    col = Image.new("RGBA", (1, h))
    for y in range(h):
        t = min(1, max(0, (y - y0) / max(1, y1 - y0)))
        col.putpixel((0, y), tuple(round(a + (b - a) * t) for a, b in zip(top, bottom)))
    return col.resize((w, h))


def save(img, name, size):
    img.resize(size, Image.LANCZOS).save(os.path.join(OUT, name + ".png"))


def bezier(p0, p1, p2, p3, n=60):
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        yield tuple(u ** 3 * a + 3 * u * u * t * b + 3 * u * t * t * c + t ** 3 * d
                    for a, b, c, d in zip(p0, p1, p2, p3))


def sand():
    k = 2 * SS
    w, h = 1280 * k, 71 * k
    pts = []
    for seg in (((0, 20.4167), (213.333, -2.91667), (426.667, -6.25), (640, 10.4167)),
                ((640, 10.4167), (853.333, 27.0833), (1066.67, 24.4167), (1280, 2.41667))):
        pts += [(x * k, (y + 0.4) * k) for x, y in bezier(*seg)]
    pts += [(w, h), (0, h)]
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    img = vgradient((w, h), hx("E8D3A8"), hx("A68E5F"))
    img.putalpha(mask)
    save(img, "pasir", (2560, 142))


def coral(name, top, bottom):
    k = 4 * SS
    w, h = 46 * k, 48 * k
    mask = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(mask)
    r = 5 * k
    for a, b in (((23, 43), (23, 9)), ((23, 29), (5, 13)), ((23, 25), (41, 5))):
        pa, pb = (a[0] * k, a[1] * k), (b[0] * k, b[1] * k)
        d.line([pa, pb], fill=255, width=2 * r)
        for p in (pa, pb):
            d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=255)
    img = vgradient((w, h), hx(top), hx(bottom), 5 * k, 43 * k)
    img.putalpha(mask)
    save(img, name, (184, 192))


def bubble():
    n = 168
    k = n / 42
    img = Image.new("RGBA", (n, n))
    # gradasi radial: terang di kiri atas, bening di tengah, pinggir terang lagi
    stops = ((0, (255, 255, 255, 153)), (0.7, (187, 255, 255, 15)), (1, (255, 255, 255, 128)))
    cx, cy, rad = 15 * k, 13 * k, 30 * k
    for y in range(n):
        for x in range(n):
            if (x + 0.5 - n / 2) ** 2 + (y + 0.5 - n / 2) ** 2 > (20 * k) ** 2:
                continue
            t = min(1, ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5 / rad)
            i = 0 if t <= 0.7 else 1
            (t0, c0), (t1, c1) = stops[i], stops[i + 1]
            f = (t - t0) / (t1 - t0)
            img.putpixel((x, y), tuple(round(a + (b - a) * f) for a, b in zip(c0, c1)))
    ring = Image.new("RGBA", (n * SS, n * SS))
    m = SS * k
    ImageDraw.Draw(ring).ellipse([0, 0, n * SS - 1, n * SS - 1], outline=(255, 255, 255, 102), width=round(2 * m))
    img.alpha_composite(ring.resize((n, n), Image.LANCZOS))
    img.save(os.path.join(OUT, "gelembung.png"))


def rays():
    w, h = 900, 720
    img = Image.new("RGBA", (w * 2, h * 2))
    for pts, alpha in (([(330, 0), (430, 0), (190, 720), (0, 720)], 0.07),
                       ([(590, 0), (650, 0), (560, 720), (410, 720)], 0.06),
                       ([(780, 0), (860, 0), (900, 720), (730, 720)], 0.05)):
        layer = Image.new("RGBA", img.size)
        ImageDraw.Draw(layer).polygon([(x * 2, y * 2) for x, y in pts], fill=hx("BFFFF6", round(255 * alpha)))
        img.alpha_composite(layer)
    save(img, "sinar", (w, h))


def pill():
    """Tombol pil: muka putih + bibir bawah abu (ikut warna saat di-tint), dipakai 9-slice."""
    w, h, lip = 160 * SS, 140 * SS, 12 * SS
    img = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(img)
    r = 62 * SS
    d.rounded_rectangle([0, lip, w - 1, h - 1], r, fill=(188, 180, 172, 255))
    d.rounded_rectangle([0, 0, w - 1, h - 1 - lip], r, fill=(255, 255, 255, 255))
    save(img, "tombol", (160, 140))


def card():
    """Kartu krem membulat dengan bayangan lembut seperti halaman buku."""
    w, h = 160 * SS, 160 * SS
    img = Image.new("RGBA", (w, h))
    shadow = Image.new("RGBA", (w, h))
    ImageDraw.Draw(shadow).rounded_rectangle([6 * SS, 10 * SS, w - 6 * SS, h - 1 * SS], 44 * SS, fill=(2, 20, 45, 85))
    img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(4 * SS)))
    ImageDraw.Draw(img).rounded_rectangle([4 * SS, 2 * SS, w - 4 * SS, h - 10 * SS], 44 * SS, fill=(255, 255, 255, 255))
    save(img, "kartu", (160, 160))


def rounded(name, size, radius):
    img = Image.new("RGBA", (size * SS, size * SS))
    ImageDraw.Draw(img).rounded_rectangle([0, 0, size * SS - 1, size * SS - 1], radius * SS, fill=(255, 255, 255, 255))
    save(img, name, (size, size))


def gradient():
    """Gradasi latar buku: #1B86B8 -> #0B4A7A (45%) -> #031A33."""
    img = Image.new("RGBA", (4, 512))
    stops = ((0, hx("1B86B8")), (0.45, hx("0B4A7A")), (1, hx("031A33")))
    for y in range(512):
        t = y / 511
        (t0, a), (t1, b) = stops[:2] if t <= 0.45 else stops[1:]
        f = (t - t0) / (t1 - t0)
        c = tuple(round(p + (q - p) * f) for p, q in zip(a, b))
        for x in range(4):
            img.putpixel((x, y), c)
    img.save(os.path.join(OUT, "latar.png"))


def animals():
    src = os.path.join(ROOT, "_figma_export", "transparan")
    rendered = os.path.join(ROOT, "_render_hewan")  # render dari model 3D, dipakai kalau ada
    for f in sorted(os.listdir(src)):
        name = "hewan_" + os.path.splitext(f)[0][3:] + ".png"
        better = os.path.join(rendered, name)
        img = Image.open(better if os.path.exists(better) else os.path.join(src, f)).convert("RGBA")
        img = img.crop(img.getbbox())
        img.thumbnail((640, 640), Image.LANCZOS)
        img.save(os.path.join(OUT, name))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    sand()
    coral("karang_merah", "FF9A7A", "D8452E")
    coral("karang_ungu", "8E6BD8", "8E6BD8")
    bubble()
    rays()
    pill()
    card()
    gradient()
    rounded("bundar", 96, 40)
    rounded("lingkaran", 128, 64)
    animals()
    print(sorted(os.listdir(OUT)))
