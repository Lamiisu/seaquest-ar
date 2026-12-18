"""Gambar sprite hiasan main menu (ikan, penyu, rumput laut, karang, bintang laut).

Digambar 4x lebih besar lalu diperkecil supaya tepinya halus.
Pakai: python make_menu_sprites.py <folder_output>
"""
import math
import os
import sys

from PIL import Image, ImageDraw

S = 4  # supersampling
NAVY = (27, 42, 74, 255)
WHITE = (255, 255, 255, 255)
LINE = 5  # tebal garis (sebelum supersampling)


def canvas(w, h):
    img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def sc(pts):
    return [(x * S, y * S) for x, y in pts]


def box(x0, y0, x1, y1):
    return [x0 * S, y0 * S, x1 * S, y1 * S]


def save(img, out, name):
    w, h = img.size
    img = img.resize((w // S, h // S), Image.LANCZOS)
    img.save(os.path.join(out, name))
    print("ok", name, img.size)


def eye(d, cx, cy, r):
    d.ellipse(box(cx - r, cy - r, cx + r, cy + r), fill=WHITE, outline=NAVY, width=LINE * S // 2 + 2)
    pr = r * 0.55
    d.ellipse(box(cx - pr + r * 0.15, cy - pr, cx + pr + r * 0.15, cy + pr), fill=NAVY)
    hr = r * 0.22
    d.ellipse(box(cx + r * 0.05, cy - r * 0.45, cx + r * 0.05 + hr * 2, cy - r * 0.45 + hr * 2), fill=WHITE)


def ellipse_mask(w, h, bbox):
    m = Image.new("L", (w * S, h * S), 0)
    ImageDraw.Draw(m).ellipse(box(*bbox), fill=255)
    return m


def clownfish(out):
    w, h = 300, 180
    img, d = canvas(w, h)
    orange = (255, 122, 26, 255)
    # ekor dan sirip (di belakang badan)
    d.polygon(sc([(70, 90), (12, 40), (24, 90), (12, 140)]), fill=orange, outline=NAVY, width=LINE * S)
    d.polygon(sc([(120, 40), (150, 8), (205, 22), (215, 45)]), fill=orange, outline=NAVY, width=LINE * S)
    d.polygon(sc([(140, 140), (160, 172), (195, 160), (190, 135)]), fill=orange, outline=NAVY, width=LINE * S)
    body = (55, 35, 285, 150)
    d.ellipse(box(*body), fill=orange)
    # garis putih berbingkai hitam, dipotong mengikuti badan
    stripes = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(stripes)
    for cx, half in ((95, 13), (165, 16), (240, 12)):
        sd.rounded_rectangle(box(cx - half - 5, 20, cx + half + 5, 165), radius=20 * S, fill=NAVY)
        sd.rounded_rectangle(box(cx - half, 20, cx + half, 165), radius=20 * S, fill=WHITE)
    img.paste(stripes, (0, 0), Image.composite(stripes, Image.new("RGBA", img.size), ellipse_mask(w, h, body)).split()[3])
    d = ImageDraw.Draw(img)
    d.ellipse(box(*body), outline=NAVY, width=LINE * S)
    eye(d, 252, 78, 14)
    d.arc(box(258, 92, 278, 110), 20, 140, fill=NAVY, width=3 * S)
    save(img, out, "fish_badut.png")


def butterflyfish(out):
    w, h = 260, 220
    img, d = canvas(w, h)
    yellow = (255, 210, 63, 255)
    d.polygon(sc([(60, 110), (10, 70), (22, 110), (10, 150)]), fill=yellow, outline=NAVY, width=LINE * S)
    d.polygon(sc([(80, 60), (120, 8), (200, 40), (190, 70)]), fill=yellow, outline=NAVY, width=LINE * S)
    d.polygon(sc([(85, 160), (120, 212), (190, 180), (180, 150)]), fill=yellow, outline=NAVY, width=LINE * S)
    d.ellipse(box(45, 40, 240, 180), fill=yellow, outline=NAVY, width=LINE * S)
    # pita hitam lewat mata, bintik mirip mata dekat ekor
    band = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(band).rounded_rectangle(box(190, 30, 212, 190), radius=10 * S, fill=NAVY)
    img.paste(band, (0, 0), Image.composite(band, Image.new("RGBA", img.size), ellipse_mask(w, h, (45, 40, 240, 180))).split()[3])
    d = ImageDraw.Draw(img)
    d.ellipse(box(78, 70, 108, 100), fill=NAVY)
    d.ellipse(box(84, 76, 102, 94), fill=WHITE)
    d.ellipse(box(88, 80, 98, 90), fill=NAVY)
    eye(d, 201, 100, 12)
    d.polygon(sc([(236, 104), (256, 110), (236, 118)]), fill=yellow, outline=NAVY, width=3 * S)
    save(img, out, "fish_kupu.png")


def parrotfish(out):
    w, h = 300, 170
    img, d = canvas(w, h)
    teal = (46, 196, 182, 255)
    pink = (255, 140, 180, 255)
    d.polygon(sc([(70, 85), (10, 30), (35, 85), (10, 140)]), fill=pink, outline=NAVY, width=LINE * S)
    d.chord(box(80, 10, 230, 90), 180, 360, fill=pink, outline=NAVY, width=LINE * S)
    d.ellipse(box(55, 30, 280, 145), fill=teal, outline=NAVY, width=LINE * S)
    # sisik
    for row, y in enumerate((65, 90, 115)):
        for i in range(5):
            x = 95 + i * 30 + (row % 2) * 15
            d.arc(box(x, y - 10, x + 24, y + 12), 90, 270, fill=(30, 150, 140, 255), width=3 * S)
    # paruh
    d.pieslice(box(250, 70, 296, 116), 300, 60, fill=(240, 240, 230, 255), outline=NAVY, width=3 * S)
    d.polygon(sc([(150, 110), (175, 150), (200, 120)]), fill=pink, outline=NAVY, width=3 * S)
    eye(d, 240, 68, 12)
    save(img, out, "fish_kakatua.png")


def turtle(out):
    w, h = 320, 230
    img, d = canvas(w, h)
    green = (106, 153, 78, 255)
    shell = (150, 110, 60, 255)
    # sirip
    d.polygon(sc([(170, 120), (230, 200), (195, 215), (150, 150)]), fill=green, outline=NAVY, width=LINE * S)
    d.polygon(sc([(170, 90), (240, 20), (210, 8), (150, 75)]), fill=green, outline=NAVY, width=LINE * S)
    d.polygon(sc([(70, 130), (30, 185), (60, 190), (95, 140)]), fill=green, outline=NAVY, width=LINE * S)
    d.polygon(sc([(40, 110), (8, 112), (40, 122)]), fill=green, outline=NAVY, width=3 * S)
    # kepala
    d.ellipse(box(235, 85, 310, 140), fill=green, outline=NAVY, width=LINE * S)
    eye(d, 285, 105, 10)
    # tempurung
    d.ellipse(box(35, 55, 255, 175), fill=shell, outline=NAVY, width=LINE * S)
    d.ellipse(box(100, 85, 180, 140), outline=(110, 80, 40, 255), width=4 * S)
    for x0, y0, x1, y1 in ((60, 95, 100, 112), (180, 95, 225, 112), (140, 60, 140, 85), (140, 140, 140, 170)):
        d.line(sc([(x0, y0), (x1, y1)]), fill=(110, 80, 40, 255), width=4 * S)
    save(img, out, "penyu.png")


def seaweed(out):
    w, h = 120, 420
    img, d = canvas(w, h)
    for color, off, width in (((46, 125, 70, 255), -18, 26), ((88, 180, 90, 255), 16, 22)):
        pts = []
        for i in range(0, 41):
            y = h - i * (h - 20) / 40
            x = w / 2 + off * (1 - i / 60) + math.sin(i / 5.0) * 14
            pts.append((x, y))
        for i in range(len(pts) - 1):
            t = 1 - i / len(pts) * 0.6
            d.line(sc([pts[i], pts[i + 1]]), fill=color, width=int(width * t) * S)
        # daun kecil
        for i in range(6, 38, 7):
            x, y = pts[i]
            side = 1 if (i // 7) % 2 else -1
            d.ellipse(box(x + side * 6 - 14, y - 9, x + side * 6 + 14, y + 9), fill=color)
    save(img, out, "seaweed.png")


def coral(out):
    w, h = 300, 280
    img, d = canvas(w, h)
    pink = (255, 107, 74, 255)

    def branch(x, y, ang, length, width, depth):
        x2 = x + math.cos(ang) * length
        y2 = y - math.sin(ang) * length
        d.line(sc([(x, y), (x2, y2)]), fill=pink, width=int(width) * S)
        d.ellipse(box(x2 - width / 2, y2 - width / 2, x2 + width / 2, y2 + width / 2), fill=pink)
        if depth > 0:
            branch(x2, y2, ang + 0.45, length * 0.72, width * 0.78, depth - 1)
            branch(x2, y2, ang - 0.4, length * 0.7, width * 0.78, depth - 1)

    branch(150, 275, math.pi / 2, 85, 30, 3)
    branch(150, 275, math.pi / 2 + 0.6, 65, 24, 2)
    branch(150, 275, math.pi / 2 - 0.6, 65, 24, 2)
    save(img, out, "coral.png")


def starfish(out):
    w = h = 160
    img, d = canvas(w, h)
    cx, cy = 80, 84
    pts = []
    for i in range(10):
        r = 74 if i % 2 == 0 else 32
        a = -math.pi / 2 + i * math.pi / 5
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    d.polygon(sc(pts), fill=(244, 116, 59, 255), outline=NAVY, width=LINE * S)
    d.line(sc(pts + [pts[0]]), fill=NAVY, width=LINE * S, joint="curve")
    for i in range(0, 10, 2):
        x, y = pts[i]
        for t in (0.35, 0.6):
            px, py = cx + (x - cx) * t, cy + (y - cy) * t
            d.ellipse(box(px - 4, py - 4, px + 4, py + 4), fill=(255, 210, 150, 255))
    save(img, out, "starfish.png")


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for f in (clownfish, butterflyfish, parrotfish, turtle, seaweed, coral, starfish):
        f(out)


if __name__ == "__main__":
    main()
