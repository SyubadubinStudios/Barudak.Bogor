"""Fetches real OpenStreetMap building footprints for Kota Bogor and its districts
(Pusat Kota, Suryakencana, Pasar Anyar, Empang, Dramaga/IPB, Sentul, Cisarua/Puncak)
and converts each polygon to a compact oriented bounding box for Barudak Bogor.

Data (c) OpenStreetMap contributors, ODbL.
Output: src/BarudakBogor.Core/World/bogor_buildings.txt
Line format: cx,cz,hw,hd,yaw,h,style
  style codes: R=Ruko, H=Rumah, K=Kios, O=Kantor, G=Kampung, C=Kampus, V=Villa, M=Mall, P=Pecinan, L=Kolonial
"""
import json
import math
import os
import urllib.parse
import urllib.request

LAT0, LON0 = -6.60142, 106.80506
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT_PATH = os.path.join(ROOT, "src", "BarudakBogor.Core", "World", "bogor_buildings.txt")

OVERPASS_URLS = [
    "https://overpass-api.de/api/interpreter",
    "https://overpass.kumi.systems/api/interpreter",
    "https://lz4.overpass-api.de/api/interpreter",
]

# Query boxes (south, west, north, east) covering Bogor's iconic core & districts
AREAS = [
    # Central Bogor: Tugu Kujang, Kebun Raya perimeter, Pajajaran, Otista, Suryakencana, Pasar Anyar, Stasiun, Empang, Sempur, Air Mancur
    ("central_bogor", -6.620, 106.782, -6.578, 106.822),
    # IPB Dramaga Campus & Dramaga town
    ("dramaga", -6.572, 106.715, -6.548, 106.742),
    # Sentul area
    ("sentul", -6.550, 106.845, -6.525, 106.872),
    # Cisarua / Puncak corridor
    ("puncak", -6.695, 106.935, -6.665, 106.968),
]


def xy(lat, lon):
    return ((lon - LON0) * 110582.0, -(lat - LAT0) * 110574.0)


def query_overpass(bbox):
    s, w, n, e = bbox
    ql = f"[out:json][timeout:45];(way[\"building\"]({s},{w},{n},{e}););out geom;"
    data = urllib.parse.urlencode({"data": ql}).encode("utf-8")
    last_err = None
    for url in OVERPASS_URLS:
        try:
            req = urllib.request.Request(url, data=data, headers={"User-Agent": "BarudakBogor-OSM/1.0"})
            with urllib.request.urlopen(req, timeout=55) as r:
                return json.loads(r.read().decode("utf-8")).get("elements", [])
        except Exception as ex:
            last_err = ex
            print(f"  mirror {url} failed: {ex}")
    raise RuntimeError(f"All Overpass mirrors failed: {last_err}")


def min_area_obb(pts):
    """Computes minimum-area oriented bounding box from polygon vertices (x, z)."""
    if len(pts) < 3:
        return None
    # Remove duplicate closing point
    if math.hypot(pts[0][0] - pts[-1][0], pts[0][1] - pts[-1][1]) < 0.05:
        pts = pts[:-1]
    if len(pts) < 3:
        return None

    best_area = float("inf")
    best = None
    n = len(pts)
    for i in range(n):
        x0, z0 = pts[i]
        x1, z1 = pts[(i + 1) % n]
        dx, dz = x1 - x0, z1 - z0
        L = math.hypot(dx, dz)
        if L < 0.2:
            continue
        ux, uz = dx / L, dz / L
        # AxisWidth = (cos(yaw), -sin(yaw)), AxisDepth = (sin(yaw), cos(yaw))
        # Using u as AxisWidth: vx, vz = (-uz, ux)
        vx, vz = -uz, ux
        min_u = min_v = float("inf")
        max_u = max_v = -float("inf")
        for px, pz in pts:
            pu = px * ux + pz * uz
            pv = px * vx + pz * vz
            if pu < min_u: min_u = pu
            if pu > max_u: max_u = pu
            if pv < min_v: min_v = pv
            if pv > max_v: max_v = pv
        w = max_u - min_u
        d = max_v - min_v
        area = w * d
        if area < best_area:
            best_area = area
            cu = 0.5 * (min_u + max_u)
            cv = 0.5 * (min_v + max_v)
            cx = cu * ux + cv * vx
            cz = cu * uz + cv * vz
            # Ensure width >= depth or consistent orientation; AxisWidth = (cos(yaw), -sin(yaw))
            yaw = math.atan2(-uz, ux)
            best = (cx, cz, w * 0.5, d * 0.5, yaw)
    return best


