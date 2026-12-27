"""Draws the props of Kettle Reef: a town that sea creatures made out of sunken household things."""
import math
import os

from ink import Drawing, INK

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "pictures")
COPPER, BRASS, CREAM = (214, 122, 72), (222, 178, 88), (236, 226, 200)
SAND = (226, 202, 150)


def mound(d, cx, y, width, height=26):
    d.shape([(cx - width / 2, y + 6), (cx - width * 0.36, y - height * 0.6), (cx, y - height), (cx + width * 0.36, y - height * 0.6),
             (cx + width / 2, y + 6), (cx, y + 14)], SAND, soft=10)


def kettle_house():
    d = Drawing(560, 560)
    d.tube([(396, 380), (446, 350), (462, 286), (506, 252)], 34, 17, COPPER)                      # spout, the chimney
    d.ellipse(510, 246, 23, 11, (92, 48, 40), turn=-0.5, soft=6)
    d.tube([(150, 262), (120, 130), (270, 74), (420, 130), (396, 262)], 13, 13, (92, 66, 62))     # handle
    d.tube([(222, 86), (270, 75), (318, 86)], 19, 19, (150, 60, 52))
    body = d.shape([(118, 470), (92, 390), (128, 290), (200, 240), (270, 230), (342, 240), (414, 290), (450, 390), (424, 470), (270, 492)], COPPER, soft=60)
    for y in (318, 436):
        d.line([(96, y), (270, y + 22), (446, y)], 5, (142, 70, 48), inside=body)
    for i in range(9):
        d.ellipse(124 + i * 37, 452 + 12 * math.sin(i / 8 * math.pi), 5, 5, (246, 176, 120), soft=3, outline=2)
    d.shape([(186, 252), (204, 212), (270, 196), (336, 212), (354, 252), (270, 268)], (196, 104, 62), soft=22)   # lid
    d.ellipse(270, 184, 20, 20, BRASS, soft=12)
    d.door(270, 486, 84, 116, (70, 122, 128))
    d.window(174, 368, 33)
    d.window(366, 368, 33)
    d.window(270, 306, 23)
    mound(d, 130, 492, 170)
    mound(d, 408, 492, 190)
    d.bubble(520, 196, 17); d.bubble(500, 150, 12); d.bubble(526, 112, 20)
    d.save(f"{OUT}/kettle_house.png", 512)


def boot_tower():
    d = Drawing(520, 700)
    boot = (128, 132, 70)
    d.tube([(236, 130), (236, 36)], 6, 5, (120, 84, 60))                                         # flag pole
    d.shape([(240, 38), (300, 46), (344, 36), (330, 66), (344, 94), (296, 86), (240, 96)], (206, 72, 62), soft=10)
    body = d.shape([(132, 156), (236, 142), (340, 156), (334, 300), (336, 430), (400, 480), (444, 550), (436, 606), (280, 622),
                    (132, 612), (118, 520), (140, 400), (134, 270)], boot, soft=56)
    d.shape([(116, 600), (180, 612), (280, 616), (442, 594), (450, 636), (300, 652), (112, 640)], (84, 56, 48), soft=12)  # sole
    d.shape([(116, 146), (236, 122), (356, 146), (354, 190), (236, 206), (118, 190)], (178, 166, 96), soft=16)            # cuff
    for i, y in enumerate((398, 436, 474)):                                                      # laces, a ladder to the door
        d.line([(262 + i * 16, y + 18), (350 + i * 18, y - 6 + i * 6)], 9, INK, curved=False, inside=body)
        d.line([(262 + i * 16, y + 18), (350 + i * 18, y - 6 + i * 6)], 5, CREAM, curved=False, inside=body)
    d.window(200, 262, 30)
    d.window(284, 330, 25)
    d.window(196, 400, 25)
    d.door(212, 606, 78, 112, (176, 76, 58))
    d.shape([(356, 520), (392, 504), (424, 532), (418, 566), (376, 566), (352, 548)], (166, 116, 70), curved=True, soft=10)  # patch
    d.line([(360, 526), (416, 560)], 3); d.line([(414, 528), (362, 556)], 3)
    mound(d, 130, 640, 150); mound(d, 400, 642, 180)
    d.save(f"{OUT}/boot_tower.png", 512)


