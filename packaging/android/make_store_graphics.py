"""Makes the Android launcher icons and the Google Play graphics from the game's own art.

    python packaging/android/make_store_graphics.py

Writes
  src/BarudakBogor.Android/Resources/mipmap-*dpi/ic_launcher.png             framed icon (launchers before Android 8)
  src/BarudakBogor.Android/Resources/mipmap-*dpi/ic_launcher_round.png       round icon
  src/BarudakBogor.Android/Resources/mipmap-*dpi/ic_launcher_foreground.png  adaptive icon: the kujang
  src/BarudakBogor.Android/Resources/mipmap-*dpi/ic_launcher_background.png  adaptive icon: green and rain
  src/BarudakBogor.Android/Resources/mipmap-anydpi-v26/ic_launcher*.xml      adaptive icon definitions
  store/play/graphics/icon-512.png               Play listing icon: full bleed, Play rounds the corners itself
  store/play/graphics/feature-graphic-1024x500.png

Sources: assets/art/icon.png (the kujang in the rain), docs/marketing/art/key_art_landscape.png and
the game's fonts (Bungee, Barlow Condensed; SIL OFL). Needs Pillow 11 or later.
"""
import os
import random

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RES = os.path.join(ROOT, "src", "BarudakBogor.Android", "Resources")
PLAY = os.path.join(ROOT, "store", "play", "graphics")
FONTS = os.path.join(ROOT, "src", "BarudakBogor.Game", "Assets", "Fonts")

CREAM = (246, 236, 203)
KUJANG = (240, 182, 58)
ASPHALT = (18, 24, 28)
RAIN_GREEN = (17, 96, 49)       # the field of icon.png
RAIN_STREAK = (5, 46, 22)       # its rain

# Launcher density buckets and their scale against mdpi (48 dp icon, 108 dp adaptive layer).
DENSITIES = {"mdpi": 1.0, "hdpi": 1.5, "xhdpi": 2.0, "xxhdpi": 3.0, "xxxhdpi": 4.0}


def source_icon():
    return Image.open(os.path.join(ROOT, "assets", "art", "icon.png")).convert("RGBA")


def framed_with_clear_corners(icon):
    """The original framed icon with the white outside its rounded corners made transparent."""
    icon = icon.copy()
    w, h = icon.size
    # Flood the white in from each corner: whatever it reaches lies outside the green border.
    outside = icon.convert("RGB")
    for corner in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
        ImageDraw.floodfill(outside, corner, (255, 0, 255), thresh=90)
    mask = Image.new("L", (w, h), 255)
    mask.putdata([0 if p == (255, 0, 255) else 255 for p in outside.get_flattened_data()])
    # Eat the anti-aliased white edge too, then soften.
    icon.putalpha(mask.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(1.0)))
    return icon


def kujang_cutout(icon):
    """The gold kujang of icon.png with its dark outline, on transparency, cropped to its bounds."""
    rgb = icon.convert("RGB")
    gold = Image.new("L", rgb.size, 0)
    gold.putdata([255 if r > 150 and g > 105 and b < 120 and r > b + 90 else 0
                  for r, g, b in rgb.get_flattened_data()])
    # Close the engraving lines, fill what is enclosed, then take in the black outline around the gold.
    solid = gold.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9))
    holes = solid.copy()
    ImageDraw.floodfill(holes, (0, 0), 128)
    solid = holes.point(lambda v: 0 if v == 128 else 255)
    outlined = solid.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(1.5))
    cut = icon.copy()
    cut.putalpha(outlined)
    return cut.crop(outlined.getbbox())


def rain(side, seed=7):
    """A square of the icon's green with its rain drawn over it, at any size."""
    rnd = random.Random(seed)
    scale = 4                      # drawn large, then reduced, for smooth streaks
    big = side * scale
    field = Image.new("RGB", (big, big), RAIN_GREEN)
    draw = ImageDraw.Draw(field)
    unit = big / 1024              # streak sizes and spacing as in the 1024 px art
    for _ in range(300):
        x, y = rnd.uniform(-60 * unit, big), rnd.uniform(0, big + 80 * unit)
        length = rnd.uniform(45, 80) * unit
        dx, dy = 0.42 * length, -0.91 * length          # leaning like the art's rain
        width = max(1, round(rnd.uniform(3.0, 4.6) * unit))
        draw.line((x, y, x + dx, y + dy), fill=RAIN_STREAK, width=width)
    return field.resize((side, side), Image.LANCZOS).convert("RGBA")


