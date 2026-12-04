"""Barudak Bogor - characters. Articulated stylized Indonesian figures, outfits by config.
Parts:
  torso (origin waist) >
    head (origin neck),
    arm_l (origin shoulder) > forearm_l (origin elbow),
    arm_r (origin shoulder) > forearm_r (origin elbow)
  leg_l (origin hip) > shin_l (origin knee)
  leg_r (origin hip) > shin_r (origin knee)
Facing -Y, so the character's LEFT limbs are on +X."""
import bmesh
from mathutils import Matrix, Vector
from common import asset

WAIST, NECK, SHOULDER, ELBOW, HIP, KNEE = 0.96, 1.46, 1.38, 1.12, 0.88, 0.46


def human(A, c):
    skin = c.get("skin", "skin")
    shirt, pants = c["shirt"], c["pants"]
    ex = set(c.get("extras", ()))
    chest = c.get("jacket", shirt)
    T = A.part("torso", pivot=(0, 0, WAIST))
    Hd = A.part("head", pivot=(0, 0, NECK), parent="torso")

    # ---- articulated legs (thigh + knee cap + shin + sculpted shoe)
    for tag, sx in (("l", 1), ("r", -1)):
        x = sx * 0.092
        Th = A.part("leg_" + tag, pivot=(x, 0, HIP))
        Sh = A.part("shin_" + tag, pivot=(x, 0, KNEE), parent="leg_" + tag)
        # Rounded hip cap + tapered thigh + knee cap
        Th.sphere(pants, (x, 0, HIP - 0.02), 0.072, segs=8, rings=4, scale=(0.95, 1.05, 0.85))
        Th.tbox(pants, (x, 0, 0.67), (0.125, 0.145, 0.42), top=(1.16, 1.12))
        shin_col = skin if "shorts" in ex else pants
        Th.sphere(shin_col, (x, -0.005, KNEE), 0.06, segs=8, rings=4, scale=(0.95, 1.05, 0.95))
        # Tapered calf/shin
        Sh.tbox(shin_col, (x, 0.004, 0.27), (0.098, 0.118, 0.38), top=(1.22, 1.16))
        if "shorts" in ex and c.get("socks"):
            Sh.box(c["socks"], (x, 0.002, 0.145), (0.104, 0.124, 0.13))
        # Sculpted shoe/sandal (bigger clown shoes for Badut!)
        shoe_col = c.get("shoes", "shoe")
        if "clown_shoes" in ex:
            Sh.tbox(shoe_col, (x, -0.07, 0.048), (0.145, 0.34, 0.095), top=(0.88, 0.72), shift=(0, 0.03))
            Sh.sphere("yellow", (x, -0.22, 0.055), 0.058, segs=8, rings=4, scale=(1.1, 1.0, 0.85))
        else:
            Sh.tbox(shoe_col, (x, -0.04, 0.042), (0.112, 0.245, 0.082), top=(0.88, 0.74), shift=(0, 0.025))
            Sh.box("black", (x, -0.04, 0.01), (0.114, 0.248, 0.022))

    # ---- torso (sculpted pelvis, waist taper, chest & rounded shoulders)
    T.tbox(pants, (0, 0, 0.91), (0.315, 0.19, 0.19), top=(0.96, 0.96))
    T.tbox(chest, (0, 0, 1.2), (0.305, 0.188, 0.44), top=(1.26, 1.08))
    # Rounded shoulder caps integrated into torso so arm swings never show cracks
    for sx in (-1, 1):
        T.sphere(c.get("sleeve_col", chest), (sx * 0.215, 0, SHOULDER), 0.068, segs=8, rings=5, scale=(1.0, 0.95, 0.95))
    T.cyl(skin, (0, 0, 1.445), 0.052, 0.09, segs=8)
    if "belt" in ex:
        T.box("black", (0, 0, 0.99), (0.32, 0.198, 0.036))
        T.box("chrome", (0, -0.102, 0.99), (0.05, 0.01, 0.038))
    if "collar" in ex:
        T.cyl(c.get("collar", "white"), (0, -0.01, 1.42), 0.088, 0.036, r2=0.075, segs=8)
    if "jacket" in c:                                    # open jacket shows the shirt + lapels
        T.box(shirt, (0, -0.096, 1.22), (0.078, 0.014, 0.4))
        for sx in (-1, 1):
            T.box(chest, (sx * 0.055, -0.099, 1.24), (0.03, 0.014, 0.36), rot=(0, sx * 4, 0))
    if "untucked" in ex:
        T.tbox(shirt, (0, 0, 0.9), (0.335, 0.205, 0.17), top=(0.96, 0.96))
    if "tunic" in ex:
        T.tbox(chest, (0, 0, 0.74), (0.37, 0.23, 0.5), top=(0.86, 0.86))
    if "sarong" in ex:
        T.tbox("sarong", (0, 0, 0.84), (0.35, 0.22, 0.34), top=(0.95, 0.95))
        T.box("cloth_yellow", (0, 0, 0.8), (0.355, 0.225, 0.04))
        T.box("sarong", (0.08, -0.115, 0.97), (0.12, 0.04, 0.08))
    if "tie" in ex:
        T.tbox(c.get("tie", "cloth_red"), (0, -0.102, 1.25), (0.05, 0.014, 0.3), top=(0.6, 1))
    if "vest" in ex:
        v = c.get("vest", "cloth_olive")
        for sx in (-1, 1):
            T.tbox(v, (sx * 0.105, -0.005, 1.2), (0.128, 0.208, 0.42), top=(1.25, 1.05), shift=(sx * 0.02, 0))
            T.box("cloth_khaki", (sx * 0.1, -0.112, 1.12), (0.08, 0.014, 0.07))
        T.box(v, (0, 0.06, 1.2), (0.3, 0.09, 0.42))
    if "apron" in ex:
        T.box(c.get("apron", "cloth_white"), (0, -0.102, 1.02), (0.26, 0.014, 0.5))
        T.box(c.get("apron", "cloth_white"), (0, 0, 1.0), (0.325, 0.205, 0.032))
    if "towel" in ex:
        T.box("towel", (0.13, 0, 1.432), (0.11, 0.23, 0.022))
        T.box("towel", (0.13, -0.112, 1.33), (0.11, 0.018, 0.2))
        T.box("towel", (0.13, 0.11, 1.36), (0.11, 0.018, 0.14))
    if "backpack" in ex:
        b = c.get("backpack", "cloth_teal")
        T.tbox(b, (0, 0.168, 1.2), (0.275, 0.135, 0.36), top=(0.85, 0.8))
        T.box("black", (0, 0.24, 1.13), (0.18, 0.024, 0.12))
        for sx in (-1, 1):
            T.box(b, (sx * 0.12, -0.102, 1.27), (0.036, 0.014, 0.3))
            T.box(b, (sx * 0.12, 0, 1.428), (0.036, 0.205, 0.014))
    if "bag" in ex:                                       # hip / sling bag
        T.box(c.get("bag", "cloth_brown"), (-0.195, -0.02, 0.92), (0.075, 0.175, 0.145))
        T.box(c.get("bag", "cloth_brown"), (0, -0.102, 1.2), (0.31, 0.014, 0.032), rot=(0, 38, 0))
    if "badge" in ex:
        T.box("gold", (0.1, -0.103, 1.3), (0.055, 0.014, 0.055))
    if "stripe" in ex:                                    # reflective / jacket stripes (Ojol / Polisi)
        T.box(c.get("stripe", "white"), (0, 0, 1.27), (0.365, 0.205, 0.038))
        T.box("chrome", (0, 0, 1.14), (0.34, 0.198, 0.024))
    if "sash" in ex:                                      # traffic police cross-belt, epaulettes & radio
        T.box("cloth_white", (0, -0.102, 1.2), (0.36, 0.014, 0.048), rot=(0, 40, 0))
        T.box("cloth_white", (0, 0, 0.99), (0.325, 0.205, 0.048))
        T.box("black", (-0.175, 0, 0.93), (0.055, 0.12, 0.16))             # holster
        T.box("black", (0.13, -0.105, 1.36), (0.045, 0.03, 0.075))         # shoulder radio
        for sx in (-1, 1):
            T.box("police_dark", (sx * 0.16, 0, 1.42), (0.08, 0.05, 0.016))
    if "guitar" in ex:                                    # busker's acoustic kentrung/gitar with sound hole & tuning pegs
        T.sphere("wood_light", (0.08, -0.155, 1.01), 0.14, segs=10, rings=5, scale=(1.15, 0.28, 0.95))
        T.sphere("wood_light", (0.0, -0.155, 1.07), 0.105, segs=8, rings=4, scale=(1.05, 0.28, 0.92))
        T.cyl("black", (0.05, -0.195, 1.04), 0.042, 0.012, axis="y", segs=10)
        T.box("wood_dark", (0.12, -0.195, 0.98), (0.07, 0.014, 0.025), rot=(0, 28, 0))
        T.limb("wood_dark", (-0.05, -0.155, 1.09), (-0.43, -0.155, 1.31), 0.024, 0.018, segs=5)
        T.box("wood_dark", (-0.46, -0.155, 1.33), (0.095, 0.032, 0.062), rot=(0, 28, 0))
        T.box("cloth_red", (0, -0.102, 1.22), (0.35, 0.014, 0.028), rot=(0, 30, 0))
    if "pikulan" in ex:                                   # bamboo carrying pole with laden Bogor baskets
        T.limb("bamboo_dry", (0.175, -0.88, 1.475), (0.175, 0.88, 1.475), 0.024, 0.02, segs=6)
        for sy, load in ((-1, "veg_green"), (1, "veg_orange")):
            for dx in (-0.11, 0.11):
                T.limb("thatch", (0.175, sy * 0.8, 1.465), (0.175 + dx, sy * 0.8, 0.82), 0.007, segs=4)
            T.cyl("bamboo_dry", (0.175, sy * 0.8, 0.7), 0.2, 0.25, r2=0.25, segs=10)
            T.dome(load, (0.175, sy * 0.8, 0.81), 0.21, segs=8, rings=4, scale=(1, 1, 0.55))
    if "chain" in ex:                                     # punk wallet chain & studded belt
        T.limb("chrome", (0.16, -0.09, 0.98), (0.21, 0.02, 0.79), 0.009, segs=4)
        T.limb("chrome", (0.21, 0.02, 0.79), (0.14, 0.1, 0.96), 0.009, segs=4)
        for x in (-0.11, -0.055, 0.0, 0.055, 0.11):
            T.box("chrome", (x, -0.102, 0.99), (0.022, 0.014, 0.022))
    if "ruffle" in ex:                                    # clown collar, colorful bow tie & pom-pom buttons
        T.cyl(c.get("ruffle", "cloth_white"), (0, 0, 1.43), 0.21, 0.055, r2=0.1, segs=12)
        T.box("cloth_red", (0, -0.112, 1.385), (0.14, 0.025, 0.055))
        T.sphere("yellow", (0, -0.125, 1.385), 0.024, segs=6, rings=3)
        for idx, z in enumerate((1.30, 1.18, 1.06)):
            T.sphere(("cloth_red", "blue", "yellow")[idx], (0, -0.108, z), 0.036, segs=6, rings=4)

    # ---- articulated arms (upper arm + elbow joint ball + forearm + sculpted hand)
    long = c.get("sleeve", "short") == "long"
    sleeve = c.get("sleeve_col", chest)
    for tag, sx in (("l", 1), ("r", -1)):
        sh_x = sx * 0.23
        x = sx * 0.245
        Up = A.part("arm_" + tag, pivot=(sh_x, 0, SHOULDER), parent="torso")
        Fo = A.part("forearm_" + tag, pivot=(x, 0, ELBOW), parent="arm_" + tag)
        Up.tbox(sleeve, (x, 0, 1.255), (0.092, 0.102, 0.27), top=(1.16, 1.08))
        elbow_col = sleeve if long else skin
        Up.sphere(elbow_col, (x, 0, ELBOW), 0.044, segs=8, rings=4)
        Fo.tbox(elbow_col, (x + sx * 0.004, 0, 0.975), (0.076, 0.084, 0.27), top=(1.14, 1.12))
        Fo.sphere(skin, (x + sx * 0.004, -0.006, 0.805), 0.046, segs=8, rings=4, scale=(0.82, 1.05, 1.25))

    # ---- sculpted head (face, nose, ears, brows, eyes & headwear)
    face_col = c.get("face", skin)
    Hd.sphere(face_col, (0, 0, 1.585), 0.116, segs=10, rings=6, scale=(0.93, 1.0, 1.08))
    Hd.sphere(face_col, (0, -0.108, 1.575), 0.018, segs=6, rings=4, scale=(0.8, 1.1, 1.0))  # nose
    for sx in (-1, 1):
        Hd.sphere(face_col, (sx * 0.108, 0.005, 1.585), 0.024, segs=6, rings=4, scale=(0.55, 0.85, 1.2))  # ears
        Hd.box("eye", (sx * 0.042, -0.105, 1.598), (0.024, 0.016, 0.024))
        Hd.box(c.get("hair", "hair"), (sx * 0.042, -0.107, 1.622), (0.032, 0.01, 0.008))  # eyebrow
    if "nose" in ex:                                      # clown red nose & cheerful smile
        Hd.sphere("red", (0, -0.128, 1.575), 0.034, segs=8, rings=4)
        Hd.box("red", (0, -0.11, 1.525), (0.078, 0.014, 0.022))
    else:
        Hd.box("skin_dark", (0, -0.105, 1.532), (0.042, 0.008, 0.009))
    gear = c.get("gear")
    gcol = c.get("gear_col", "cloth_navy")
    hair = c.get("hair", "hair")
    if gear == "mohawk":
        Hd.dome(hair, (0, 0.012, 1.6), 0.12, segs=10, rings=5, scale=(0.95, 1.0, 0.9))
        Hd.prism(gcol, [(-0.12, 1.68), (-0.075, 1.84), (-0.03, 1.73), (0.0, 1.88), (0.04, 1.74), (0.075, 1.84),
                        (0.12, 1.68), (0.13, 1.6), (-0.1, 1.66)], 0.034)
    elif gear == "wig":
        for x, z, r in ((-0.115, 1.63, 0.088), (0.115, 1.63, 0.088), (0, 1.715, 0.082), (-0.065, 1.69, 0.074), (0.065, 1.69, 0.074)):
            Hd.sphere(gcol, (x, 0.028, z), r, segs=8, rings=4)
        Hd.cyl(c.get("hat", "cloth_yellow"), (0, 0, 1.835), 0.062, 0.125, r2=0.046, segs=10)
        Hd.cyl(c.get("hat", "cloth_yellow"), (0, 0, 1.778), 0.105, 0.014, segs=10)
    elif gear != "hijab" and gear != "helmet":
        Hd.dome(hair, (0, 0.012, 1.612), 0.125, segs=10, rings=5, scale=(0.96, 1.0, 0.92))
        Hd.box(hair, (0, 0.065, 1.56), (0.205, 0.1, 0.13))
    if gear == "cap":
        Hd.dome(gcol, (0, 0.005, 1.63), 0.13, segs=10, rings=5, scale=(0.97, 1.02, 0.8))
        Hd.box(gcol, (0, -0.16, 1.64), (0.175, 0.125, 0.016), rot=(8, 0, 0))
    elif gear == "bucket":
        Hd.dome(gcol, (0, 0.005, 1.64), 0.126, segs=10, rings=5, scale=(1, 1, 0.75))
        Hd.cyl(gcol, (0, 0.005, 1.645), 0.215, 0.05, r2=0.12, segs=10)
    elif gear == "police_cap":
        Hd.cyl(gcol, (0, 0.005, 1.7), 0.126, 0.062, r2=0.145, segs=10)
        Hd.cyl("black", (0, 0.005, 1.675), 0.128, 0.026, segs=10)
        Hd.box("black", (0, -0.15, 1.665), (0.175, 0.105, 0.015), rot=(10, 0, 0))
        Hd.box("gold", (0, -0.13, 1.71), (0.044, 0.014, 0.044))
    elif gear == "peci":
        Hd.cyl(gcol, (0, 0.008, 1.715), 0.102, 0.1, segs=10, scale=(0.92, 1.1, 1))
    elif gear == "caping":
        Hd.cyl(gcol, (0, 0, 1.735), 0.28, 0.155, r2=0.012, segs=12, smooth=False)
    elif gear == "hijab":
        Hd.sphere(gcol, (0, 0.035, 1.592), 0.138, segs=10, rings=5, scale=(1, 1, 1.02))
        Hd.tbox(gcol, (0, 0.02, 1.44), (0.35, 0.25, 0.17), top=(0.55, 0.7))
    elif gear == "helmet":
        Hd.sphere(gcol, (0, 0.02, 1.605), 0.152, segs=10, rings=6, scale=(1, 1.05, 0.98))
        Hd.box("glass", (0, -0.122, 1.61), (0.205, 0.052, 0.088))
        Hd.box("black", (0, -0.1, 1.5), (0.03, 0.02, 0.1))

    # ---- scale to height
    s = c.get("height", 1.7) / 1.7
    hs = c.get("head_scale", 1.0)
    if hs != 1.0:
        bmesh.ops.transform(Hd.bm, verts=Hd.bm.verts, matrix=Matrix.Translation((0, 0, NECK)) @
                            Matrix.Scale(hs, 4) @ Matrix.Translation((0, 0, -NECK)))
    if s != 1.0:
        A.scale_all(s)