def bathtub_cafe():
    d = Drawing(680, 520)
    for x in (150, 530):                                                                          # poles of the awning
        d.tube([(x, 310), (x, 130)], 7, 7, BRASS, soft=6)
    top = [(92, 150), (150, 74), (530, 74), (588, 150)]
    mask = d.shape(top, (232, 220, 190), curved=False, soft=14)
    for i in range(8):
        a, b = i / 8, (i + 0.5) / 8
        x = lambda t, y: (150 + 380 * t, y) if y == 74 else (92 + 496 * t, y)
        d.shape([x(a, 74), x(b, 74), x(b, 150), x(a, 150)], (60, 134, 140), curved=False, outline=0, shade=0.1)
        d.shape([(92 + 62 * i, 148), (92 + 62 * i + 62, 148), (92 + 62 * i + 50, 180), (92 + 62 * i + 12, 180)],
                (60, 134, 140) if i % 2 else (232, 220, 190), soft=6)
    d.line(top + [top[0]], 5, curved=False)
    d.tube([(556, 330), (604, 300), (604, 226), (570, 214)], 11, 11, BRASS, soft=8)               # tap
    d.ellipse(604, 210, 22, 9, BRASS, soft=5)
    for x, s in ((166, -1), (514, 1)):                                                            # clawed feet
        d.tube([(x, 420), (x + 22 * s, 456), (x + 6 * s, 484)], 20, 13, BRASS, soft=12)
        d.ellipse(x + 10 * s, 488, 25, 14, BRASS, soft=8)
    d.shape([(82, 306), (340, 316), (598, 306), (574, 400), (500, 446), (340, 456), (180, 446), (106, 400)], CREAM, soft=44, shade=0.45)
    d.shape([(62, 294), (340, 304), (618, 294), (622, 324), (340, 336), (58, 324)], (250, 244, 226), soft=10)
    d.shape([(262, 352), (418, 352), (418, 430), (262, 430)], (150, 98, 62), curved=False, soft=8)  # sign with a cup
    d.shape([(306, 372), (364, 372), (356, 408), (336, 416), (314, 408)], CREAM, soft=6, outline=3)
    d.line([(364, 378), (382, 386), (360, 400)], 5, CREAM)
    for x, c in ((224, (212, 86, 70)), (330, (84, 146, 104)), (438, (216, 160, 70))):              # stools with cushions as guests' seats
        d.tube([(x, 300), (x, 268)], 6, 6, BRASS, soft=4)
        d.ellipse(x, 262, 31, 13, c, soft=8)
    d.bubble(120, 268, 15); d.bubble(286, 226, 12); d.bubble(492, 236, 17)
    d.save(f"{OUT}/bathtub_cafe.png", 420)


def gramophone():
    d = Drawing(500, 560)
    d.tube([(300, 420), (356, 372), (330, 300), (270, 262)], 13, 22, BRASS, soft=12)
    horn = [(286, 288), (196, 292), (84, 262), (42, 176), (86, 84), (180, 42), (270, 78), (318, 166), (312, 256)]
    d.shape(horn, (176, 78, 104), soft=40)
    for i in range(9):                                                                             # the horn opens like a sea lily
        a = i / 9 * 2 * math.pi
        d.ellipse(170 + 104 * math.cos(a), 164 + 98 * math.sin(a), 38, 30, (222, 120, 132), turn=a, soft=14, outline=4)
    d.ellipse(170, 164, 100, 94, (206, 98, 116), soft=36, outline=0)
    d.ellipse(178, 172, 50, 47, (78, 34, 58), soft=22)
    for i in range(9):
        a = (i + 0.5) / 9 * 2 * math.pi
        d.line([(178 + 52 * math.cos(a), 172 + 50 * math.sin(a)), (170 + 96 * math.cos(a), 164 + 90 * math.sin(a))], 4, (150, 58, 84))
    d.ellipse(270, 418, 132, 24, (44, 40, 52), soft=8)                                             # record
    d.ellipse(270, 416, 40, 8, (216, 170, 84), soft=4, outline=2)
    d.shape([(128, 424), (412, 424), (424, 516), (116, 516)], (140, 84, 56), curved=False, soft=18)
    d.shape([(104, 510), (436, 510), (446, 540), (94, 540)], (108, 62, 46), curved=False, soft=8)
    d.window(200, 470, 26); d.window(340, 470, 26)
    d.tube([(420, 466), (462, 466), (462, 436)], 7, 7, BRASS, soft=5)
    d.save(f"{OUT}/gramophone.png", 460)


