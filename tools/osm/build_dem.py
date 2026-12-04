"""Builds a real-world 40 km x 40 km Digital Elevation Model (DEM) for Barudak Bogor
from public-domain AWS Mapzen Terrarium elevation tiles (SRTM / NASADEM open data).

Output: src/BarudakBogor.Core/World/bogor_dem.bin
Format: little-endian header (uint16 grid_size, float32 half_size_m, float32 min_h, float32 max_h)
        followed by grid_size * grid_size uint16 heights normalized to [min_h, max_h].
Coordinates match build_streets.py: Tugu Kujang = (0, 0), +X east, +Z south.
"""
import io
import math
import os
import struct
import urllib.request
import zlib

LAT0, LON0 = -6.60142, 106.80506
HALF_SIZE = 20000.0
GRID = 257  # 256 cells -> ~156.25 m spacing across 40 km x 40 km (~132 KB)
ZOOM = 11   # ~76 m per pixel at equator -> covers 40 km in ~6x6 tiles

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT_PATH = os.path.join(ROOT, "src", "BarudakBogor.Core", "World", "bogor_dem.bin")


def decode_png_rgb(data):
    """Minimal PNG decoder supporting 8-bit RGB/RGBA (no Pillow required)."""
    try:
        from PIL import Image
        im = Image.open(io.BytesIO(data)).convert("RGB")
        return im.width, im.height, im.tobytes()
    except ImportError:
        pass

    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    pos = 8
    idat = bytearray()
    w = h = color_type = 0
    while pos < len(data):
        length = struct.unpack(">I", data[pos:pos + 4])[0]
        ctype = data[pos + 4:pos + 8]
        chunk = data[pos + 8:pos + 8 + length]
        pos += 12 + length
        if ctype == b"IHDR":
            w, h, bit_depth, color_type = struct.unpack(">IIBB", chunk[:10])
            assert bit_depth == 8 and color_type in (2, 6), f"Unsupported PNG {bit_depth}/{color_type}"
        elif ctype == b"IDAT":
            idat.extend(chunk)
        elif ctype == b"IEND":
            break
    raw = zlib.decompress(bytes(idat))
    bpp = 3 if color_type == 2 else 4
    stride = w * bpp
    out = bytearray(w * h * 3)
    prev = bytearray(stride)
    idx = 0
    for y in range(h):
        ftype = raw[idx]
        idx += 1
        row = bytearray(raw[idx:idx + stride])
        idx += stride
        if ftype == 1:
            for i in range(bpp, stride):
                row[i] = (row[i] + row[i - bpp]) & 0xFF
        elif ftype == 2:
            for i in range(stride):
                row[i] = (row[i] + prev[i]) & 0xFF
        elif ftype == 3:
            for i in range(stride):
                left = row[i - bpp] if i >= bpp else 0
                row[i] = (row[i] + ((left + prev[i]) >> 1)) & 0xFF
        elif ftype == 4:
            for i in range(stride):
                a = row[i - bpp] if i >= bpp else 0
                b = prev[i]
                c = prev[i - bpp] if i >= bpp else 0
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                pr = a if (pa <= pb and pa <= pc) else (b if pb <= pc else c)
                row[i] = (row[i] + pr) & 0xFF
        prev = row
        if bpp == 3:
            out[y * w * 3:(y + 1) * w * 3] = row
        else:
            for x in range(w):
                out[(y * w + x) * 3:(y * w + x) * 3 + 3] = row[x * 4:x * 4 + 3]
    return w, h, bytes(out)


def latlon_to_tile_px(lat, lon, z):
    n = 1 << z
    fx = (lon + 180.0) / 360.0 * n
    lat_r = math.radians(lat)
    fy = (1.0 - math.log(math.tan(lat_r) + 1.0 / math.cos(lat_r)) / math.pi) / 2.0 * n
    tx, ty = int(math.floor(fx)), int(math.floor(fy))
    px = (fx - tx) * 256.0
    py = (fy - ty) * 256.0
    return tx, ty, px, py


def world_to_latlon(x, z):
    lon = LON0 + x / 110582.0
    lat = LAT0 - z / 110574.0
    return lat, lon


tile_cache = {}


def get_tile(tx, ty):
    key = (tx, ty)
    if key in tile_cache:
        return tile_cache[key]
    url = f"https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{ZOOM}/{tx}/{ty}.png"
    req = urllib.request.Request(url, headers={"User-Agent": "BarudakBogor-DEM/1.0"})
    with urllib.request.urlopen(req, timeout=20) as r:
        data = r.read()
    w, h, rgb = decode_png_rgb(data)
    tile_cache[key] = (w, h, rgb)
    return w, h, rgb