CAST = {
    # ---- players (fallback; game uses Rodin hero_*_rig.glb)
    "ujang": dict(shirt="cloth_yellow", pants="denim", shoes="sandal", gear="cap", gear_col="cloth_navy",
                  extras=("collar", "towel", "belt"), collar="cloth_navy"),
    "cecep": dict(shirt="cloth_lightblue", pants="cloth_brown", shoes="sandal", gear="bucket",
                  gear_col="cloth_khaki", extras=("vest", "bag"), vest="cloth_olive", skin="skin_dark"),
    "mumu": dict(shirt="cloth_purple", pants="cloth_navy", shoes="shoe_white", gear="hijab",
                 gear_col="cloth_pink", sleeve="long", extras=("tunic", "backpack"), backpack="cloth_teal",
                 skin="skin_light", height=1.6),
    "deden": dict(shirt="cloth_white", pants="cloth_grey", shoes="shoe_white", sleeve="short",
                  extras=("untucked", "badge", "collar"), height=1.66),
    "aceng": dict(shirt="cloth_white", jacket="cloth_brown", pants="cloth_black", shoes="sandal",
                  gear="peci", gear_col="cloth_black", sleeve="long", extras=("sarong",)),
    # ---- NPCs
    "npc_sopir": dict(shirt="cloth_blue", pants="cloth_black", shoes="sandal", gear="cap",
                      gear_col="cloth_red", extras=("collar", "bag"), bag="cloth_black", skin="skin_dark"),
    "npc_mahasiswa": dict(shirt="cloth_white", jacket="cloth_navy", pants="denim", shoes="shoe_white",
                          sleeve="long", extras=("backpack",), backpack="cloth_black", skin="skin_light"),
    "npc_pedagang": dict(shirt="cloth_orange", pants="cloth_brown", shoes="sandal", gear="caping",
                         gear_col="bamboo_dry", extras=("apron",), skin="skin_dark"),
    "npc_anak_sekolah": dict(shirt="cloth_white", pants="cloth_red", shoes="shoe", gear="cap",
                             gear_col="cloth_red", extras=("shorts", "tie", "backpack", "collar"),
                             socks="cloth_white", backpack="cloth_blue", height=1.35, head_scale=1.18),
    "npc_pegawai": dict(shirt="cloth_lightblue", pants="cloth_navy", shoes="shoe", sleeve="long",
                        extras=("tie", "belt", "collar"), tie="cloth_red"),
    "npc_ojol": dict(shirt="cloth_black", jacket="ojol_green", pants="denim", shoes="shoe",
                     gear="helmet", gear_col="ojol_green", sleeve="long", extras=("stripe",),
                     stripe="cloth_black"),
    # ---- street life
    "npc_pkl": dict(shirt="cloth_white", pants="cloth_brown", shoes="sandal", gear="caping",
                    gear_col="bamboo_dry", extras=("pikulan", "shorts", "towel"), skin="skin_dark"),
    "npc_polisi": dict(shirt="police_brown", pants="police_dark", shoes="shoe", gear="police_cap",
                       gear_col="police_dark", jacket="hivis", sleeve_col="police_brown",
                       extras=("sash", "badge", "collar"), collar="police_brown"),
    "npc_pns": dict(shirt="cloth_khaki", pants="cloth_khaki", shoes="shoe", gear="peci",
                    gear_col="cloth_black", extras=("belt", "badge", "collar", "bag"), collar="cloth_khaki",
                    bag="cloth_black"),
    "npc_badut": dict(shirt="cloth_yellow", pants="cloth_blue", shoes="red", gear="wig", gear_col="cloth_orange",
                      sleeve="long", sleeve_col="cloth_red", face="clown_white", hat="cloth_purple",
                      extras=("nose", "ruffle", "untucked", "clown_shoes"), pompom="cloth_red"),
    "npc_pengamen": dict(shirt="cloth_red", pants="denim", shoes="sandal", gear="bucket",
                         gear_col="cloth_black", extras=("guitar", "untucked"), skin="skin_dark"),
    "npc_anak_punk": dict(shirt="cloth_black", pants="cloth_black", shoes="shoe", gear="mohawk",
                          gear_col="punk_pink", extras=("vest", "chain"), vest="denim", height=1.64),
}


def _make(name, cfg):
    @asset(name, "character")
    def build(A):
        human(A, cfg)
    return build


for _n, _c in CAST.items():
    _make(_n, _c)
