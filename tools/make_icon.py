"""Generates the AwaAlchemy app icon, favicon and README mark (pure PIL, no external assets)."""
from __future__ import annotations

import math
import os
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = 1024  # working supersampled size


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def gradient(size, top, bottom):
    img = Image.new("RGB", size)
    px = img.load()
    w, h = size
    for y in range(h):
        c = lerp(top, bottom, y / max(1, h - 1))
        for x in range(w):
            px[x, y] = c
    return img


def rounded_mask(size, radius):
    m = Image.new("L", size, 0)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle([0, 0, size[0] - 1, size[1] - 1], radius=radius, fill=255)
    return m


def radial_glow(size, center, radius, color, strength=255):
    w, h = size
    layer = Image.new("RGBA", size, (0, 0, 0, 0))
    px = layer.load()
    cx, cy = center
    for y in range(max(0, int(cy - radius)), min(h, int(cy + radius))):
        for x in range(max(0, int(cx - radius)), min(w, int(cx + radius))):
            dist = math.hypot(x - cx, y - cy) / radius
            if dist < 1:
                a = int(strength * (1 - dist) ** 2.2)
                px[x, y] = (color[0], color[1], color[2], a)
    return layer.filter(ImageFilter.GaussianBlur(S // 70))


def main():
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    # Background rounded tile with vertical gradient.
    bg = gradient((S, S), (17, 27, 41), (7, 12, 19)).convert("RGBA")
    img.paste(bg, (0, 0), rounded_mask((S, S), int(S * 0.22)))

    # Ambient glows.
    img.alpha_composite(Image.composite(radial_glow((S, S), (S * 0.24, S * 0.18), S * 0.52, (240, 162, 74), 130),
                                          Image.new("RGBA", (S, S), (0, 0, 0, 0)), rounded_mask((S, S), int(S * 0.22))))
    img.alpha_composite(Image.composite(radial_glow((S, S), (S * 0.82, S * 0.84), S * 0.5, (45, 212, 191), 90),
                                          Image.new("RGBA", (S, S), (0, 0, 0, 0)), rounded_mask((S, S), int(S * 0.22))))

    d = ImageDraw.Draw(img)

    # Inner border highlight.
    d.rounded_rectangle([S * 0.012, S * 0.012, S * 0.988, S * 0.988], radius=int(S * 0.21),
                        outline=(255, 214, 150, 80), width=int(S * 0.012))
    d.rounded_rectangle([S * 0.022, S * 0.022, S * 0.978, S * 0.978], radius=int(S * 0.2),
                        outline=(255, 255, 255, 18), width=int(S * 0.008))

    # Pixel grid dots in the background.
    for gy in range(7):
        for gx in range(7):
            x = S * (0.17 + gx * 0.11)
            y = S * (0.19 + gy * 0.11)
            if (gx + gy) % 2 == 0:
                d.rectangle([x, y, x + S * 0.012, y + S * 0.012], fill=(255, 255, 255, 16))

    # Flask mask: neck + conical body with rounded bottom.
    mask = Image.new("L", (S, S), 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle([S * 0.435, S * 0.20, S * 0.565, S * 0.30], radius=int(S * 0.025), fill=255)
    # Rim.
    md.rounded_rectangle([S * 0.385, S * 0.175, S * 0.615, S * 0.225], radius=int(S * 0.028), fill=255)
    # Neck.
    md.rectangle([S * 0.448, S * 0.22, S * 0.552, S * 0.44], fill=255)
    # Body trapezoid.
    md.polygon([(S * 0.448, S * 0.42), (S * 0.552, S * 0.42), (S * 0.80, S * 0.785), (S * 0.20, S * 0.785)], fill=255)
    md.ellipse([S * 0.20, S * 0.62, S * 0.80, S * 0.93], fill=255)
    # Cut the interior so the flask reads as glass.
    inner = Image.new("L", (S, S), 0)
    idraw = ImageDraw.Draw(inner)
    idraw.rounded_rectangle([S * 0.455, S * 0.245, S * 0.545, S * 0.50], radius=int(S * 0.012), fill=255)
    idraw.polygon([(S * 0.455, S * 0.44), (S * 0.545, S * 0.44), (S * 0.775, S * 0.78), (S * 0.225, S * 0.78)], fill=255)
    idraw.ellipse([S * 0.225, S * 0.645, S * 0.775, S * 0.905], fill=255)

    rim = Image.composite(mask, Image.new("L", (S, S), 0), Image.eval(inner, lambda v: 255 - v))
    glass_fill = gradient((S, S), (44, 62, 84), (18, 28, 42)).convert("RGBA")
    rim_color = gradient((S, S), (255, 224, 168), (232, 151, 62)).convert("RGBA")

    shadow = rim.filter(ImageFilter.GaussianBlur(S * 0.028))
    glow_color = Image.new("RGBA", (S, S), (240, 162, 74, 120))
    img.alpha_composite(Image.merge("RGBA", (*glow_color.split()[:3], shadow.point(lambda v: int(v * 0.55)))))

    img.paste(glass_fill, (0, 0), inner)
    img.paste(rim_color, (0, 0), rim)

    # Liquid inside the flask (teal → emerald gradient, clipped to inner).
    liquid_mask = Image.new("L", (S, S), 0)
    ld = ImageDraw.Draw(liquid_mask)
    ld.ellipse([S * 0.235, S * 0.615, S * 0.765, S * 0.895], fill=255)
    ld.polygon([(S * 0.26, S * 0.70), (S * 0.74, S * 0.70), (S * 0.70, S * 0.80), (S * 0.30, S * 0.80)], fill=255)
    liquid_mask = Image.composite(liquid_mask, Image.new("L", (S, S), 0), inner)
    liquid_color = gradient((S, S), (110, 240, 224), (30, 170, 178)).convert("RGBA")
    img.paste(liquid_color, (0, 0), liquid_mask)

    # Liquid surface highlight.
    d.arc([S * 0.245, S * 0.62, S * 0.755, S * 0.895], 200, 340, fill=(220, 255, 250, 200), width=int(S * 0.016))

    # Bubbles.
    d = ImageDraw.Draw(img)
    for cx, cy, r, a in [(0.42, 0.78, 0.035, 220), (0.56, 0.82, 0.025, 200), (0.63, 0.74, 0.02, 190),
                         (0.36, 0.70, 0.015, 180), (0.48, 0.69, 0.013, 170)]:
        x, y, rr = S * cx, S * cy, S * r
        d.ellipse([x - rr, y - rr, x + rr, y + rr], outline=(235, 255, 252, a), width=int(S * 0.009))

    # Glass highlight stroke.
    d.line([(S * 0.47, S * 0.31), (S * 0.47, S * 0.47)], fill=(255, 255, 255, 110), width=int(S * 0.014))
    d.line([(S * 0.28, S * 0.76), (S * 0.32, S * 0.70)], fill=(255, 255, 255, 120), width=int(S * 0.014))

    # Pixel sparkles around the flask.
    def sparkle(cx, cy, size, color):
        x, y, s = S * cx, S * cy, S * size
        d.polygon([(x, y - s), (x + s * 0.26, y - s * 0.26), (x + s, y), (x + s * 0.26, y + s * 0.26),
                   (x, y + s), (x - s * 0.26, y + s * 0.26), (x - s, y), (x - s * 0.26, y - s * 0.26)], fill=color)

    sparkle(0.76, 0.24, 0.07, (255, 213, 140, 255))
    sparkle(0.23, 0.34, 0.042, (126, 232, 216, 255))
    sparkle(0.81, 0.47, 0.028, (255, 255, 255, 200))
    sparkle(0.17, 0.62, 0.022, (255, 213, 140, 210))

    # Pixel dust.
    for cx, cy, c in [(0.70, 0.13, (240, 162, 74, 230)), (0.84, 0.30, (126, 232, 216, 230)),
                      (0.28, 0.20, (255, 213, 140, 220)), (0.19, 0.48, (255, 255, 255, 150)),
                      (0.83, 0.63, (240, 162, 74, 220))]:
        x, y, sz = S * cx, S * cy, S * 0.016
        d.rectangle([x - sz, y - sz, x + sz, y + sz], fill=c)

    # Downsample with Lanczos.
    final = img.resize((512, 512), Image.LANCZOS)
    os.makedirs(os.path.join(ROOT, "docs", "assets"), exist_ok=True)
    os.makedirs(os.path.join(ROOT, "assets"), exist_ok=True)
    os.makedirs(os.path.join(ROOT, "src", "AwaAlchemy.Browser", "wwwroot"), exist_ok=True)

    final.save(os.path.join(ROOT, "docs", "assets", "icon.png"))
    final.save(os.path.join(ROOT, "assets", "icon.png"))
    final.save(os.path.join(ROOT, "src", "AwaAlchemy.Browser", "wwwroot", "favicon.ico"),
               sizes=[(16, 16), (32, 32), (48, 48), (64, 64)])
    final.save(os.path.join(ROOT, "assets", "app.ico"),
               sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
    final.resize((256, 256), Image.LANCZOS).save(os.path.join(ROOT, "docs", "assets", "icon-256.png"))
    print("icons written")


if __name__ == "__main__":
    main()
