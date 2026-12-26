#!/usr/bin/env python3
"""Create the original Royal Sheru app icon using only Python's standard library."""
import math
import struct
import zlib
from pathlib import Path

W = H = 1024
pixels = bytearray(W * H * 4)


def put(x, y, color):
    if 0 <= x < W and 0 <= y < H:
        i = (y * W + x) * 4
        pixels[i:i + 4] = bytes(color)


def rect(x0, y0, x1, y1, color):
    for y in range(max(0, int(y0)), min(H, int(y1))):
        for x in range(max(0, int(x0)), min(W, int(x1))):
            put(x, y, color)


def ellipse(cx, cy, rx, ry, color):
    for y in range(max(0, int(cy - ry)), min(H, int(cy + ry + 1))):
        for x in range(max(0, int(cx - rx)), min(W, int(cx + rx + 1))):
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1:
                put(x, y, color)


def polygon(points, color):
    miny = max(0, int(min(p[1] for p in points)))
    maxy = min(H - 1, int(max(p[1] for p in points)))
    for y in range(miny, maxy + 1):
        intersections = []
        for i, (x1, y1) in enumerate(points):
            x2, y2 = points[(i + 1) % len(points)]
            if y1 == y2:
                continue
            if min(y1, y2) <= y < max(y1, y2):
                intersections.append(x1 + (y - y1) * (x2 - x1) / (y2 - y1))
        intersections.sort()
        for i in range(0, len(intersections) - 1, 2):
            for x in range(max(0, int(intersections[i])), min(W, int(intersections[i + 1]) + 1)):
                put(x, y, color)


def line(x0, y0, x1, y1, width, color):
    steps = int(max(abs(x1 - x0), abs(y1 - y0))) + 1
    for i in range(steps + 1):
        t = i / steps
        ellipse(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, width / 2, width / 2, color)


# Cinematic midnight-blue background with a warm royal glow.
for y in range(H):
    for x in range(W):
        glow = max(0.0, 1.0 - math.hypot(x - 760, y - 210) / 850)
        vignette = max(0.0, 1.0 - math.hypot(x - 512, y - 512) / 850)
        put(x, y, (int(7 + 18 * glow + 5 * vignette), int(10 + 12 * glow + 5 * vignette), int(24 + 20 * glow + 8 * vignette), 255))

# Golden palace skyline behind the character.
gold_dark = (115,  70, 20, 255)
gold = (238, 174, 55, 255)
gold_light = (255, 216, 112, 255)
rect(85, 510, 940, 930, gold_dark)
for x, w, h in [(120, 130, 230), (280, 100, 300), (650, 110, 280), (790, 120, 220)]:
    rect(x, 650 - h, x + w, 850, gold_dark)
    ellipse(x + w / 2, 650 - h, w / 2, 65, gold_dark)
    rect(x + w / 2 - 5, 570 - h, x + w / 2 + 5, 610 - h, gold)
    for wx in range(x + 20, x + w - 10, 35):
        rect(wx, 690 - h / 3, wx + 12, 725 - h / 3, gold)
rect(430, 570, 600, 860, gold_dark)
ellipse(515, 570, 85, 100, gold_dark)
line(515, 455, 515, 510, 10, gold)
for x in range(150, 900, 75):
    rect(x, 790, x + 24, 850, gold)

# Royal red suit and shoulders.
red = (126, 12,  30, 255)
red_light = (177, 24, 42, 255)
polygon([(120, 1024), (175, 790), (300, 690), (410, 660), (614, 660), (730, 700), (855, 805), (920, 1024)], red)
polygon([(300, 710), (410, 660), (512, 850), (385, 1024), (220, 1024)], red_light)
polygon([(724, 710), (614, 660), (512, 850), (640, 1024), (810, 1024)], red_light)
polygon([(410, 660), (512, 850), (614, 660), (565, 640), (512, 730), (460, 640)], (246, 232, 200, 255))
line(512, 850, 512, 1024, 12, gold)

# Mane locks and white lion face.
for i in range(20):
    a = i * math.tau / 20
    ellipse(512 + math.cos(a) * 225, 385 + math.sin(a) * 235, 72, 82, gold_dark if i % 2 else (221, 201, 158, 255))
ellipse(512, 385, 245, 255, (232, 216, 180, 255))
ellipse(512, 385, 190, 205, (250, 244, 224, 255))
ellipse(365, 235, 65, 78, (250, 244, 224, 255))
ellipse(659, 235, 65, 78, (250, 244, 224, 255))
ellipse(365, 235, 32, 42, (194, 148, 116, 255))
ellipse(659, 235, 32, 42, (194, 148, 116, 255))
# Muzzle, nose and mouth.
ellipse(512, 500, 125, 88, (255, 250, 235, 255))
ellipse(512, 438,  50, 32, ( 40,  30, 35, 255))
line(512, 465, 512, 510, 9, (90,  60, 55, 255))
line(512, 510, 455, 535, 8, (90, 60, 55, 255))
line(512, 510, 569, 535, 8, (90, 60, 55, 255))
# Premium sunglasses with gold frames.
rect(350, 330, 490, 420, gold)
rect(534, 330, 674, 420, gold)
rect(362, 340, 478, 408, (12, 18, 28, 255))
rect(546, 340, 662, 408, (12, 18, 28, 255))
rect(488, 355, 536, 375, gold)
line(360, 350, 300, 325, 12, gold)
line(664, 350, 724, 325, 12, gold)
line(385, 355, 445, 355, 8, (90, 130, 155, 255))
line(570, 355, 630, 355, 8, (90, 130, 155, 255))
# Gold chain and medallion.
for i in range(9):
    x = 350 + i * 40
    y = 720 + int(45 * math.sin(i / 8 * math.pi))
    ellipse(x, y, 18, 18, gold)
    ellipse(x, y, 9, 9, red)
ellipse(512, 805, 48, 48, gold_light)
ellipse(512, 805, 29, 29, red)
# Crown and border finish.
polygon([(390, 150), (420, 65), (475, 125), (512,  40), (550, 125), (605, 65), (634, 150)], gold_light)
rect(390, 145, 634, 175, gold)
for x, y in [(405, 80), (512, 55), (619, 80)]:
    ellipse(x, y, 13, 13, (255, 244, 180, 255))
rect(18, 18, 1006, 34, gold)
rect(18, 990, 1006, 1006, gold)
rect(18, 18, 34, 1006, gold)
rect(990, 18, 1006, 1006, gold)


def save(path):
    raw = b''.join(b'\x00' + bytes(pixels[y * W * 4:(y + 1) * W * 4]) for y in range(H))
    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data) & 0xffffffff)
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', W, H, 8, 6, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(png)


root = Path(__file__).resolve().parents[1]
save(root / 'Assets' / 'Art' / 'AppIcon.png')
save(root / 'Assets' / 'Resources' / 'UI' / 'RoyalSheruIcon.png')
print('Created original Royal Sheru app icon (1024 x 1024).')
