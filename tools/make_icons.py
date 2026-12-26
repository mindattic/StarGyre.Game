"""Draws the Star Gyre icon in every style and size (RSG-T343): python tools/make_icons.py [--sheet FILE]

The mark is the game seen from behind: the rings of the tunnel, the star at the end of it, the ship on the nearest ring. Each size is
drawn for itself, not shrunk: below 96 px the lines grow heavier, at 32 the inmost ring goes, at 16 there is one ring, star and ship.
Writes docs/icons/<style>/star-gyre-<size>.png and <style>/star-gyre.ico, and Assets/icon.ico, which the build puts into the exe.
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SIZES = (1024, 512, 256, 128, 96, 64, 32, 16)
IN_ICO = (256, 128, 96, 64, 48, 32, 24, 16)
VIOLET, GOLD, WHITE, BLACK, INK = (178, 136, 255), (255, 235, 59), (255, 255, 255), (0, 0, 0), (52, 30, 104)
RINGS = ((536, 273, 30), (494, 176, 28), (463, 91, 21))        # centre y, radius, width, of 1024


def blank(n, c=(0, 0, 0, 0)): return Image.new("RGBA", (n, n), c)


class Pen:
    """Draws in units of 1024 on a picture of its own size, several times over."""
    def __init__(self, size, zoom=1.0, mid=(512, 512)):
        self.size, self.n = size, size * (4 if size >= 512 else 8 if size >= 64 else 16)
        self.zoom, self.mid = zoom, mid

    def at(self, x, y):
        k = self.n / 1024
        return ((x - self.mid[0]) * self.zoom + 512) * k, ((y - self.mid[1]) * self.zoom + 512) * k

    def long(self, v): return v * self.zoom * self.n / 1024

    def mask(self, draw):
        m = Image.new("L", (self.n, self.n), 0)
        draw(ImageDraw.Draw(m))
        return m

    def ring(self, y, r, w):
        def go(d):
            x0, y0 = self.at(512, y)
            o, i = self.long(r + w / 2), self.long(r - w / 2)
            d.ellipse((x0 - o, y0 - o, x0 + o, y0 + o), fill=255)
            d.ellipse((x0 - i, y0 - i, x0 + i, y0 + i), fill=0)
        return self.mask(go)

    def star(self, y, r, inner=0.42):
        pts = [self.at(512 + (r if i % 2 == 0 else r * inner) * math.sin(i * math.pi / 5), y - (r if i % 2 == 0 else r * inner) * math.cos(i * math.pi / 5)) for i in range(10)]
        return self.mask(lambda d: d.polygon(pts, fill=255))

    def ship(self, tip, base, half):
        pts = [self.at(512, tip), self.at(512 + half, base), self.at(512, base - (base - tip) * 0.16), self.at(512 - half, base)]
        return self.mask(lambda d: d.polygon(pts, fill=255))

    def mark(self):
        """(rings, star, ship): how much of the mark there is room for."""
        s = self.size
        if s <= 24: rings, star, ship = ((505, 300, 78),), (490, 205), (640, 900, 190)
        elif s <= 48: rings, star, ship = ((530, 285, 52), (478, 158, 44)), (462, 118), (690, 862, 120)
        elif s < 96: rings, star, ship = ((536, 276, 38), (490, 176, 34), (460, 92, 26)), (452, 92), (706, 842, 92)
        else: rings, star, ship = RINGS, (455, 82), (715, 832, 76)
        hull = self.ship(*ship)
        # A gap between the ship and the ring it flies on, so the two can be told apart.
        gap = self.ship(ship[0] - 22, ship[1] + 60, ship[2] + 44)
        line = Image.new("L", (self.n, self.n), 0)
        for r in rings: line = ImageChops.lighter(line, self.ring(*r))
        line = ImageChops.subtract(line, gap)
        st = self.star(*star)
        line = ImageChops.subtract(line, self.star(star[0], star[1] + 16))
        return line, st, hull

    def lay(self, on, m, c):
        on.alpha_composite(Image.composite(blank(self.n, c + (255,)), blank(self.n), m))

    def done(self, im): return im.resize((self.size, self.size), Image.LANCZOS)


def fade(n, stops):
    """Top to bottom through these colours."""
    y = np.linspace(0, 1, n)
    a = np.stack([np.interp(y, [s[0] for s in stops], [s[1][k] for s in stops]) for k in range(3)], 1)
    return Image.fromarray(np.repeat(a[:, None, :], n, 1).astype(np.uint8), "RGB").convert("RGBA")


def plate(p, stops, edge, round_=False, gloss=0.0):
    n, k = p.n, p.n / 1024
    inset = 20 * k if p.size >= 48 else 0
    r = n / 2 if round_ else 216 * k
    shape = Image.new("L", (n, n), 0)
    ImageDraw.Draw(shape).rounded_rectangle((inset, inset, n - 1 - inset, n - 1 - inset), r, fill=255)
    im = fade(n, stops)
    if gloss:
        g = Image.new("L", (n, n), 0)
        ImageDraw.Draw(g).ellipse((-420 * k, -900 * k, 1444 * k, 480 * k), fill=int(255 * gloss))
        im.alpha_composite(Image.merge("RGBA", (Image.new("L", (n, n), 255),) * 3 + (g,)))
    if edge and p.size >= 48:
        d = Image.new("L", (n, n), 0)
        ImageDraw.Draw(d).rounded_rectangle((inset, inset, n - 1 - inset, n - 1 - inset), r, outline=255, width=max(1, int(9 * k)))
        p.lay(im, d, edge)
    im.putalpha(shape)
    return im


def shadowed(p, im, parts, colours, drop=20):
    inside = im.getchannel("A")
    if drop:
        k = p.n / 1024
        for m in parts:
            low = ImageChops.offset(m, 0, int(p.long(drop))).filter(ImageFilter.GaussianBlur(5 * k))
            im.alpha_composite(Image.merge("RGBA", (Image.new("L", im.size, 0),) * 3 + (low.point(lambda v: int(v * 0.42)),)))
    for m, c in zip(parts, colours): p.lay(im, m, c)
    im.putalpha(inside)
    return im


NIGHT = ((0, (66, 50, 104)), (0.5, (30, 23, 48)), (1, (4, 3, 8)))
def zoomed(size, big, small): return big if size >= 48 else small


def tile(size):
    p = Pen(size, zoomed(size, 1.12, 1.18), (512, 540))
    return p.done(shadowed(p, plate(p, NIGHT, (150, 140, 170), gloss=0.13), p.mark(), (VIOLET, GOLD, VIOLET), 20 if size >= 64 else 0))


def flat(size):
    p = Pen(size, zoomed(size, 1.22, 1.2), (512, 540))
    return p.done(shadowed(p, plate(p, ((0, (28, 20, 52)), (1, (28, 20, 52))), None), p.mark(), (VIOLET, GOLD, WHITE), 0))


def round_(size):
    p = Pen(size, zoomed(size, 1.2, 1.12), (512, 548))
    return p.done(shadowed(p, plate(p, NIGHT, VIOLET, True), p.mark(), (VIOLET, GOLD, WHITE), 0))


def light(size):
    p = Pen(size, zoomed(size, 1.22, 1.2), (512, 540))
    return p.done(shadowed(p, plate(p, ((0, (255, 255, 255)), (1, (226, 221, 240))), (190, 182, 214)), p.mark(), ((104, 62, 205), (238, 150, 0), INK), 0))


def bare(colours):
    def go(size):
        p = Pen(size, 1.62, (512, 552)) if size >= 48 else Pen(size, 1.45, (512, 560))
        im = blank(p.n)
        for m, c in zip(p.mark(), colours): p.lay(im, m, c)
        return p.done(im)
    return go


def deep(size):
    """As the game looks: lit rings running away into the dark toward a burning star, and the ship's engines."""
    n = min(2048, size * (4 if size >= 128 else 12))
    v, u = np.mgrid[0:n, 0:n].astype(np.float64)
    x, y = (u + 0.5) / n * 2 - 1, (v + 0.5) / n * 2 - 1
    small = size <= 32
    out = np.zeros((n, n, 3))
    r0 = np.hypot(x, y + 0.1)
    out += np.array([0.075, 0.035, 0.17]) * np.exp(-(r0 / 0.8) ** 2)[..., None] + np.array([0.006, 0.005, 0.016])
    a = np.arctan2(x, y + 0.1)
    if size >= 96:        # gas on the tunnel's sides
        g = sum(np.sin(a * f + w + 5 * np.log(r0 + 0.12) * s) / q for f, w, s, q in ((3, 0.4, 1.3, 1), (5, 2.1, -1.1, 1.6), (9, 4.0, 1.9, 2.4), (14, 1.0, -2.3, 3.5)))
        out += np.clip(g * 0.5 + 0.25, 0, 1)[..., None] * np.array([0.05, 0.02, 0.13]) * np.clip(r0 * 1.5, 0, 1)[..., None]
    rings = ((0.04, 0.70, 0.105, 1.0),) if size <= 16 else ((0.05, 0.71, 0.075, 1.0), (-0.07, 0.40, 0.055, 0.75)) if small else \
        ((0.06, 0.72, 0.034, 1.0), (-0.015, 0.50, 0.025, 0.8), (-0.065, 0.345, 0.018, 0.62), (-0.095, 0.235, 0.012, 0.46), (-0.112, 0.155, 0.008, 0.36))
    for cy, r, w, k in rings:
        d = np.abs(np.hypot(x, y - cy) - r)
        turn = np.arctan2(x, y - cy)
        lit = 0.62 + 0.38 * np.cos(turn) ** 2 if small else 0.45 + 0.55 * np.clip(np.cos(turn), 0, 1) + 0.25 * np.clip(-np.cos(turn), 0, 1)
        seg = np.ones_like(d) if size < 96 else 1 - 0.8 * np.clip(1 - np.abs(((turn / (2 * np.pi) * 24) % 1) - 0.5) * r * 2 * np.pi / 24 / 0.006, 0, 1)
        core = np.clip((w * 0.5 - d) / (2.5 / n) + 0.5, 0, 1) * seg
        out += (core * lit * k)[..., None] * np.array([0.62, 0.38, 1.35])
        out += (np.exp(-np.clip(d - w * 0.5, 0, 9) / (w * 1.6)) * lit * k * 0.34)[..., None] * np.array([0.42, 0.16, 1.0])
    # The star.
    sx, sy, q = x, y + 0.125, 0.17 if size <= 16 else 0.12 if small else 0.052
    d = np.hypot(sx, sy)
    out += np.exp(-(d / q) ** 2)[..., None] * np.array([3.2, 2.9, 2.2])
    out += (0.5 * np.exp(-d / (q * 2.1)))[..., None] * np.array([1.6, 0.95, 0.25])
    long = 0.36 if not small else 0.3
    for p1, p2 in ((sx, sy), (sy, sx)): out += (np.exp(-np.abs(p1) / 0.009 / (1 if not small else 3)) * np.exp(-np.abs(p2) / (long * 0.42)))[..., None] * np.array([1.9, 1.4, 0.6])
    # The ship on the nearest ring, nose to the star, its engines alight.
    by, hw, ln = (0.93, 0.30, 0.42) if size <= 16 else (0.90, 0.21, 0.32) if small else (0.86, 0.15, 0.25)
    def inside(pts):
        m = Image.new("L", (n, n), 0)
        ImageDraw.Draw(m).polygon([((px + 1) / 2 * n, (py + 1) / 2 * n) for px, py in pts], fill=255)
        return np.asarray(m.filter(ImageFilter.GaussianBlur(n / size * 0.35)), dtype=np.float64)[..., None] / 255
    hull = [(0, by - ln), (hw * 0.3, by - ln * 0.38), (hw, by), (hw * 0.28, by - ln * 0.1), (-hw * 0.28, by - ln * 0.1), (-hw, by), (-hw * 0.3, by - ln * 0.38)]
    dark = np.asarray(Image.fromarray((inside(hull)[..., 0] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(n * 0.018)), dtype=np.float64)[..., None] / 255
    out *= 1 - 0.92 * np.clip(dark * 1.7, 0, 1)
    left, right = inside([hull[0], hull[4], hull[5], hull[6]]), inside([hull[0], hull[1], hull[2], hull[3]])
    mid = inside([(0, by - ln), (hw * 0.28, by - ln * 0.1), (-hw * 0.28, by - ln * 0.1)])
    shade = np.clip((y - (by - ln)) / ln, 0, 1)[..., None]
    out = out * (1 - np.maximum(np.maximum(left, right), mid)) + np.maximum(left * (0.95 - 0.35 * shade), right * (0.55 - 0.2 * shade)) * np.array([0.72, 0.78, 1.0]) * (1 - mid) + mid * (1.1 - 0.3 * shade) * np.array([0.9, 0.95, 1.1])
    if not small:
        for s in (-1, 1): out += np.exp(-(((x - s * hw * 0.22) / 0.02) ** 2 + ((y - by + 0.004) / 0.035) ** 2))[..., None] * np.array([0.5, 1.5, 3.2])
    # Light spills as it does through the game's own lens.
    if size >= 48:
        hot = Image.fromarray((np.clip(out - 0.55, 0, 1) * 255).astype(np.uint8))
        for s, k in ((0.012, 0.5), (0.04, 0.4)): out += np.asarray(hot.filter(ImageFilter.GaussianBlur(n * s)), dtype=np.float64) / 255 * k
    out = np.clip(out, 0, None)
    out = 1 - np.exp(-out * 1.35)
    im = Image.fromarray((np.clip(out, 0, 1) ** (1 / 1.25) * 255).astype(np.uint8)).convert("RGBA")
    m = Image.new("L", (n, n), 0)
    e = n * 0.0195 if size >= 48 else 0
    ImageDraw.Draw(m).rounded_rectangle((e, e, n - 1 - e, n - 1 - e), n * 0.21, fill=255)
    if size >= 48:
        rim = Image.new("L", (n, n), 0)
        ImageDraw.Draw(rim).rounded_rectangle((e, e, n - 1 - e, n - 1 - e), n * 0.21, outline=255, width=max(1, int(n * 0.008)))
        im = Image.composite(Image.new("RGBA", (n, n), (112, 88, 176, 255)), im, rim)
    im.putalpha(m)
    return im.resize((size, size), Image.LANCZOS)


STYLES = {"tile": tile, "deep": deep, "flat": flat, "round": round_, "light": light, "mark": bare((VIOLET, GOLD, VIOLET)), "white": bare((WHITE,) * 3), "black": bare((BLACK,) * 3)}


def ico(path, draw):
    ims = [draw(s) for s in IN_ICO]
    ims[0].save(path, format="ICO", sizes=[i.size for i in ims], append_images=ims[1:], bitmap_format="bmp")


def main():
    made = {}
    for name, draw in STYLES.items():
        out = os.path.join(ROOT, "docs", "icons", name)
        os.makedirs(out, exist_ok=True)
        for s in SIZES:
            made[name, s] = im = draw(s)
            im.save(os.path.join(out, f"star-gyre-{s}.png"), optimize=True)
        ico(os.path.join(out, "star-gyre.ico"), draw)
        print(name)
    ico(os.path.join(ROOT, "Assets", "icon.ico"), tile)
    if "--sheet" in sys.argv:
        shown = SIZES[2:]
        w = sum(max(s, 40) + 24 for s in shown) + 24
        sheet = Image.new("RGBA", (w * 2, 280 * 4 + 24), (74, 78, 86, 255))
        for i, name in enumerate(STYLES):
            x, y = i % 2 * w + 24, i // 2 * 280 + 24
            if name in ("black", "light"): sheet.paste((205, 208, 214, 255), (x - 12, y - 12, x + w - 24, y + 268))
            for s in shown: sheet.alpha_composite(made[name, s], (x, y)); x += max(s, 40) + 24
        sheet.convert("RGB").save(sys.argv[sys.argv.index("--sheet") + 1])


if __name__ == "__main__": main()
