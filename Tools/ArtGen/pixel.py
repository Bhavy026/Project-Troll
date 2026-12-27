"""Small pixel-art helpers shared by the Project Troll art generators (pure PIL)."""
from PIL import Image


class Canvas:
    """RGBA canvas with a bottom-left origin (y grows upwards), like Unity world space."""

    def __init__(self, w, h):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        self.px = self.img.load()

    def put(self, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[x, self.h - 1 - y] = c if len(c) == 4 else (*c, 255)

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.px[x, self.h - 1 - y]
        return (0, 0, 0, 0)

    def rect(self, x0, y0, x1, y1, c):
        for x in range(int(x0), int(x1) + 1):
            for y in range(int(y0), int(y1) + 1):
                self.put(x, y, c)

    def line(self, a, b, c, width=1):
        (x0, y0), (x1, y1) = a, b
        steps = int(max(abs(x1 - x0), abs(y1 - y0))) or 1
        for i in range(steps + 1):
            t = i / steps
            x = round(x0 + (x1 - x0) * t)
            y = round(y0 + (y1 - y0) * t)
            for dx in range(width):
                self.put(x + dx, y, c)

    def outline(self, c, diagonal=False):
        """Add a 1px outline around every opaque pixel."""
        opaque = {(x, y) for x in range(self.w) for y in range(self.h) if self.get(x, y)[3] > 0}
        nbrs = [(1, 0), (-1, 0), (0, 1), (0, -1)]
        if diagonal:
            nbrs += [(1, 1), (1, -1), (-1, 1), (-1, -1)]
        for (x, y) in list(opaque):
            for dx, dy in nbrs:
                if (x + dx, y + dy) not in opaque:
                    self.put(x + dx, y + dy, c)

    def save(self, path):
        self.img.save(path)


def hexc(s, a=255):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


def shade(c, f):
    """Multiply RGB by f (f<1 darker, f>1 lighter)."""
    return tuple(max(0, min(255, int(v * f))) for v in c[:3]) + (c[3] if len(c) == 4 else 255,)


def mix(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)


class Rng:
    """Tiny deterministic RNG so generated art is identical every run."""

    def __init__(self, seed):
        self.s = seed & 0xFFFFFFFF or 1

    def next(self):
        self.s ^= (self.s << 13) & 0xFFFFFFFF
        self.s ^= self.s >> 17
        self.s ^= (self.s << 5) & 0xFFFFFFFF
        return self.s / 0xFFFFFFFF

    def range(self, a, b):
        return a + (b - a) * self.next()

    def int(self, a, b):
        return int(a + (b - a + 1) * self.next()) if b >= a else a


def preview(images, path, scale=8, bg=(60, 64, 80, 255), cols=None, gap=2):
    """Lay images out on a sheet, scaled up, for visual review."""
    cols = cols or len(images)
    rows = (len(images) + cols - 1) // cols
    cw = max(i.width for i in images)
    ch = max(i.height for i in images)
    sheet = Image.new("RGBA", ((cw + gap) * cols * scale, (ch + gap) * rows * scale), bg)
    for n, im in enumerate(images):
        r, c = divmod(n, cols)
        big = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        sheet.alpha_composite(big, (c * (cw + gap) * scale, r * (ch + gap) * scale + (ch - im.height) * scale))
    sheet.save(path)
