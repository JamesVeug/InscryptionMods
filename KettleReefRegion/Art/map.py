"""Draws the map and its glow: pale sand with the net of light that waves throw on it, and broken blue china."""
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "pictures")
N = 1024
rng = np.random.default_rng(21)
yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)


def noise(cells):
    small = rng.normal(0, 1, (cells + 3, cells + 3)).astype(np.float32)
    return np.asarray(Image.fromarray(small).resize((N, N), Image.Resampling.BICUBIC))


def net(count, bend):
    """Light through waves: the borders between the nearest points, bent."""
    px, py = xx + noise(16) * bend, yy + noise(16) * bend
    first, second = np.full((N, N), 1e9, np.float32), np.full((N, N), 1e9, np.float32)
    for x, y in rng.uniform(-40, N + 40, (count, 2)):
        dist = np.hypot(px - x, py - y)
        second = np.minimum(second, np.maximum(first, dist))
        first = np.minimum(first, dist)
    return np.exp(-(second - first) / 3.2)


def mix(a, b, t):
    return a + (np.asarray(b, np.float32) - a) * np.clip(t, 0, 1)[..., None]


light = np.clip(net(620, 7) + 0.45 * net(1500, 5), 0, 1)
large = noise(9) * 0.6 + noise(24) * 0.4
ground = np.ones((N, N, 3), np.float32) * np.asarray((222, 206, 162), np.float32)
ground = mix(ground, (120, 178, 174), 0.35 + large * 0.42)                      # patches of blue-green water
ripple = np.sin((yy + noise(12) * 13) / 4.4)
ground += (ripple * 7)[..., None] + (noise(340) * 5)[..., None]
ground = mix(ground, (252, 250, 222), light * 0.75)

picture = Image.fromarray(np.clip(ground, 0, 255).astype(np.uint8)).resize((N * 3, N * 3), Image.Resampling.BICUBIC)
draw = ImageDraw.Draw(picture)


def polygon(points, fill, edge=(70, 92, 110), width=3):
    points = [(x * 3, y * 3) for x, y in points]
    draw.polygon(points, fill=fill)
    draw.line(points + points[:1], fill=edge, width=width)


def shard(x, y, r, turn):
    """A piece of a plate: white with two blue rings."""
    a = np.linspace(turn, turn + rng.uniform(0.9, 1.7), 9)
    outer = [(x + r * math.cos(t), y + r * math.sin(t)) for t in a]
    inner = [(x + r * 0.35 * math.cos(t), y + r * 0.35 * math.sin(t)) for t in (a[-1], a[4] + 0.25, a[0])]
    polygon(outer + inner, (240, 240, 230))
    for k, w in ((0.86, 5), (0.66, 3)):
        draw.line([(3 * (x + r * k * math.cos(t)), 3 * (y + r * k * math.sin(t))) for t in a], fill=(58, 98, 156), width=w)


def star(x, y, r, turn):
    points = [(x + r * (1 if i % 2 == 0 else 0.42) * math.cos(turn + i * math.pi / 5), y + r * (1 if i % 2 == 0 else 0.42) * math.sin(turn + i * math.pi / 5)) for i in range(10)]
    polygon(points, (220, 120, 88), (130, 62, 52))


def shell(x, y, r, turn):
    fan = [(x + r * math.cos(t), y + r * math.sin(t)) for t in np.linspace(turn - 1.1, turn + 1.1, 9)]
    polygon(fan + [(x - r * 0.3 * math.cos(turn), y - r * 0.3 * math.sin(turn))], (240, 196, 176), (140, 88, 84))
    for t in np.linspace(turn - 0.7, turn + 0.7, 4):
        draw.line([(3 * x, 3 * y), (3 * (x + r * 0.9 * math.cos(t)), 3 * (y + r * 0.9 * math.sin(t)))], fill=(170, 108, 100), width=2)


for kind, count, low, high in ((shard, 90, 9, 17), (star, 70, 6, 9), (shell, 110, 5, 8)):
    for _ in range(count):
        kind(*rng.uniform(0, N, 2), rng.uniform(low, high), rng.uniform(0, 6.28))
for _ in range(1500):
    x, y, r = *rng.uniform(0, 3 * N, 2), rng.uniform(2, 5)
    draw.ellipse((x - r, y - r, x + r, y + r), fill=tuple(int(c) for c in rng.uniform(120, 200) * np.array((1, 0.95, 0.85))))
os.makedirs(OUT, exist_ok=True)
picture.resize((N, N), Image.Resampling.LANCZOS).save(f"{OUT}/map.png")

# The glow: the net of light, and specks that shine in the dark
glow = np.zeros((N, N, 3), np.float32) + light[..., None] ** 1.6 * np.asarray((60, 150, 150), np.float32)
specks = Image.new("L", (N, N))
dots = ImageDraw.Draw(specks)
for _ in range(420):
    x, y, r = *rng.uniform(0, N, 2), rng.uniform(0.8, 2.2)
    dots.ellipse((x - r, y - r, x + r, y + r), fill=255)
halo = np.asarray(specks.filter(ImageFilter.GaussianBlur(4)), np.float32) * 1.5 + np.asarray(specks, np.float32)
glow += np.clip(halo, 0, 255)[..., None] / 255 * np.asarray((150, 255, 225), np.float32)
Image.fromarray(np.clip(glow, 0, 255).astype(np.uint8)).save(f"{OUT}/glow.png")
