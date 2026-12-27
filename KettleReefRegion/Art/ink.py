"""Small drawing kit for the props: soft shaded shapes with a dark outline, drawn large and scaled down."""
import math

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

SCALE = 3                  # drawn this much larger than the finished picture
INK = (24, 20, 28)
rng = np.random.default_rng(7)


def smooth(points, steps=14, closed=True):
    """A soft curve through the points (Catmull-Rom)."""
    n = len(points)
    out = []
    for i in range(n if closed else n - 1):
        if closed:
            a, b, c, d = (points[(i + k) % n] for k in (-1, 0, 1, 2))
        else:
            a, b, c, d = (points[min(max(i + k, 0), n - 1)] for k in (-1, 0, 1, 2))
        for s in range(steps):
            t = s / steps
            out.append(tuple(0.5 * (2 * b[k] + (c[k] - a[k]) * t + (2 * a[k] - 5 * b[k] + 4 * c[k] - d[k]) * t * t
                                    + (3 * b[k] - a[k] - 3 * c[k] + d[k]) * t ** 3) for k in (0, 1)))
    if not closed:
        out.append(points[-1])
    return out


class Drawing:
    def __init__(self, width, height):
        self.size = (width * SCALE, height * SCALE)
        self.image = Image.new("RGBA", self.size, (0, 0, 0, 0))

    def _points(self, points):
        return [(x * SCALE, y * SCALE) for x, y in points]

    def mask(self):
        return Image.new("L", self.size, 0)

    def fill(self, mask, color, outline=5.0, shade=0.55, soft=16.0, grain=0.07):
        """Lights the shape from the upper left as if it were round, and puts an outline behind it."""
        box = mask.getbbox()
        if box is None:
            return
        pad = int((soft + outline + 4) * SCALE)
        box = (max(box[0] - pad, 0), max(box[1] - pad, 0), min(box[2] + pad, self.size[0]), min(box[3] + pad, self.size[1]))
        part = mask.crop(box)
        if outline > 0:
            grown = part.filter(ImageFilter.GaussianBlur(outline * SCALE / 2))
            edge = grown.point(lambda v: 255 if v > 22 else 0).filter(ImageFilter.GaussianBlur(SCALE / 2))
            self.image.paste(Image.new("RGBA", part.size, INK + (255,)), box[:2], ImageChops.lighter(edge, part))

        height = np.asarray(part.filter(ImageFilter.GaussianBlur(soft * SCALE / 2)), dtype=np.float32) / 255
        gy, gx = np.gradient(height)
        light = np.clip((gx * 0.6 + gy * 0.8) * soft * SCALE * 0.95, -1, 1)
        noise = rng.normal(0, 1, (part.size[1] // 5 + 1, part.size[0] // 5 + 1)).astype(np.float32)
        noise = np.asarray(Image.fromarray(noise).resize(part.size, Image.Resampling.BICUBIC))
        factor = 1 + light * shade + noise * grain
        rgb = np.asarray(color[:3], dtype=np.float32)[None, None] * factor[..., None]
        rgb += np.clip(light - 0.45, 0, 1)[..., None] * 90          # shine
        shaded = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)).convert("RGBA")
        self.image.paste(shaded, box[:2], part)

    def shape(self, points, color, curved=True, **options):
        mask = self.mask()
        ImageDraw.Draw(mask).polygon(self._points(smooth(points) if curved else points), fill=255)
        self.fill(mask, color, **options)
        return mask

    def ellipse(self, cx, cy, rx, ry, color, turn=0.0, **options):
        c, s = math.cos(turn), math.sin(turn)
        points = [(cx + rx * math.cos(a) * c - ry * math.sin(a) * s, cy + rx * math.cos(a) * s + ry * math.sin(a) * c)
                  for a in np.linspace(0, 2 * math.pi, 72, endpoint=False)]
        return self.shape(points, color, curved=False, **options)

    def tube(self, points, start, end, color, **options):
        """A line that gets thinner or thicker: stems, pipes, legs."""
        mask = self.mask()
        draw = ImageDraw.Draw(mask)
        line = smooth(points, 24, closed=False)
        for i, (x, y) in enumerate(line):
            r = start + (end - start) * i / (len(line) - 1)
            draw.ellipse(self._points([(x - r, y - r), (x + r, y + r)]), fill=255)
        self.fill(mask, color, **options)
        return mask

    def line(self, points, width, color=INK, curved=True, inside=None):
        layer = self.mask()
        path = self._points(smooth(points, 14, closed=False) if curved else points)
        ImageDraw.Draw(layer).line(path, fill=255, width=max(1, int(width * SCALE)), joint="curve")
        if inside is not None:
            layer = ImageChops.multiply(layer, inside)
        self.image.paste(Image.new("RGBA", self.size, tuple(color[:3]) + (255,)), (0, 0), layer)

    def window(self, x, y, r, light=(255, 214, 120), frame=(196, 146, 78)):
        """A round porthole with a lamp behind it."""
        self.ellipse(x, y, r, r, frame, soft=6, outline=4)
        self.ellipse(x, y, r * 0.68, r * 0.68, light, shade=0.25, soft=8, outline=3)
        self.line([(x - r * 0.65, y), (x + r * 0.65, y)], 3, curved=False)
        self.line([(x, y - r * 0.65), (x, y + r * 0.65)], 3, curved=False)

    def door(self, x, y, width, height, color):
        arch = [(x - width / 2, y), (x - width / 2, y - height * 0.6)]
        arch += [(x - width / 2 * math.cos(a), y - height * 0.6 - height * 0.4 * math.sin(a)) for a in np.linspace(0.2, math.pi - 0.2, 12)]
        arch += [(x + width / 2, y - height * 0.6), (x + width / 2, y)]
        mask = self.shape(arch, color, curved=False, soft=8)
        for k in (-0.17, 0.17):
            self.line([(x + width * k, y), (x + width * k, y - height)], 2.5, curved=False, inside=mask)
        self.ellipse(x + width * 0.3, y - height * 0.4, 4, 4, (240, 200, 110), soft=3, outline=2)

    def bubble(self, x, y, r):
        self.ellipse(x, y, r, r, (150, 214, 224), shade=0.35, soft=r, outline=3.5)
        self.ellipse(x - r * 0.35, y - r * 0.35, r * 0.24, r * 0.24, (245, 255, 255), outline=0, shade=0)

    def save(self, path, height):
        picture = self.image.crop(self.image.getbbox())
        width = max(1, round(picture.width * height / picture.height))
        # Premultiplied, so that no dark seam is left at the edge
        data = np.asarray(picture, dtype=np.float32) / 255
        data = np.dstack([data[..., :3] * data[..., 3:], data[..., 3]])
        planes = [Image.fromarray(data[..., k]).resize((width, height), Image.Resampling.LANCZOS) for k in range(4)]
        small = np.clip(np.dstack([np.asarray(p) for p in planes]), 0, 1)
        small[..., :3] /= np.maximum(small[..., 3:], 1e-3)
        Image.fromarray((np.clip(small, 0, 1) * 255).astype(np.uint8), "RGBA").save(path)