def place_kujang(canvas, kujang, height_fraction):
    """Draws the kujang centred on `canvas`, `height_fraction` of its side tall."""
    h = round(canvas.height * height_fraction)
    w = round(kujang.width * h / kujang.height)
    sized = kujang.resize((w, h), Image.LANCZOS)
    canvas.alpha_composite(sized, ((canvas.width - w) // 2, (canvas.height - h) // 2))
    return canvas


def adaptive_foreground(kujang, side):
    """108 dp layer, transparent but for the kujang, kept inside the 66 dp every launcher mask shows."""
    return place_kujang(Image.new("RGBA", (side, side), (0, 0, 0, 0)), kujang, 62 / 108)


def round_icon(kujang, side):
    disc = place_kujang(rain(side), kujang, 0.8)
    mask = Image.new("L", (side * 4, side * 4), 0)
    ImageDraw.Draw(mask).ellipse((0, 0, side * 4 - 1, side * 4 - 1), fill=255)
    disc.putalpha(mask.resize((side, side), Image.LANCZOS))
    return disc


def write(image, *parts):
    path = os.path.join(*parts)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    image.save(path, optimize=True)
    return path


ADAPTIVE = """<?xml version="1.0" encoding="utf-8"?>
<!-- Made by packaging/android/make_store_graphics.py -->
<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">
  <background android:drawable="@mipmap/ic_launcher_background" />
  <foreground android:drawable="@mipmap/ic_launcher_foreground" />
</adaptive-icon>
"""


def launcher_icons(icon, kujang):
    framed = framed_with_clear_corners(icon)
    for bucket, scale in DENSITIES.items():
        folder = os.path.join(RES, "mipmap-" + bucket)
        write(framed.resize((round(48 * scale),) * 2, Image.LANCZOS), folder, "ic_launcher.png")
        write(round_icon(kujang, round(48 * scale)), folder, "ic_launcher_round.png")
        write(adaptive_foreground(kujang, round(108 * scale)), folder, "ic_launcher_foreground.png")
        write(rain(round(108 * scale)).convert("RGB"), folder, "ic_launcher_background.png")

    anydpi = os.path.join(RES, "mipmap-anydpi-v26")
    os.makedirs(anydpi, exist_ok=True)
    for name in ("ic_launcher.xml", "ic_launcher_round.xml"):
        with open(os.path.join(anydpi, name), "w", encoding="utf-8", newline="\n") as f:
            f.write(ADAPTIVE)


def play_icon(kujang):
    """512 x 512, full bleed: Play applies its own rounded mask, so no frame and no corners of our own."""
    return write(place_kujang(rain(512), kujang, 0.8).convert("RGB"), PLAY, "icon-512.png")


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)


def feature_graphic(icon):
    """1024 x 500: the key art, darkened along the bottom, with the icon and the title over it."""
    art = Image.open(os.path.join(ROOT, "docs", "marketing", "art", "key_art_landscape.png")).convert("RGB")
    art = art.resize((1024, round(art.height * 1024 / art.width)), Image.LANCZOS)
    top = round(art.height * 0.30)          # keep the tugu, the angkot and the rider in view
    canvas = art.crop((0, top, 1024, top + 500)).convert("RGBA")

    shade = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(shade)
    for y in range(500):
        t = max(0.0, (y - 250) / 250)
        draw.line((0, y, 1024, y), fill=ASPHALT + (int(225 * t ** 1.6),))
    canvas.alpha_composite(shade)

    badge = framed_with_clear_corners(icon).resize((112, 112), Image.LANCZOS)
    canvas.alpha_composite(badge, (36, 354))

    draw = ImageDraw.Draw(canvas)
    title = font("Bungee-Regular.ttf", 58)
    draw.text((166, 356), "BARUDAK", font=title, fill=(255, 255, 255))
    width = draw.textlength("BARUDAK ", font=title)
    draw.text((166 + width, 356), "BOGOR", font=title, fill=KUJANG)
    # The angkot livery stripe under the name.
    x = 168
    for length, colour in ((190, (31, 154, 69)), (36, CREAM), (18, (226, 60, 48))):
        draw.rectangle((x, 426, x + length, 434), fill=colour)
        x += length
    draw.text((168, 442), "Kota Hujan open world  ·  Hujanna asli, petualanganna teu aya tungtungna",
              font=font("BarlowCondensed-SemiBold.ttf", 25), fill=CREAM)
    return write(canvas.convert("RGB"), PLAY, "feature-graphic-1024x500.png")


def main():
    icon = source_icon()
    kujang = kujang_cutout(icon)
    launcher_icons(icon, kujang)
    stale = os.path.join(RES, "values", "ic_launcher_background.xml")
    if os.path.exists(stale):
        os.remove(stale)
    print("launcher icons ->", RES)
    print(play_icon(kujang))
    print(feature_graphic(icon))


if __name__ == "__main__":
    main()
