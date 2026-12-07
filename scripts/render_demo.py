"""Render the README terminal demo as deterministic PNG and animated GIF assets."""
from __future__ import annotations

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"
W, H = 1200, 720
BG = "#050a13"
PANEL = "#091321"
PANEL_2 = "#0d1a2d"
BORDER = "#263c59"
TEXT = "#dce9f8"
MUTED = "#728aa8"
BLUE = "#62c3ff"
VIOLET = "#b184ff"
GREEN = "#4fd58f"
YELLOW = "#ffd166"
RED = "#ff6b8b"

FONT_REG = Path("C:/Windows/Fonts/CascadiaMono.ttf")
FONT_BOLD = Path("C:/Windows/Fonts/CascadiaMono.ttf")
FONT_UI = Path("C:/Windows/Fonts/segoeui.ttf")
FONT_UI_BOLD = Path("C:/Windows/Fonts/seguisb.ttf")

mono = ImageFont.truetype(str(FONT_REG), 20)
mono_small = ImageFont.truetype(str(FONT_REG), 16)
mono_big = ImageFont.truetype(str(FONT_BOLD), 21)
ui = ImageFont.truetype(str(FONT_UI), 17)
ui_bold = ImageFont.truetype(str(FONT_UI_BOLD), 17)


def rr(draw: ImageDraw.ImageDraw, box, radius, fill, outline=None, width=1):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def base_frame() -> Image.Image:
    im = Image.new("RGB", (W, H), BG)
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((-260, 300, 600, 1010), fill=(65, 155, 255, 40))
    gd.ellipse((760, -420, 1480, 350), fill=(164, 119, 255, 34))
    glow = glow.filter(ImageFilter.GaussianBlur(90))
    im.paste(glow, (0, 0), glow)
    d = ImageDraw.Draw(im)
    rr(d, (31, 31, W - 31, H - 31), 26, PANEL, BORDER, 2)
    d.rounded_rectangle((31, 31, W - 31, 92), radius=26, fill=PANEL_2)
    d.rectangle((31, 69, W - 31, 92), fill=PANEL_2)
    d.line((31, 92, W - 31, 92), fill=BORDER, width=2)
    for x, color in [(62, RED), (87, YELLOW), (112, GREEN)]:
        d.ellipse((x - 7, 61 - 7, x + 7, 61 + 7), fill=color)
    d.text((W // 2, 61), "hmap · HarmonyMap CLI", anchor="mm", font=mono_small, fill=MUTED)
    return im


def text(d, xy, value, color=TEXT, font=mono):
    d.text(xy, value, font=font, fill=color)


COMMAND = 'hmap scan --plugins "BepInEx/plugins" --html report.html --json report.json'


def render(step: int, cursor: bool = False) -> Image.Image:
    im = base_frame()
    d = ImageDraw.Draw(im)
    x, y = 64, 122
    text(d, (x, y), "❯", BLUE, mono_big)
    typed = COMMAND[:step]
    text(d, (x + 31, y), typed, TEXT, mono)
    if cursor:
        cx = x + 31 + d.textlength(typed, font=mono)
        d.rectangle((int(cx) + 2, y + 3, int(cx) + 12, y + 25), fill=BLUE)
    return im


def final_frame(progress: float = 1.0, pulse: bool = False) -> Image.Image:
    im = base_frame()
    d = ImageDraw.Draw(im)
    x, y = 64, 122
    text(d, (x, y), "❯", BLUE, mono_big)
    text(d, (x + 31, y), COMMAND, TEXT, mono)
    text(d, (x, y + 48), "Scanning Harmony patches", MUTED, mono_small)
    bar_x, bar_y, bar_w = x + 235, y + 53, 390
    rr(d, (bar_x, bar_y, bar_x + bar_w, bar_y + 9), 5, "#172943")
    rr(d, (bar_x, bar_y, bar_x + int(bar_w * progress), bar_y + 9), 5, BLUE)
    if progress < 1:
        return im

    # Summary card
    sy = 220
    rr(d, (64, sy, 562, 516), 18, "#0b1728", BORDER, 1)
    text(d, (88, sy + 24), "SCAN SUMMARY", BLUE, ui_bold)
    d.line((88, sy + 58, 538, sy + 58), fill=BORDER)
    metrics = [
        ("Assemblies scanned", "2"),
        ("Assemblies with patches", "2"),
        ("Patch classes", "7"),
        ("Patch methods", "8"),
        ("Targets", "5"),
        ("Conflict groups", "2"),
        ("Diagnostics", "1"),
    ]
    for i, (label, value) in enumerate(metrics):
        yy = sy + 76 + i * 28
        text(d, (88, yy), label, MUTED, mono_small)
        d.text((522, yy), value, anchor="ra", font=mono_small, fill=TEXT)

    # Conflict card
    cx = 586
    rr(d, (cx, sy, 1136, 516), 18, "#0b1728", BORDER, 1)
    text(d, (cx + 24, sy + 24), "SHARED TARGETS", VIOLET, ui_bold)
    d.line((cx + 24, sy + 58, 1112, sy + 58), fill=BORDER)

    rows = [
        (YELLOW, "WARNING", "Game.Player.TakeDamage(System.Int32)", "3 patches"),
        (BLUE, "INFO", "Game.World.Save", "2 patches"),
    ]
    for i, (color, level, target, count) in enumerate(rows):
        yy = sy + 82 + i * 88
        fill = "#211d22" if i == 0 else "#101f31"
        rr(d, (cx + 22, yy, 1114, yy + 70), 13, fill, BORDER, 1)
        rr(d, (cx + 36, yy + 18, cx + 115, yy + 49), 15, "#31251e" if i == 0 else "#112c42", color, 1)
        d.text((cx + 75, yy + 33), level, anchor="mm", font=ImageFont.truetype(str(FONT_UI_BOLD), 12), fill=color)
        text(d, (cx + 132, yy + 14), target, TEXT, mono_small)
        text(d, (cx + 132, yy + 40), count, MUTED, mono_small)

    # Completion line
    bottom = 550
    rr(d, (64, bottom, 1136, 656), 18, "#0a1726", BORDER, 1)
    d.ellipse((88, bottom + 27, 104, bottom + 43), fill=GREEN)
    text(d, (119, bottom + 22), "Scan complete", GREEN, ui_bold)
    text(d, (119, bottom + 51), "HTML  report.html", MUTED, mono_small)
    text(d, (528, bottom + 51), "JSON  report.json", MUTED, mono_small)
    d.text((1110, bottom + 22), "exit code 0", anchor="ra", font=mono_small, fill=MUTED)

    if pulse:
        overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        od = ImageDraw.Draw(overlay)
        od.rounded_rectangle((580, 214, 1142, 522), radius=22, outline=(255, 209, 102, 105), width=4)
        im.paste(overlay, (0, 0), overlay)
    return im


def main():
    DOCS.mkdir(parents=True, exist_ok=True)
    frames: list[Image.Image] = []
    durations: list[int] = []

    # Short idle, then command typing in readable chunks.
    for on in (True, False, True):
        frames.append(render(0, on))
        durations.append(220)
    lengths = list(range(1, len(COMMAND) + 1, 2))
    if lengths[-1] != len(COMMAND):
        lengths.append(len(COMMAND))
    for n in lengths:
        frames.append(render(n, True))
        durations.append(45)
    frames.append(render(len(COMMAND), False)); durations.append(240)

    for p in (.08, .19, .33, .48, .65, .82, 1.0):
        frames.append(final_frame(p)); durations.append(120 if p < 1 else 240)
    frames.append(final_frame(1.0, True)); durations.append(430)
    frames.append(final_frame(1.0, False)); durations.append(2200)

    # Save static preview at full quality.
    static = final_frame(1.0, False)
    static.save(DOCS / "terminal-demo.png", optimize=True)

    # GIF at 900px wide for a reasonable repository size.
    gif_frames = [f.resize((900, 540), Image.Resampling.LANCZOS).convert("P", palette=Image.Palette.ADAPTIVE, colors=128) for f in frames]
    gif_frames[0].save(
        DOCS / "terminal-demo.gif",
        save_all=True,
        append_images=gif_frames[1:],
        duration=durations,
        loop=0,
        optimize=True,
        disposal=2,
    )
    print(f"wrote {DOCS / 'terminal-demo.png'} ({(DOCS / 'terminal-demo.png').stat().st_size:,} bytes)")
    print(f"wrote {DOCS / 'terminal-demo.gif'} ({(DOCS / 'terminal-demo.gif').stat().st_size:,} bytes, {len(frames)} frames)")


if __name__ == "__main__":
    main()