def classify(tags, cx, cz, hw, hd, area_name):
    b = tags.get("building", "yes").lower()
    am = tags.get("amenity", "").lower()
    sh = tags.get("shop", "").lower()
    levels = None
    for k in ("building:levels", "levels"):
        if k in tags:
            try:
                levels = float(str(tags[k]).split(";")[0].split("-")[0].strip())
                break
            except ValueError:
                pass
    height = None
    if "height" in tags:
        try:
            height = float(str(tags["height"]).replace("m", "").strip().split()[0])
        except ValueError:
            pass

    # Distinct Bogor neighborhoods!
    in_suryakencana = (-720 <= cx <= -40) and (150 <= cz <= 980)
    in_tamankencana = (-750 <= cx <= -50) and (-1650 <= cz <= -900)
    in_pasar = (-1650 <= cx <= -1150) and (-1350 <= cz <= -850)

    if b in ("retail", "mall", "supermarket", "department_store") or sh == "mall" or (hw * hd * 4 > 1400):
        style = "M"
        default_h = 12.0 if hw * hd * 4 < 2500 else 18.0
    elif b in ("office", "hotel", "hospital", "civic", "public", "government") or am in ("hospital", "bank", "townhall"):
        style = "O"
        default_h = 14.4
    elif b in ("university", "college", "school") or am in ("university", "college", "school") or area_name == "dramaga":
        if b in ("university", "college", "school") or am in ("university", "college", "school") or (hw * hd * 4 > 320):
            style = "C"
            default_h = 11.4
        else:
            style = "H"
            default_h = 3.6
    elif b in ("commercial", "shop") or sh:
        style = "P" if in_suryakencana else "R"
        default_h = 7.2
    elif area_name == "puncak":
        style = "V" if hw * hd * 4 > 90 else "H"
        default_h = 6.6 if style == "V" else 3.6
    elif in_suryakencana and hw * hd * 4 < 280:
        style = "P"
        default_h = 7.2
    elif in_tamankencana and hw * hd * 4 >= 85:
        style = "L"
        default_h = 4.2
    elif in_pasar:
        style = "K" if hw * hd * 4 < 45 else "R"
        default_h = 3.0 if style == "K" else 7.2
    elif hw * hd * 4 < 52:
        style = "G"
        default_h = 3.2
    elif hw * hd * 4 < 160:
        style = "H" if (int(abs(cx) + abs(cz)) % 3 != 0) else "R"
        default_h = 3.6 if style == "H" else 7.2
    else:
        style = "R" if hw * hd * 4 < 420 else "O"
        default_h = 7.2 if style == "R" else 14.4

    if height is not None and 2.5 <= height <= 55.0:
        final_h = height
    elif levels is not None and 1 <= levels <= 16:
        floor_h = 3.2 if style == "G" else (3.8 if style == "C" else 3.6)
        final_h = levels * floor_h
    else:
        final_h = default_h

    return style, max(3.0, min(42.0, final_h))


def main():
    seen = set()
    rows = []
    for name, s, w, n, e in AREAS:
        print(f"Querying Overpass for {name} ({s},{w},{n},{e})...")
        elems = query_overpass((s, w, n, e))
        kept = 0
        for el in elems:
            if el.get("type") != "way" or "geometry" not in el:
                continue
            eid = el["id"]
            if eid in seen:
                continue
            seen.add(eid)
            geom = el["geometry"]
            if len(geom) < 4:
                continue
            pts = [xy(g["lat"], g["lon"]) for g in geom]
            obb = min_area_obb(pts)
            if obb is None:
                continue
            cx, cz, hw, hd, yaw = obb
            # Filter tiny sheds (< 3m) and giant multi-block complexes (> 85m)
            if hw < 1.6 or hd < 1.6 or hw > 45.0 or hd > 45.0:
                continue
            tags = el.get("tags", {})
            style, h = classify(tags, cx, cz, hw, hd, name)
            rows.append((cx, cz, hw, hd, yaw, h, style))
            kept += 1
        print(f"  {name}: {len(elems)} raw ways -> {kept} kept")

    # Sort deterministically for clean diffs
    rows.sort(key=lambda r: (round(r[0], 1), round(r[1], 1)))
    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    with open(OUT_PATH, "w", encoding="utf-8", newline="\n") as f:
        for cx, cz, hw, hd, yaw, h, style in rows:
            f.write(f"{cx:.1f},{cz:.1f},{hw:.1f},{hd:.1f},{yaw:.3f},{h:.1f},{style}\n")
    print(f"Wrote {len(rows)} real OSM buildings to {OUT_PATH} ({os.path.getsize(OUT_PATH) // 1024} KB)")


if __name__ == "__main__":
    main()