def teacup_light():
    d = Drawing(420, 760)
    cups = [(210, 640, 128, (98, 150, 178)), (206, 520, 108, CREAM), (214, 414, 90, (206, 98, 84)), (208, 322, 74, CREAM)]
    for i, (x, y, r, color) in enumerate(cups):
        side = 1 if i % 2 else -1
        d.tube([(x + side * r * 0.85, y - 44), (x + side * r * 1.4, y - 30), (x + side * r * 1.2, y + 18), (x + side * r * 0.7, y + 24)], 9, 9, color, soft=6)
        d.shape([(x - r, y - 58), (x + r, y - 58), (x + r * 0.9, y + 6), (x + r * 0.55, y + 52), (x - r * 0.55, y + 52), (x - r * 0.9, y + 6)], color, soft=34)
        d.ellipse(x, y - 58, r * 1.03, 13, tuple(min(255, c + 24) for c in color), soft=6)
        dot = CREAM if color != CREAM else (74, 118, 160)
        for k in range(-2, 3):
            d.ellipse(x + k * r * 0.36, y - 16 + abs(k) * -3, 8, 8, dot, soft=4, outline=2.5)
    d.shape([(166, 262), (254, 262), (246, 176), (174, 176)], (255, 226, 130), curved=False, soft=14, shade=0.2)       # lamp
    for x in (196, 224):
        d.line([(x, 178), (x, 262)], 4, curved=False)
    d.shape([(150, 182), (210, 98), (270, 182), (210, 192)], (74, 118, 160), soft=18)
    d.ellipse(210, 100, 11, 11, BRASS, soft=6)
    d.door(210, 692, 66, 82, (84, 60, 60))
    mound(d, 120, 696, 170); mound(d, 306, 698, 180)
    d.save(f"{OUT}/teacup_light.png", 512)


def parasol_jelly():
    d = Drawing(440, 620)
    for i, (x, sway) in enumerate(((104, -26), (160, 20), (220, -16), (280, 22), (336, 28))):
        d.tube([(x, 250), (x + sway, 340), (x - sway * 0.6, 430), (x + sway * 0.7, 500 + (i % 2) * 44)], 9, 3, (240, 170, 92), soft=6, outline=4)
    d.tube([(220, 240), (220, 470), (220, 548), (182, 560), (170, 528)], 6, 6, (110, 70, 58), soft=5)                  # the parasol's handle
    d.shape([(36, 262), (60, 150), (130, 72), (220, 46), (310, 72), (380, 150), (404, 262), (362, 236), (320, 266), (270, 238),
             (220, 268), (170, 238), (120, 266), (78, 236)], (64, 166, 160), soft=52)
    for x in (120, 170, 270, 320):
        d.line([(220, 48), ((x + 220) / 2 + (x - 220) * 0.28, 130), (x, 250)], 5, (28, 96, 104))
    for x, y in ((96, 196), (150, 160), (220, 190), (290, 160), (344, 196)):
        d.ellipse(x, y, 13, 13, (250, 204, 110), soft=6, outline=3)
    d.tube([(220, 50), (220, 18)], 7, 4, BRASS, soft=5)
    d.save(f"{OUT}/parasol_jelly.png", 420)