def sample_terrarium(lat, lon):
    tx, ty, px, py = latlon_to_tile_px(lat, lon, ZOOM)
    w, h, rgb = get_tile(tx, ty)
    ix = min(w - 1, max(0, int(px)))
    iy = min(h - 1, max(0, int(py)))
    o = (iy * w + ix) * 3
    r, g, b = rgb[o], rgb[o + 1], rgb[o + 2]
    return (r * 256.0 + g + b / 256.0) - 32768.0


def main():
    # Determine required tiles first
    lat_n, lon_w = world_to_latlon(-HALF_SIZE, -HALF_SIZE)
    lat_s, lon_e = world_to_latlon(HALF_SIZE, HALF_SIZE)
    tx0, ty0, _, _ = latlon_to_tile_px(lat_n, lon_w, ZOOM)
    tx1, ty1, _, _ = latlon_to_tile_px(lat_s, lon_e, ZOOM)
    print(f"Downloading Terrarium z={ZOOM} tiles x={tx0}..{tx1}, y={ty0}..{ty1} ({(tx1 - tx0 + 1) * (ty1 - ty0 + 1)} tiles)...")
    for ty in range(ty0, ty1 + 1):
        for tx in range(tx0, tx1 + 1):
            get_tile(tx, ty)

    heights = [[0.0] * GRID for _ in range(GRID)]
    for j in range(GRID):
        wz = -HALF_SIZE + (j / (GRID - 1)) * (2.0 * HALF_SIZE)
        for i in range(GRID):
            wx = -HALF_SIZE + (i / (GRID - 1)) * (2.0 * HALF_SIZE)
            lat, lon = world_to_latlon(wx, wz)
            heights[j][i] = sample_terrarium(lat, lon)

    # One gentle 3x3 Gaussian pass so roads & rails never hit single-pixel SRTM spikes
    smooth = [[0.0] * GRID for _ in range(GRID)]
    for j in range(GRID):
        for i in range(GRID):
            acc = 0.0
            wsum = 0.0
            for dj in (-1, 0, 1):
                jj = min(GRID - 1, max(0, j + dj))
                for di in (-1, 0, 1):
                    ii = min(GRID - 1, max(0, i + di))
                    wt = 4.0 if (di == 0 and dj == 0) else (2.0 if (di == 0 or dj == 0) else 1.0)
                    acc += heights[jj][ii] * wt
                    wsum += wt
            smooth[j][i] = acc / wsum

    flat = [smooth[j][i] for j in range(GRID) for i in range(GRID)]
    min_h = min(flat)
    max_h = max(flat)
    span = max(1.0, max_h - min_h)

    def probe(label, wx, wz):
        u = (wx + HALF_SIZE) / (2.0 * HALF_SIZE) * (GRID - 1)
        v = (wz + HALF_SIZE) / (2.0 * HALF_SIZE) * (GRID - 1)
        i = min(GRID - 2, max(0, int(u)))
        j = min(GRID - 2, max(0, int(v)))
        fu, fv = u - i, v - j
        h0 = smooth[j][i] * (1 - fu) + smooth[j][i + 1] * fu
        h1 = smooth[j + 1][i] * (1 - fu) + smooth[j + 1][i + 1] * fu
        val = h0 * (1 - fv) + h1 * fv
        print(f"  {label:22s}: {val:7.1f} m")

    print(f"Real Bogor DEM range: {min_h:.1f} m .. {max_h:.1f} m")
    probe("Tugu Kujang", 0, 0)
    probe("Stasiun Bogor", -1579, -774)
    probe("Situ Gede", -6290, -5400)
    probe("Kampus IPB Dramaga", -8787, -4967)
    probe("Sirkuit Sentul", 5740, -7290)
    probe("Ciawi", 4970, 6100)
    probe("Puncak Pass (Cisarua)", 16050, 9080)
    probe("Gunung Salak Peak", -8500, 16000)

    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    with open(OUT_PATH, "wb") as f:
        f.write(struct.pack("<Hfff", GRID, HALF_SIZE, min_h, max_h))
        packed = [min(65535, max(0, int(round((val - min_h) / span * 65535.0)))) for val in flat]
        f.write(struct.pack(f"<{len(packed)}H", *packed))
    print(f"Wrote {OUT_PATH} ({os.path.getsize(OUT_PATH) // 1024} KB)")


if __name__ == "__main__":
    main()
