"""Render the 1280x640 social preview card (docs/social-preview.png)."""
from __future__ import annotations

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
W, H = 1280, 640
BG = "#050a13"
PANEL = "#091321"
PANEL_2 = "#0d1a2d"
BORDER = "#263c59"
TEXT = "#edf6ff"
MUTED = "#8fa8c7"
BLUE = "#62c3ff"
VIOLET = "#b184ff"
GREEN = "#4fd58f"
YELLOW = "#ffd166"
RED = "#ff6b8b"

FONT_UI = "C:/Windows/Fonts/segoeui.ttf"
FONT_UI_BOLD = "C:/Windows/Fonts/seguisb.ttf"
FONT_MONO = "C:/Windows/Fonts/CascadiaMono.ttf"


def font(path: str, size: int) -> ImageFont.FreeTypeFont:
    return ImageFont.truetype(path, size)


def rr(d, box, radius, fill, outline=None, width=1):
    d.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def background() -> Image.Image:
    im = Image.new("RGB", (W, H), BG)
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    g = ImageDraw.Draw(glow)
    g.ellipse((-260, 260, 580, 950), fill=(95, 178, 255, 55))
    g.ellipse((760, -420, 1530, 360), fill=(177, 132, 255, 45))
    glow = glow.filter(ImageFilter.GaussianBlur(90))
    im.paste(glow, (0, 0), glow)
    grid = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(grid)
    for x in range(0, W, 42):
        gd.line((x, 0, x, H), fill=(139, 200, 255, 12))
    for y in range(0, H, 42):
        gd.line((0, y, W, y), fill=(139, 200, 255, 12))
    im.paste(grid, (0, 0), grid)
    return im


def logo(d, x, y, s=92):
    rr(d, (x, y, x + s, y + s), 24, "#0c1a30", "#314c70", 2)
    d.line((x + s * .3, y + s * .24, x + s * .3, y + s * .76), fill=BLUE, width=9)
    d.line((x + s * .7, y + s * .24, x + s * .7, y + s * .76), fill=VIOLET, width=9)
    d.line((x + s * .3, y + s * .5, x + s * .7, y + s * .5), fill="#7d9cff", width=9)
    for cx, cy in ((.3, .24), (.7, .76)):
        d.ellipse((x + s * cx - 6, y + s * cy - 6, x + s * cx + 6, y + s * cy + 6), fill=TEXT)
    d.ellipse((x + s * .5 - 8, y + s * .5 - 8, x + s * .5 + 8, y + s * .5 + 8), fill=RED)


def main():
    im = background()
    d = ImageDraw.Draw(im)
    mono = font(FONT_MONO, 18)
    mono_b = font(FONT_MONO, 21)

    logo(d, 86, 76)
    d.text((204, 70), "HarmonyMap", font=font(FONT_UI_BOLD, 76), fill=TEXT)
    d.text((208, 170), "Static Harmony patch map and conflict detector for BepInEx / Unity modpacks", font=font(FONT_UI, 23), fill=MUTED)

    x = 208
    for label, color in (("NO CODE EXECUTION", GREEN), ("HTML + JSON", BLUE), ("CI-READY", VIOLET)):
        f = font(FONT_UI_BOLD, 14)
        w = int(d.textlength(label, font=f)) + 62
        rr(d, (x, 222, x + w, 264), 21, "#0c1b30", "#294461", 1)
        d.ellipse((x + 18, 237, x + 30, 249), fill=color)
        d.text((x + 42, 243), label, anchor="lm", font=f, fill=TEXT)
        x += w + 14

    # Terminal mock with the real fixture numbers.
    rr(d, (80, 312, 1200, 584), 26, PANEL, BORDER, 2)
    d.rounded_rectangle((82, 314, 1198, 366), radius=24, fill=PANEL_2)
    d.rectangle((82, 344, 1198, 366), fill=PANEL_2)
    d.line((82, 366, 1198, 366), fill=BORDER, width=2)
    for j, c in enumerate((RED, YELLOW, GREEN)):
        d.ellipse((112 + j * 24, 333, 126 + j * 24, 347), fill=c)
    d.text((640, 340), "hmap scan", anchor="mm", font=mono, fill=MUTED)

    d.text((116, 390), "\u276f", font=mono_b, fill=BLUE)
    d.text((146, 390), 'hmap scan --plugins "BepInEx/plugins" --html report.html', font=mono_b, fill=TEXT)

    for i, (label, value) in enumerate((("Assemblies scanned", "2"), ("Patch methods", "8"), ("Targets", "5"), ("Conflict groups", "2"))):
        y = 446 + i * 30
        d.text((118, y), label, font=mono, fill=MUTED)
        d.text((470, y), value, anchor="ra", font=mono, fill=TEXT)

    tag = font(FONT_UI_BOLD, 14)
    rr(d, (560, 436, 1166, 500), 16, "#211d22", "#6b5730", 1)
    d.text((584, 468), "WARNING", anchor="lm", font=tag, fill=YELLOW)
    d.text((676, 447), "Game.Player.TakeDamage(System.Int32)", font=mono, fill=TEXT)
    d.text((676, 472), "3 patches \u00b7 2 mods", font=font(FONT_MONO, 15), fill=MUTED)

    rr(d, (560, 512, 1166, 560), 16, "#0f2438", "#315e85", 1)
    d.text((584, 536), "INFO", anchor="lm", font=tag, fill=BLUE)
    d.text((676, 536), "Game.World.Save", anchor="lm", font=mono, fill=TEXT)
    d.text((1142, 536), "2 patches", anchor="rm", font=font(FONT_MONO, 15), fill=MUTED)

    out = DOCS / "social-preview.png"
    im.save(out, optimize=True)
    print(f"wrote {out} ({out.stat().st_size:,} bytes)")


if __name__ == "__main__":
    main()