def branch(d, x, y, angle, length, width, color, depth):
    end = (x + length * math.cos(angle), y - length * math.sin(angle))
    bend = ((x + end[0]) / 2 + 8 * math.sin(depth * 3), (y + end[1]) / 2)
    if depth:
        for k, turn in enumerate((-0.52, 0.06, 0.55) if depth > 1 else (-0.42, 0.42)):
            branch(d, *end, angle + turn, length * (0.72 - 0.06 * (k % 2)), width * 0.74, color, depth - 1)
    d.tube([(x, y), bend, end], width, width * 0.78, color, soft=10, outline=5)
    if not depth:
        d.ellipse(*end, width * 1.15, width * 1.15, tuple(min(255, c + 50) for c in color), soft=6, outline=0)


def corals():
    for name, length, color in (("coral_red", 130, (222, 92, 78)), ("coral_blue", 118, (92, 124, 196))):
        d = Drawing(520, 520)
        branch(d, 260, 486, math.pi / 2, length, 25, color, 3 if name == "coral_red" else 2)
        mound(d, 260, 490, 210, 30)
        d.save(f"{OUT}/{name}.png", 320)

    d = Drawing(480, 460)
    for x, top, r in ((120, 210, 34), (362, 190, 36), (190, 96, 42), (296, 128, 40), (246, 236, 38), (86, 326, 26), (404, 318, 27)):
        d.tube([(240 + (x - 240) * 0.55, 420), (240 + (x - 240) * 0.85, (420 + top) / 2), (x, top)], r * 0.72, r, (226, 164, 74), soft=22)
        d.ellipse(x, top - r * 0.3, r * 0.95, r * 0.55, (250, 208, 120), soft=8)
        d.ellipse(x, top - r * 0.3, r * 0.58, r * 0.3, (110, 58, 44), soft=6, outline=2)
    mound(d, 240, 430, 260, 30)
    d.save(f"{OUT}/coral_pipes.png", 300)


def kelp():
    d = Drawing(320, 620)
    for x, sway, top, color in ((104, 30, 170, (62, 116, 84)), (222, -30, 120, (74, 132, 88)), (160, 26, 40, (96, 152, 92))):
        spine = [(160 + (x - 160) * 0.5, 590), (x + sway, 460), (x - sway, 320), (x + sway * 0.8, (320 + top) / 2), (x, top)]
        for i in range(1, 9):
            t = i / 9
            k = min(int(t * 4), 3); u = t * 4 - k
            px, py = (spine[k][j] + (spine[k + 1][j] - spine[k][j]) * u for j in (0, 1))
            side = 1 if i % 2 else -1
            d.ellipse(px + side * 26, py - 12, 32 * (1.15 - t * 0.5), 12, color, turn=-side * 0.6, soft=8, outline=4.5)
        d.tube(spine, 9, 4, color, soft=8, outline=4.5)
    mound(d, 160, 592, 190, 26)
    d.save(f"{OUT}/kelp.png", 400)


def anemone():
    d = Drawing(420, 340)
    for row, (n, spread, length, color) in enumerate(((11, 1.32, 190, (120, 84, 150)), (9, 1.05, 150, (164, 112, 178)), (6, 0.7, 108, (206, 150, 200)))):
        for i in range(n):
            a = -spread + 2 * spread * i / (n - 1)
            end = (210 + math.sin(a) * length, 258 - math.cos(a) * length * 0.95)
            d.tube([(210 + math.sin(a) * 46, 262), (210 + math.sin(a) * length * 0.6 + 8, 250 - math.cos(a) * length * 0.55), end], 13, 8, color, soft=9, outline=4)
            d.ellipse(*end, 11, 11, (246, 214, 150), soft=6, outline=3)
    d.shape([(120, 300), (134, 240), (210, 222), (286, 240), (300, 300), (210, 316)], (128, 74, 112), soft=24)
    mound(d, 210, 308, 270, 22)
    d.save(f"{OUT}/anemone.png", 240)


if __name__ == "__main__":
    from concurrent.futures import ProcessPoolExecutor
    os.makedirs(OUT, exist_ok=True)
    with ProcessPoolExecutor(5) as pool:
        for job in [pool.submit(f) for f in (kettle_house, boot_tower, bathtub_cafe, gramophone, teacup_light, parasol_jelly, corals, kelp, anemone)]:
            job.result()
