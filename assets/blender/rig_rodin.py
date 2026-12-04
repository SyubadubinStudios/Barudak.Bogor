"""Cuts Rodin (Hyper3D) characters into the named articulated parts the game animates.

    blender --background --python assets/blender/rig_rodin.py [-- name ...]

Crowd NPCs and mission givers animate via named child parts:
  - T-pose Rodin characters: root > torso > (head, arm_l > forearm_l, arm_r > forearm_r),
    leg_l > shin_l, leg_r > shin_r, with smooth joint-filling spheres at shoulders, elbows,
    knees and neck so bending never opens seams.
  - A-pose Rodin mission givers: root > torso > head, leg_l > shin_l, leg_r > shin_r,
    with neck and knee joint spheres so they turn, nod, breathe and walk cleanly.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "models_hd")
DST = os.path.join(ROOT, "models")

# output name -> (source file relative to models_hd, height in metres)
CHARACTERS = {
    "hero_ujang": ("chars/ujang.glb", 1.72),
    "hero_cecep": ("chars/cecep.glb", 1.68),
    "hero_mumu": ("chars/mumu.glb", 1.60),
    "hero_deden": ("chars/deden.glb", 1.68),
    "hero_aceng": ("chars/aceng.glb", 1.66),
    "npc_bapak": ("chars/npc_bapak.glb", 1.68),
    "npc_ibu": ("chars/npc_ibu.glb", 1.56),
    "npc_anak_sd": ("chars/npc_anak_sd.glb", 1.28),
    "npc_mang_udin": ("npc_mang_udin.glb", 1.68),
    "npc_haji_dadang": ("npc_haji_dadang.glb", 1.66),
    "npc_bu_euis": ("npc_bu_euis.glb", 1.56),
    "npc_guru_bp": ("npc_guru_bp.glb", 1.65),
    "npc_haji_dudung": ("npc_haji_dudung.glb", 1.64),
    "npc_abah_aceng": ("npc_abah_aceng.glb", 1.60),
    "npc_mang_jagung": ("npc_mang_jagung.glb", 1.67),
}

TRIANGLES = 3000
TEXTURE = 512


def load(path, height):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=path)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    world = obj.matrix_world.copy()
    obj.parent = None
    obj.matrix_world = world
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    if tris > TRIANGLES:
        mod = obj.modifiers.new("decimate", "DECIMATE")
        mod.ratio = TRIANGLES / tris
        bpy.ops.object.modifier_apply(modifier=mod.name)

    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    scale = height / (max(zs) - min(zs))
    # Centre on the body, not on the arm span or a backpack: use the feet.
    low = [v.co for v in obj.data.vertices if v.co.z < min(zs) + 0.12 * (max(zs) - min(zs))]
    cx = (min(v.x for v in low) + max(v.x for v in low)) / 2
    cy = (min(ys) + max(ys)) / 2
    for v in obj.data.vertices:
        v.co = Vector(((v.co.x - cx) * scale, (v.co.y - cy) * scale, (v.co.z - min(zs)) * scale))
    for p in obj.data.polygons:
        p.use_smooth = True
    obj.data.update()

    for mat in obj.data.materials:
        tree = mat.node_tree
        bsdf = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
        for socket in ("Normal", "Metallic", "Roughness"):
            for link in list(bsdf.inputs[socket].links):
                tree.links.remove(link)
        bsdf.inputs["Metallic"].default_value = 0.0
        bsdf.inputs["Roughness"].default_value = 0.78
        used = {l.from_node for l in bsdf.inputs["Base Color"].links}
        for node in list(tree.nodes):
            if node.type == "TEX_IMAGE":
                if node in used and node.image:
                    node.image.scale(TEXTURE, TEXTURE)
                else:
                    tree.nodes.remove(node)
    return obj, (max(xs) - min(xs)) * scale


def piece(source, name, planes):
    """A copy of the mesh keeping only what lies behind every plane (point, outward normal)."""
    obj = source.copy()
    obj.data = source.data.copy()
    obj.name = name
    bpy.context.scene.collection.objects.link(obj)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    for point, normal in planes:
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        result = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=point, plane_no=normal, clear_outer=True, clear_inner=False)
        edges = [e for e in result["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
        if edges:
            bmesh.ops.holes_fill(bm, edges=edges)
    bm.to_mesh(obj.data)
    bm.free()
    return obj


def joint_ball(target, body, centre, radius, sample):
    """Adds a smooth joint-filling sphere to target at centre, UV-matched to body near sample."""
    uv_layer = body.data.uv_layers.active
    nearest = min(body.data.vertices, key=lambda v: (v.co - sample).length_squared).index
    uv = next((uv_layer.data[i].uv.copy() for i, loop in enumerate(body.data.loops) if loop.vertex_index == nearest), None) if uv_layer else None
    bm = bmesh.new()
    bm.from_mesh(target.data)
    made = bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=radius)["verts"]
    for v in made:
        v.co += centre
    layer = bm.loops.layers.uv.active
    fresh = set(made)
    for face in bm.faces:
        if all(v in fresh for v in face.verts):
            face.smooth = True
            if layer is not None and uv is not None:
                for loop in face.loops:
                    loop[layer].uv = uv
    bm.to_mesh(target.data)
    bm.free()


def join(a, b):
    """Merges b into a."""
    bpy.ops.object.select_all(action="DESELECT")
    a.select_set(True)
    b.select_set(True)
    bpy.context.view_layer.objects.active = a
    bpy.ops.object.join()
    return a


def set_origin(obj, pivot):
    for v in obj.data.vertices:
        v.co -= pivot
    obj.data.update()
    obj.location = pivot


def detect_neck(body, h, min_z=0.81, max_z=0.89):
    best, neck = 1e9, 0.85 * h
    for i in range(14):
        z = (min_z + (max_z - min_z) * i / 13.0) * h
        xs = [v.co.x for v in body.data.vertices if abs(v.co.z - z) < 0.012 * h and abs(v.co.x) < 0.18 * h]
        if len(xs) > 3 and max(xs) - min(xs) < best:
            best, neck = max(xs) - min(xs), z
    return neck


def has_skirt(body, h, hip):
    """True when continuous cloth spans the midline in the mid-thigh zone (long tunic/dress/sarong)."""
    mid = [v.co for v in body.data.vertices if abs(v.co.x) < 0.022 * h and 0.25 * h < v.co.z < 0.36 * h]
    return len(mid) >= 14


def rig(name, source_file, height):
    body, span = load(os.path.join(SRC, source_file), height)
    h = height
    tpose = span > 0.8 * h
    skirt = has_skirt(body, h, 0.47 * h)
    hip = 0.44 * h if skirt else 0.47 * h
    knee = 0.25 * h
    X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))

    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    parts = []

    # Legs with articulated knees (leg_l > shin_l, leg_r > shin_r) for natural walking stride.
    legs = []
    for side, tag in ((1, "l"), (-1, "r")):
        hip_p = Vector((side * 0.055 * h, 0, hip))
        knee_p = Vector((side * 0.055 * h, 0, knee))
        thigh = piece(body, "leg_" + tag, [
            (Vector((0, 0, hip)), Z),
            (Vector((0, 0, knee)), -Z),
            (Vector((0, 0, 0)), -side * X),
        ])
        shin = piece(body, "shin_" + tag, [
            (Vector((0, 0, knee)), Z),
            (Vector((0, 0, 0)), -side * X),
        ])
        knee_verts = [v.co for v in body.data.vertices if side * v.co.x > 0.01 * h and abs(v.co.z - knee) < 0.025 * h]
        if knee_verts:
            kx = sum(v.x for v in knee_verts) / len(knee_verts)
            ky = sum(v.y for v in knee_verts) / len(knee_verts)
            wx = max(v.x for v in knee_verts) - min(v.x for v in knee_verts)
            wy = max(v.y for v in knee_verts) - min(v.y for v in knee_verts)
            kr = min(max(min(wx, wy) * 0.36, 0.024 * h), 0.04 * h)
            knee_p = Vector((kx, ky, knee))
            joint_ball(thigh, body, knee_p, kr, knee_p)
        set_origin(thigh, hip_p)
        set_origin(shin, knee_p)
        shin.parent = thigh
        shin.location = knee_p - hip_p
        thigh.parent = root
        legs.extend([thigh, shin])

    if tpose:
        neck = detect_neck(body, h)
        arm_verts = [v.co for v in body.data.vertices if abs(v.co.x) > 0.3 * h]
        arm_z = sum(v.z for v in arm_verts) / max(len(arm_verts), 1)
        arm_y = sum(v.y for v in arm_verts) / max(len(arm_verts), 1)
        neck = max(neck, arm_z + 0.045 * h)
        shoulder = 0.118 * h
        torso_edge = shoulder + 0.012 * h
        tip = max(abs(v.co.x) for v in body.data.vertices)
        elbow = shoulder + 0.45 * (tip - shoulder)
        joint = [v.co for v in body.data.vertices if shoulder < abs(v.co.x) < shoulder + 0.07 * h and v.co.z > 0.6 * h]
        if joint:
            sh_top = max(v.z for v in joint)
            sh_z = (sh_top + min(v.z for v in joint)) / 2
            sh_y = sum(v.y for v in joint) / len(joint)
        else:
            sh_top, sh_z, sh_y = arm_z + 0.04 * h, arm_z, arm_y
        hand_verts = [v.co for v in body.data.vertices if abs(v.co.x) > tip - 0.06 * h]
        hand_z = sum(v.z for v in hand_verts) / max(len(hand_verts), 1)
        elbow_z = sh_z + 0.45 * (hand_z - sh_z)
        cap = sh_top + 0.012 * h

        torso = piece(body, "torso", [(Vector((0, 0, hip)), -Z), (Vector((0, 0, neck)), Z),
                                      (Vector((torso_edge, 0, 0)), X), (Vector((-torso_edge, 0, 0)), -X)])
        if cap > neck + 0.005 * h:
            head = join(piece(body, "head", [(Vector((0, 0, cap)), -Z)]),
                        piece(body, "head_low", [(Vector((0, 0, neck)), -Z), (Vector((0, 0, cap)), Z),
                                                 (Vector((torso_edge, 0, 0)), X), (Vector((-torso_edge, 0, 0)), -X)]))
        else:
            head = piece(body, "head", [(Vector((0, 0, neck)), -Z)])

        neck_c = Vector((0, sh_y * 0.5, neck))
        joint_ball(torso, body, neck_c, 0.042 * h, neck_c)

        arms = []
        for side, tag in ((1, "l"), (-1, "r")):
            upper = piece(body, "arm_" + tag, [
                (Vector((side * (shoulder - 0.024 * h), 0, 0)), -side * X),
                (Vector((side * elbow, 0, 0)), side * X),
                (Vector((0, 0, hip)), -Z),
                (Vector((0, 0, max(cap, neck))), Z),
            ])
            forearm = piece(body, "forearm_" + tag, [
                (Vector((side * elbow, 0, 0)), -side * X),
                (Vector((0, 0, hip)), -Z),
                (Vector((0, 0, max(cap, neck))), Z),
            ])
            sh_pivot = Vector((side * shoulder, sh_y, sh_z))
            el_verts = [v.co for v in body.data.vertices if abs(v.co.x - side * elbow) < 0.025 * h and v.co.z > hip]
            if el_verts:
                ey = sum(v.y for v in el_verts) / len(el_verts)
                ez = sum(v.z for v in el_verts) / len(el_verts)
                el_pivot_t = Vector((side * elbow, ey, ez))
                ez_span = max(v.z for v in el_verts) - min(v.z for v in el_verts)
                ey_span = max(v.y for v in el_verts) - min(v.y for v in el_verts)
                el_r = min(max(min(ez_span, ey_span) * 0.36, 0.022 * h), 0.036 * h)
                joint_ball(upper, body, el_pivot_t, el_r, el_pivot_t)
            else:
                el_pivot_t = Vector((side * elbow, sh_y, elbow_z))

            turn = Matrix.Rotation(side * math.radians(66), 4, "Y")
            for part_obj in (upper, forearm):
                for v in part_obj.data.vertices:
                    v.co = sh_pivot + (turn @ (v.co - sh_pivot))
                part_obj.data.update()
            el_pivot = sh_pivot + (turn @ (el_pivot_t - sh_pivot))

            set_origin(upper, sh_pivot)
            set_origin(forearm, el_pivot)
            tucked = sh_pivot - Vector((side * 0.018 * h, 0, 0.01 * h))
            upper.location = tucked
            forearm.parent = upper
            forearm.location = el_pivot - sh_pivot
            arms.extend([upper, forearm])

            sleeve = [v.co for v in body.data.vertices if shoulder + 0.03 * h < side * v.co.x < shoulder + 0.08 * h and abs(v.co.z - sh_z) < 0.09 * h]
            if sleeve:
                thick = min(max(v.z for v in sleeve) - min(v.z for v in sleeve), max(v.y for v in sleeve) - min(v.y for v in sleeve))
                radius = min(max(0.5 * thick, 0.052 * h), 0.060 * h)
                top = max(sleeve, key=lambda v: v.z)
                centre = Vector((side * (shoulder - 0.012 * h), sh_y, max(sh_z, sh_top - radius)))
                joint_ball(torso, body, centre, radius, Vector(top))

        waist = Vector((0, 0, hip))
        set_origin(torso, waist)
        head_pivot = Vector((0, 0, neck))
        set_origin(head, head_pivot)
        head.parent = torso
        head.location = head_pivot - waist
        for upper in (arms[0], arms[2]):
            upper.parent = torso
            upper.location = upper.location - waist
        parts = [torso, head, *arms]
    else:
        # A-pose Rodin NPCs: cleanly slice neck/head so mission givers & townsfolk turn, nod, and breathe naturally!
        neck = detect_neck(body, h, min_z=0.77, max_z=0.87)
        torso = piece(body, "torso", [(Vector((0, 0, hip)), -Z), (Vector((0, 0, neck)), Z)])
        head = piece(body, "head", [(Vector((0, 0, neck)), -Z)])
        neck_verts = [v.co for v in body.data.vertices if abs(v.co.z - neck) < 0.02 * h and abs(v.co.x) < 0.14 * h]
        ny = sum(v.y for v in neck_verts) / len(neck_verts) if neck_verts else 0.0
        neck_p = Vector((0, ny, neck))
        joint_ball(torso, body, neck_p, 0.044 * h, neck_p)
        waist = Vector((0, 0, hip))
        set_origin(torso, waist)
        set_origin(head, neck_p)
        head.parent = torso
        head.location = neck_p - waist
        parts = [torso, head]

    torso.parent = root
    parts += legs
    bpy.data.objects.remove(body, do_unlink=True)

    bpy.ops.object.select_all(action="DESELECT")
    root.select_set(True)
    tris = 0
    for part in parts:
        part.select_set(True)
        tris += sum(len(p.vertices) - 2 for p in part.data.polygons)
    out = os.path.join(DST, name + ".glb")
    bpy.ops.export_scene.gltf(filepath=out, export_format="GLB", use_selection=True,
                              export_image_format="JPEG", export_jpeg_quality=84,
                              export_animations=False, export_yup=True)
    print(f"RESULT {name}: {'T-pose' if tpose else 'A-pose'}{'(skirt)' if skirt else ''}, {len(parts)} parts, {tris} tris, {os.path.getsize(out) // 1024} KB")


# rig_bones.py imports load() from this file, so the batch only runs when it is the script itself.
if __name__ == "__main__":
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else list(CHARACTERS)
    for character in wanted:
        source, metres = CHARACTERS.get(character, ("", 0))
        if source and os.path.exists(os.path.join(SRC, source)):
            rig(character, source, metres)

    # Preview sheet: every rigged character side by side, front view.
    if os.environ.get("RIG_PREVIEW"):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        x = 0.0
        for character in list(CHARACTERS):
            path = os.path.join(DST, character + ".glb")
            if os.path.exists(path):
                before = set(bpy.context.scene.objects)
                bpy.ops.import_scene.gltf(filepath=path)
                for o in set(bpy.context.scene.objects) - before:
                    if o.parent is None:
                        o.location.x = x
                x += 1.0
        scene = bpy.context.scene
        cam_data = bpy.data.cameras.new("cam")
        cam_data.type = "ORTHO"
        cam_data.ortho_scale = x + 0.2
        cam = bpy.data.objects.new("cam", cam_data)
        scene.collection.objects.link(cam)
        cam.location = ((x - 1.0) / 2, -10, 1.05)
        cam.rotation_euler = (math.radians(90), 0, 0)
        scene.camera = cam
        scene.render.engine = "BLENDER_WORKBENCH"
        scene.display.shading.light = "FLAT"
        scene.display.shading.color_type = "TEXTURE"
        scene.render.resolution_x = 4200
        scene.render.resolution_y = 700
        scene.render.filepath = os.environ["RIG_PREVIEW"]
        bpy.ops.render.render(write_still=True)
