"""Gives the T-pose Rodin characters a 17-bone anatomical skeleton, skirt-safe skin weights,
and natural biomechanical animation clips.

    blender --background --python assets/blender/rig_bones.py [-- name ...]

Writes assets/models/<name>_rig.glb: one skinned mesh, 17 bones (hips, spine, chest, neck, head,
shoulder_l/r, arm_l/r, forearm_l/r, leg_l/r, shin_l/r, foot_l/r) and ten smooth clips
(idle, walk, run, sit, jump, swim, tread, fish, badminton, sing).

The weights are painted by anatomical rule with automatic skirt/sarong detection (so Mumu's
tunic and Aceng's sarong drape smoothly instead of tearing between thighs) and split clavicle
lowering (so shoulders slope organically without armpit pinch).

Set RIG_PREVIEW to a PNG path to render the last character in a row of poses.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rig_rodin import CHARACTERS, DST, SRC, has_skirt, load  # noqa: E402

FPS = 30
# Split T-pose lowering across clavicle (14 deg) + shoulder joint (60 deg) for natural shoulder slope!
CLAVICLE_DROP = math.radians(14)
ARM_DROP = math.radians(60)


def clamp01(t):
    return max(0.0, min(1.0, t))


def ss(a, b, x):
    t = clamp01((x - a) / (b - a))
    return t * t * (3 - 2 * t)


SKIRT_CHARACTERS = {"hero_mumu", "hero_aceng", "npc_ibu"}


def measure(body, h, name=""):
    """Measures anatomical landmarks directly from the Rodin mesh."""
    verts = [v.co for v in body.data.vertices]
    best, neck = 1e9, 0.855 * h
    for i in range(14):
        z = (0.815 + 0.006 * i) * h
        xs = [v.x for v in verts if abs(v.z - z) < 0.012 * h and abs(v.x) < 0.2 * h]
        if len(xs) > 3 and max(xs) - min(xs) < best:
            best, neck = max(xs) - min(xs), z
    arm = [v for v in verts if abs(v.x) > 0.3 * h]
    arm_z = sum(v.z for v in arm) / len(arm)
    arm_y = sum(v.y for v in arm) / len(arm)
    neck = max(neck, arm_z + 0.045 * h)
    shoulder = 0.118 * h
    tip = max(abs(v.x) for v in verts)
    joint = [v for v in verts if shoulder < abs(v.x) < shoulder + 0.07 * h and v.z > 0.6 * h]
    sh_z = (max(v.z for v in joint) + min(v.z for v in joint)) / 2 if joint else arm_z
    hand = [v for v in verts if abs(v.x) > tip - 0.06 * h]
    hand_z = sum(v.z for v in hand) / len(hand)
    knee = 0.265 * h
    ankle = 0.068 * h
    shin = [v for v in verts if v.x > 0.01 * h and abs(v.z - knee) < 0.03 * h and v.z < 0.4 * h]
    leg_x = sum(v.x for v in shin) / len(shin) if shin else 0.052 * h
    leg_y = sum(v.y for v in shin) / len(shin) if shin else 0.0
    skirt = (name in SKIRT_CHARACTERS) or has_skirt(body, h, 0.47 * h)
    # Estimate skirt hem height if wearing a long tunic/dress/sarong
    skirt_low = 0.24 * h
    if skirt:
        mid_zs = [v.z for v in verts if abs(v.x) < 0.03 * h and 0.14 * h < v.z < 0.44 * h]
        if mid_zs:
            skirt_low = min(mid_zs)
    return {
        "hip": 0.47 * h, "knee": knee, "ankle": ankle, "neck": neck,
        "arm_z": arm_z, "arm_y": arm_y, "sh_z": sh_z, "hand_z": hand_z,
        "shoulder": shoulder, "elbow": shoulder + 0.45 * (tip - shoulder), "tip": tip,
        "leg_x": min(max(leg_x, 0.036 * h), 0.08 * h), "leg_y": leg_y,
        "skirt": skirt, "skirt_low": skirt_low,
    }


def build_armature(name, m, h):
    data = bpy.data.armatures.new(name + "_bones")
    rig = bpy.data.objects.new(name + "_rig", data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(label, head, tail, parent=None):
        b = data.edit_bones.new(label)
        b.head, b.tail, b.parent = Vector(head), Vector(tail), parent
        return b

    hip, knee, ankle, neck = m["hip"], m["knee"], m["ankle"], m["neck"]
    hips = bone("hips", (0, 0, hip), (0, 0, hip + 0.065 * h))
    spine = bone("spine", (0, 0, hip + 0.065 * h), (0, 0, 0.60 * h), hips)
    chest = bone("chest", (0, 0, 0.60 * h), (0, 0, neck - 0.028 * h), spine)
    neck_b = bone("neck", (0, 0, neck - 0.028 * h), (0, 0, neck + 0.022 * h), chest)
    bone("head", (0, 0, neck + 0.022 * h), (0, 0, h), neck_b)
    for side, tag in ((1, "l"), (-1, "r")):
        elbow_z = m["sh_z"] + 0.45 * (m["hand_z"] - m["sh_z"])
        clav = bone("shoulder_" + tag, (side * 0.035 * h, m["arm_y"], m["sh_z"]), (side * m["shoulder"], m["arm_y"], m["sh_z"]), chest)
        upper = bone("arm_" + tag, (side * m["shoulder"], m["arm_y"], m["sh_z"]), (side * m["elbow"], m["arm_y"], elbow_z), clav)
        bone("forearm_" + tag, (side * m["elbow"], m["arm_y"], elbow_z), (side * m["tip"], m["arm_y"], m["hand_z"]), upper)
        thigh = bone("leg_" + tag, (side * m["leg_x"], m["leg_y"], hip), (side * m["leg_x"], m["leg_y"], knee), hips)
        shin = bone("shin_" + tag, (side * m["leg_x"], m["leg_y"], knee), (side * m["leg_x"], m["leg_y"], ankle), thigh)
        bone("foot_" + tag, (side * m["leg_x"], m["leg_y"], ankle), (side * m["leg_x"], m["leg_y"] - 0.08 * h, 0.015 * h), shin)
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


def weights_of(co, m, h):
    x, z = co.x, co.z
    ax = abs(x)
    tag = "l" if x >= 0 else "r"
    out = {}

    # Clavicle + arm region (smooth ramp from upper chest through clavicle to upper arm and forearm).
    arm_band = ss(min(m["arm_z"], m["hand_z"]) - 0.14 * h, min(m["arm_z"], m["hand_z"]) - 0.04 * h, z)
    clav_reach = ss(0.045 * h, m["shoulder"] - 0.01 * h, ax) * arm_band
    arm_reach = ss(m["shoulder"] - 0.028 * h, m["shoulder"] + 0.036 * h, ax) * arm_band
    if clav_reach > 0:
        fore = ss(m["elbow"] - 0.035 * h, m["elbow"] + 0.035 * h, ax)
        clav_w = clav_reach * (1.0 - arm_reach)
        if clav_w > 0:
            out["shoulder_" + tag] = clav_w
        if arm_reach > 0:
            out["arm_" + tag] = arm_reach * (1.0 - fore)
            out["forearm_" + tag] = arm_reach * fore

    rest = clamp01(1.0 - clav_reach)
    if rest <= 0:
        return out

    # Legs, knees, ankles/feet, with automatic skirt/sarong drape blending so tunics never rip!
    leg = 1.0 - ss(m["hip"] - 0.065 * h, m["hip"] + 0.015 * h, z)
    if leg > 0:
        in_skirt = m["skirt"] and z >= m["skirt_low"] - 0.02 * h
        split_half = 0.075 * h if in_skirt else 0.018 * h
        left = ss(-split_half, split_half, x)
        # Skirt upper section stays partially anchored to hips for fluid fabric drape.
        skirt_anchor = 0.0
        if in_skirt:
            t_skirt = clamp01((z - m["skirt_low"]) / max(0.05 * h, m["hip"] - m["skirt_low"]))
            skirt_anchor = 0.12 + 0.34 * t_skirt
        leg_drive = leg * (1.0 - skirt_anchor)
        lower = 1.0 - ss(m["knee"] - 0.038 * h, m["knee"] + 0.038 * h, z)
        foot = 1.0 - ss(m["ankle"] - 0.025 * h, m["ankle"] + 0.025 * h, z)
        if skirt_anchor > 0:
            out["hips"] = out.get("hips", 0.0) + rest * leg * skirt_anchor
        for t, share in (("l", left), ("r", 1.0 - left)):
            w_leg = rest * leg_drive * share
            out["leg_" + t] = out.get("leg_" + t, 0.0) + w_leg * (1.0 - lower)
            out["shin_" + t] = out.get("shin_" + t, 0.0) + w_leg * lower * (1.0 - foot)
            out["foot_" + t] = out.get("foot_" + t, 0.0) + w_leg * lower * foot

    column = rest * (1.0 - leg)
    if column > 0:
        head = ss(m["neck"] + 0.005 * h, m["neck"] + 0.042 * h, z)
        neck_w = ss(m["neck"] - 0.045 * h, m["neck"] + 0.005 * h, z) * (1.0 - head)
        chest = ss(0.55 * h, 0.65 * h, z) * (1.0 - head - neck_w)
        spine = ss(m["hip"], m["hip"] + 0.085 * h, z) * (1.0 - head - neck_w - chest)
        hips_w = max(0.0, 1.0 - head - neck_w - chest - spine)
        out["head"] = out.get("head", 0.0) + column * head
        out["neck"] = out.get("neck", 0.0) + column * neck_w
        out["chest"] = out.get("chest", 0.0) + column * chest
        out["spine"] = out.get("spine", 0.0) + column * spine
        out["hips"] = out.get("hips", 0.0) + column * hips_w
    return out


def skin(body, rig, m, h):
    groups = {b.name: body.vertex_groups.new(name=b.name) for b in rig.data.bones}
    for v in body.data.vertices:
        w = weights_of(v.co, m, h)
        # glTF keeps up to four influences per vertex: keep the four strongest.
        top = sorted(w.items(), key=lambda kv: -kv[1])[:4]
        total = sum(value for _, value in top)
        if total <= 1e-6:
            groups["hips"].add([v.index], 1.0, "REPLACE")
            continue
        for label, value in top:
            if value / total > 0.004:
                groups[label].add([v.index], value / total, "REPLACE")
    body.parent = rig
    mod = body.modifiers.new("armature", "ARMATURE")
    mod.object = rig


class Animator:
    def __init__(self, rig, h):
        self.rig, self.h = rig, h
        self.rest = {b.name: b.matrix_local.to_3x3() for b in rig.data.bones}
        self.last = {}
        rig.animation_data_create()
        for pb in rig.pose.bones:
            pb.rotation_mode = "QUATERNION"

    def turn(self, bone, frame, rx=0.0, ry=0.0, rz=0.0):
        """Turns a bone about the character's own axes (X right-left, Y back, Z up), relative to its parent."""
        rest = self.rest[bone]
        world = Matrix.Rotation(rx, 3, "X") @ Matrix.Rotation(ry, 3, "Y") @ Matrix.Rotation(rz, 3, "Z")
        q = (rest.inverted() @ world @ rest).to_quaternion()
        if bone in self.last and q.dot(self.last[bone]) < 0:
            q.negate()
        self.last[bone] = q.copy()
        pb = self.rig.pose.bones[bone]
        pb.rotation_quaternion = q
        pb.keyframe_insert("rotation_quaternion", frame=frame)

    def move_hips(self, frame, dz=0.0, dx=0.0, dy=0.0):
        pb = self.rig.pose.bones["hips"]
        # hips points along +Z (local Y = world +Z, local X = world +X, local Z = world -Y).
        pb.location = Vector((dx, dz, -dy))
        pb.keyframe_insert("location", frame=frame)

    def clip(self, name, seconds, pose, steps):
        action = bpy.data.actions.new(name)
        self.rig.animation_data.action = action
        self.last = {}
        frames = round(seconds * FPS)
        for i in range(steps + 1):
            pose(self, round(i * frames / steps), i / steps)
        track = self.rig.animation_data.nla_tracks.new()
        track.name = name
        track.strips.new(name, 0, action)
        self.rig.animation_data.action = None
        for pb in self.rig.pose.bones:
            pb.rotation_quaternion = (1, 0, 0, 0)
            pb.location = (0, 0, 0)

    def arms(self, frame, swing_l, swing_r, bend_l, bend_r, spread_l=0.0, spread_r=None,
             shrug_l=0.0, shrug_r=0.0, clav_yaw_l=0.0, clav_yaw_r=0.0):
        if spread_r is None:
            spread_r = spread_l
        for side, tag, swing, bend, spread, shrug, cyaw in (
            (1, "l", swing_l, bend_l, spread_l, shrug_l, clav_yaw_l),
            (-1, "r", swing_r, bend_r, spread_r, shrug_r, clav_yaw_r),
        ):
            self.turn("shoulder_" + tag, frame, ry=side * (CLAVICLE_DROP - shrug), rz=cyaw)
            self.turn("arm_" + tag, frame, rx=swing, ry=side * (ARM_DROP - spread))
            self.turn("forearm_" + tag, frame, rz=-side * bend)

    def legs(self, frame, thigh_l, thigh_r, knee_l, knee_r, foot_l=0.0, foot_r=0.0, splay=0.0):
        self.turn("leg_l", frame, rx=thigh_l, ry=-splay)
        self.turn("leg_r", frame, rx=thigh_r, ry=splay)
        self.turn("shin_l", frame, rx=knee_l)
        self.turn("shin_r", frame, rx=knee_r)
        self.turn("foot_l", frame, rx=foot_l)
        self.turn("foot_r", frame, rx=foot_r)


def idle(a, frame, u):
    """Relaxed human standing idle: gentle contrapposto weight shift, rhythmic breathing,
    soft shoulder rise, micro-glances and natural elbow relaxation."""
    t = u * math.tau
    breath = math.sin(t * 2.0)
    shift = math.sin(t)
    glance = math.sin(t + 0.8) ** 3
    a.turn("hips", frame, rx=0.012, ry=0.022 * shift, rz=-0.025 * shift)
    a.turn("spine", frame, rx=0.014 * breath, ry=-0.015 * shift, rz=0.015 * shift)
    a.turn("chest", frame, rx=0.018 * breath - 0.01, ry=-0.01 * shift, rz=0.015 * shift)
    a.turn("neck", frame, rx=-0.01 * breath, rz=0.04 * glance)
    a.turn("head", frame, rx=-0.014 * breath + 0.015 * math.sin(t * 2.0 + 0.5), ry=0.015 * shift, rz=0.075 * glance)
    a.arms(frame,
           0.03 * breath + 0.03 * shift, 0.03 * breath - 0.03 * shift,
           0.22 + 0.03 * breath, 0.24 - 0.02 * breath,
           spread_l=0.03 + 0.02 * breath, spread_r=0.03 + 0.02 * breath,
           shrug_l=0.025 * breath, shrug_r=0.025 * breath)
    # Soft knee on the unloaded leg during weight shift
    a.legs(frame,
           -0.04 * max(0.0, shift), -0.04 * max(0.0, -shift),
           0.07 * max(0.0, shift) + 0.03, 0.07 * max(0.0, -shift) + 0.03,
           foot_l=-0.03 * max(0.0, shift), foot_r=-0.03 * max(0.0, -shift), splay=0.025)
    a.move_hips(frame, dz=-0.003 * a.h * abs(shift), dx=0.012 * a.h * shift)


def walk(a, frame, u):
    """Natural human walk cycle: heel strike -> weight acceptance dip -> mid-stance -> toe-off,
    with pelvic tilt, lateral weight transfer, spinal counter-rotation, clavicle drag and ankle roll."""
    t = u * math.tau
    s = math.sin(t)
    c = math.cos(t)

    # Left & right legs 180 deg out of phase
    def leg_cycle(phase):
        st = math.sin(phase)
        ct = math.cos(phase)
        # Forward reach peaks around phase=pi/2; hip extends smoothly behind
        thigh = -0.46 * st - 0.05
        # Swing-phase knee clearance + gentle stance-absorption cushion right after heel strike
        swing_knee = 0.88 * (max(0.0, ct) ** 1.45)
        cushion_knee = 0.14 * (max(0.0, math.sin(phase - 0.5)) ** 3)
        knee = swing_knee + cushion_knee + 0.06
        # Heel-strike dorsiflexion (-) -> flat stance -> toe-off push (+)
        foot = -0.22 * max(0.0, st) * max(0.0, -ct + 0.4) + 0.34 * max(0.0, -st) * max(0.0, ct + 0.5)
        return thigh, knee, foot

    tl, kl, fl = leg_cycle(t)
    tr, kr, fr = leg_cycle(t + math.pi)
    a.legs(frame, tl, tr, kl, kr, foot_l=fl, foot_r=fr, splay=0.018)

    # Arms swing naturally out of phase with legs; elbow flexes deeper on forward swing
    arm_l = 0.42 * s
    arm_r = -0.42 * s
    bend_l = 0.24 + 0.34 * max(0.0, -s)
    bend_r = 0.24 + 0.34 * max(0.0, s)
    a.arms(frame, arm_l, arm_r, bend_l, bend_r,
           spread_l=0.035, spread_r=0.035,
           shrug_l=-0.02 * s, shrug_r=0.02 * s,
           clav_yaw_l=-0.06 * s, clav_yaw_r=-0.06 * s)

    # Pelvis rotates & tilts toward stance leg; spine/chest counter-rotate smoothly
    a.turn("hips", frame, rx=0.04, ry=-0.045 * s, rz=0.095 * s)
    a.turn("spine", frame, rx=0.025, ry=0.025 * s, rz=-0.06 * s)
    a.turn("chest", frame, rx=0.02, ry=0.02 * s, rz=-0.075 * s)
    a.turn("neck", frame, rx=-0.025, rz=0.025 * s)
    a.turn("head", frame, rx=-0.025 + 0.015 * math.cos(2.0 * t), ry=-0.015 * s, rz=0.03 * s)
    # Double-frequency vertical bounce (highest at mid-stance, lowest at double support) + gentle lateral shift
    bob = -0.015 * a.h * (0.5 - 0.5 * math.cos(2.0 * t))
    sway = 0.013 * a.h * s
    a.move_hips(frame, dz=bob, dx=sway)


def run(a, frame, u):
    """Athletic running stride: forward lean, dynamic high knee drive, fast heel kick behind,
    explosive ankle push-off, compact pumping arms and true airborne float."""
    t = u * math.tau
    s = math.sin(t)

    def run_leg(phase):
        st = math.sin(phase)
        ct = math.cos(phase)
        thigh = -0.86 * st - 0.12
        # High folded knee on forward recovery + springy compression at landing
        knee = 1.62 * (max(0.0, ct) ** 1.25) + 0.22 * (max(0.0, math.sin(phase - 0.6)) ** 2) + 0.1
        foot = -0.18 * max(0.0, st) + 0.44 * max(0.0, -st)
        return thigh, knee, foot

    tl, kl, fl = run_leg(t)
    tr, kr, fr = run_leg(t + math.pi)
    a.legs(frame, tl, tr, kl, kr, foot_l=fl, foot_r=fr, splay=0.01)

    a.arms(frame,
           0.88 * s - 0.1, -0.88 * s - 0.1,
           1.28 + 0.34 * max(0.0, -s), 1.28 + 0.34 * max(0.0, s),
           spread_l=0.07, spread_r=0.07,
           shrug_l=-0.04 * s, shrug_r=0.04 * s,
           clav_yaw_l=-0.12 * s, clav_yaw_r=-0.12 * s)

    a.turn("hips", frame, rx=0.11, ry=-0.055 * s, rz=0.14 * s)
    a.turn("spine", frame, rx=0.08, ry=0.03 * s, rz=-0.09 * s)
    a.turn("chest", frame, rx=0.07, ry=0.025 * s, rz=-0.11 * s)
    a.turn("neck", frame, rx=-0.09, rz=0.03 * s)
    a.turn("head", frame, rx=-0.11 + 0.02 * math.cos(2.0 * t), rz=0.04 * s)
    bob = -0.032 * a.h * (0.5 - 0.5 * math.cos(2.0 * t))
    a.move_hips(frame, dz=bob, dx=0.01 * a.h * s)


def sit(a, frame, u):
    """Natural relaxed riding/seated posture with breathing, subtle handlebar balance & road gaze."""
    t = u * math.tau
    breath = math.sin(t)
    look = math.sin(t * 0.5 + 0.4) ** 3
    a.turn("hips", frame, rx=-0.08)
    a.turn("spine", frame, rx=0.06 + 0.012 * breath)
    a.turn("chest", frame, rx=0.05 + 0.015 * breath)
    a.turn("neck", frame, rx=-0.03, rz=0.03 * look)
    a.turn("head", frame, rx=-0.04 - 0.01 * breath, rz=0.06 * look)
    a.arms(frame,
           -0.88 + 0.025 * breath, -0.88 - 0.02 * breath,
           0.46 + 0.03 * breath, 0.46 + 0.03 * breath,
           spread_l=0.14, spread_r=0.14,
           shrug_l=0.02 * breath, shrug_r=0.02 * breath)
    a.legs(frame, -1.32, -1.32, 1.32, 1.32, foot_l=0.18, foot_r=0.18, splay=0.08)
    a.move_hips(frame, dz=0.004 * a.h * breath)


def jump(a, frame, u):
    """Scrubbed by vertical speed: 0 = explosive launch, 0.5 = asymmetric mid-air stride tuck,
    1 = extended landing preparation."""
    def key(off, top, land):
        return off + (top - off) * ss(0.0, 0.5, u) + (land - top) * ss(0.5, 1.0, u)

    thigh_l = key(0.22, -1.05, -0.45)
    thigh_r = key(0.14, -0.62, -0.32)
    knee_l = key(0.14, 1.55, 0.42)
    knee_r = key(0.20, 1.15, 0.52)
    foot_l = key(0.45, 0.18, -0.22)
    foot_r = key(0.42, 0.25, -0.18)
    a.legs(frame, thigh_l, thigh_r, knee_l, knee_r, foot_l=foot_l, foot_r=foot_r, splay=0.03)

    arm_l = key(-1.35, -2.15, -0.65)
    arm_r = key(-1.25, -1.85, -0.78)
    elbow = key(0.55, 0.65, 0.52)
    a.arms(frame, arm_l, arm_r, elbow, elbow + 0.1,
           spread_l=key(0.12, 0.45, 0.38), spread_r=key(0.12, 0.45, 0.38),
           shrug_l=key(0.08, 0.14, 0.04), shrug_r=key(0.08, 0.14, 0.04))
    a.turn("hips", frame, rx=key(0.12, -0.06, 0.16), rz=key(0.0, 0.12, 0.0))
    a.turn("spine", frame, rx=key(0.04, 0.09, 0.08), rz=key(0.0, -0.06, 0.0))
    a.turn("chest", frame, rx=key(0.0, 0.09, 0.08), rz=key(0.0, -0.08, 0.0))
    a.turn("neck", frame, rx=key(-0.1, -0.04, 0.05))
    a.turn("head", frame, rx=key(-0.14, -0.04, 0.08))
    a.move_hips(frame, dz=0.0)


def swim(a, frame, u):
    """Freestyle crawl: rhythmic body roll, high-elbow over-water recovery, deep catch pull,
    side breathing turn and pointed-toe flutter kick."""
    t = u * math.tau
    roll = math.sin(t)
    a.turn("hips", frame, rx=1.32, ry=0.14 * roll, rz=0.14 * roll)
    a.turn("spine", frame, rx=0.03, rz=-0.06 * roll)
    a.turn("chest", frame, rx=-0.05, rz=-0.16 * roll)
    breathe = max(0.0, math.sin(t - 0.3)) ** 2.2
    a.turn("neck", frame, rx=-0.38, rz=0.18 * breathe)
    a.turn("head", frame, rx=-0.48, rz=0.42 * breathe)
    for side, tag, phase in ((1, "l", 0.0), (-1, "r", math.pi)):
        over = max(0.0, math.sin(t + phase))
        reach = math.cos(t + phase)
        a.turn("shoulder_" + tag, frame, ry=side * (CLAVICLE_DROP - 0.12 * over), rz=-side * 0.15 * reach)
        a.turn("arm_" + tag, frame, rx=-1.65 - 1.28 * reach, ry=side * (ARM_DROP - 0.72 * over))
        a.turn("forearm_" + tag, frame, rz=-side * (0.28 + 0.85 * over))
    kick = 0.28 * math.sin(2.0 * t)
    a.legs(frame, kick, -kick,
           0.2 + 0.24 * max(0.0, -math.sin(2.0 * t)),
           0.2 + 0.24 * max(0.0, math.sin(2.0 * t)),
           foot_l=0.45 + 0.18 * math.sin(2.0 * t), foot_r=0.45 - 0.18 * math.sin(2.0 * t))
    a.move_hips(frame, dz=0.012 * a.h * math.sin(2.0 * t))


def tread(a, frame, u):
    """Natural upright water treading with figure-8 sculling forearms and cycling kicks."""
    t = u * math.tau
    s = math.sin(t)
    c = math.cos(t)
    a.turn("hips", frame, rx=0.12, ry=0.04 * s)
    a.turn("spine", frame, rx=0.02)
    a.turn("chest", frame, rx=-0.03)
    a.turn("neck", frame, rx=-0.05)
    a.turn("head", frame, rx=-0.08, rz=0.08 * math.sin(t * 0.5))
    a.arms(frame,
           -0.38 + 0.28 * c, -0.38 - 0.28 * c,
           0.62 + 0.24 * s, 0.62 - 0.24 * s,
           spread_l=0.78 + 0.22 * math.sin(2.0 * t), spread_r=0.78 + 0.22 * math.sin(2.0 * t))
    a.legs(frame, -0.52 - 0.32 * s, -0.52 + 0.32 * s,
           0.92 - 0.32 * s, 0.92 + 0.32 * s,
           foot_l=0.35 + 0.2 * c, foot_r=0.35 - 0.2 * c, splay=0.08)
    a.move_hips(frame, dz=0.015 * a.h * math.sin(2.0 * t))


def fish(a, frame, u):
    """Relaxed riverside angler: holding rod, gentle weight shift, watching the bobber,
    with occasional crisp rod-tip lift and reel hand crank."""
    t = u * math.tau
    twitch = max(0.0, math.sin(t)) ** 6
    sway = math.sin(t * 0.5)
    a.turn("hips", frame, rx=0.04, ry=0.025 * sway, rz=0.06)
    a.turn("spine", frame, rx=0.03 - 0.035 * twitch)
    a.turn("chest", frame, rx=0.02 - 0.045 * twitch, rz=-0.06)
    a.turn("neck", frame, rx=0.04, rz=0.04 * sway)
    a.turn("head", frame, rx=0.06 - 0.05 * twitch, rz=0.08 * sway)
    a.arms(frame,
           -0.66 - 0.24 * twitch, -0.82 - 0.28 * twitch + 0.06 * math.sin(2.0 * t),
           1.32 + 0.22 * twitch, 1.04 + 0.26 * twitch + 0.12 * math.cos(2.0 * t),
           spread_l=-0.06, spread_r=-0.04,
           shrug_l=0.04 * twitch, shrug_r=0.05 * twitch)
    a.legs(frame, -0.1, 0.08, 0.12, 0.08, foot_l=-0.04, foot_r=0.04, splay=0.06)
    a.move_hips(frame, dz=-0.005 * a.h, dx=0.01 * a.h * sway)


def badminton(a, frame, u):
    """Kinetic-chain smash: athletic ready bounce -> deep coil -> hips/chest/shoulder/arm/forearm whip -> follow-through."""
    t = u * math.tau
    coil = ss(0.15, 0.42, u) * (1.0 - ss(0.45, 0.62, u))
    hit = ss(0.44, 0.57, u) * (1.0 - ss(0.66, 0.96, u))
    bounce = 0.5 - 0.5 * math.cos(2.0 * t)
    a.turn("hips", frame, rx=0.14 + 0.1 * hit, rz=-0.26 * coil + 0.48 * hit)
    a.turn("spine", frame, rx=0.05 - 0.08 * coil + 0.08 * hit, rz=-0.16 * coil + 0.24 * hit)
    a.turn("chest", frame, rx=0.02 - 0.1 * coil + 0.12 * hit, rz=-0.18 * coil + 0.28 * hit)
    a.turn("neck", frame, rx=-0.12 + 0.08 * hit, rz=0.1 * coil - 0.12 * hit)
    a.turn("head", frame, rx=-0.16 + 0.12 * hit, rz=0.16 * coil - 0.22 * hit)
    # Left arm tracks the shuttlecock then drops for counter-balance
    a.turn("shoulder_l", frame, ry=CLAVICLE_DROP - 0.08 * coil)
    a.turn("arm_l", frame, rx=-1.15 * coil - 0.45 + 0.75 * hit, ry=ARM_DROP - 0.52)
    a.turn("forearm_l", frame, rz=-0.55)
    # Right arm coils high behind head then whips explosively across
    a.turn("shoulder_r", frame, ry=-(CLAVICLE_DROP - 0.16 * coil), rz=0.15 * hit)
    a.turn("arm_r", frame, rx=-2.78 - 0.15 * coil + 2.25 * hit, ry=-(ARM_DROP - 0.38 + 0.34 * hit))
    a.turn("forearm_r", frame, rz=1.62 - 1.38 * hit)
    a.legs(frame, -0.44 - 0.08 * bounce, -0.28 - 0.08 * bounce,
           0.76 + 0.15 * bounce, 0.6 + 0.15 * bounce,
           foot_l=-0.16, foot_r=0.12, splay=0.09)
    a.move_hips(frame, dz=-a.h * (0.036 + 0.014 * bounce))


def sing(a, frame, u):
    """Doel Sumbang / Pop Sunda karaoke performance: soulful groove, expressive storyteller hand,
    rhythmic mic beat, natural head bob & weight transfer."""
    t = u * math.tau
    s = math.sin(t)
    beat = math.sin(2.0 * t)
    a.turn("hips", frame, ry=0.045 * s, rz=0.11 * s)
    a.turn("spine", frame, rx=-0.02 + 0.02 * beat, ry=-0.025 * s, rz=-0.05 * s)
    a.turn("chest", frame, rx=-0.04 + 0.03 * beat, ry=-0.02 * s, rz=-0.06 * s)
    a.turn("neck", frame, rx=-0.06 + 0.04 * beat, rz=0.04 * s)
    a.turn("head", frame, rx=-0.1 + 0.07 * beat, ry=0.05 * s, rz=0.11 * s)
    # Right hand holds mic near mouth pulsing lightly to the beat
    a.turn("shoulder_r", frame, ry=-(CLAVICLE_DROP - 0.06))
    a.turn("arm_r", frame, rx=-1.05 + 0.06 * beat, ry=-(ARM_DROP - 0.14))
    a.turn("forearm_r", frame, rz=2.05 + 0.08 * beat)
    # Left hand gestures expressively with the Sunda melody
    a.turn("shoulder_l", frame, ry=CLAVICLE_DROP - 0.06 * max(0.0, s))
    a.turn("arm_l", frame, rx=-0.52 - 0.36 * max(0.0, s), ry=ARM_DROP - 0.42 - 0.32 * max(0.0, s))
    a.turn("forearm_l", frame, rz=-(0.52 + 0.34 * max(0.0, -s)))
    a.legs(frame, -0.06 - 0.06 * s, -0.06 + 0.06 * s,
           0.12 + 0.1 * max(0.0, s), 0.12 + 0.1 * max(0.0, -s),
           foot_l=-0.05 * max(0.0, s), foot_r=-0.05 * max(0.0, -s), splay=0.06)
    a.move_hips(frame, dz=-0.008 * a.h * (0.5 - 0.5 * math.cos(2.0 * t)), dx=0.018 * a.h * s)


def rig_character(name, source, height):
    body, span = load(os.path.join(SRC, source), height)
    if span <= 0.8 * height:
        print(f"SKIP {name}: not a T-pose")
        return None
    body.name = name
    bpy.context.scene.render.fps = FPS
    m = measure(body, height, name)
    rig = build_armature(name, m, height)
    skin(body, rig, m, height)

    a = Animator(rig, height)
    a.clip("idle", 4.0, idle, 24)
    a.clip("walk", 1.0, walk, 24)
    a.clip("run", 0.64, run, 24)
    a.clip("sit", 2.4, sit, 12)
    a.clip("jump", 1.0, jump, 16)
    a.clip("swim", 1.5, swim, 24)
    a.clip("tread", 2.0, tread, 20)
    a.clip("fish", 3.2, fish, 24)
    a.clip("badminton", 1.2, badminton, 24)
    a.clip("sing", 2.4, sing, 24)

    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    body.select_set(True)
    out = os.path.join(DST, name + "_rig.glb")
    bpy.ops.export_scene.gltf(filepath=out, export_format="GLB", use_selection=True,
                              export_image_format="JPEG", export_jpeg_quality=84,
                              export_animations=True, export_animation_mode="NLA_TRACKS",
                              export_skins=True, export_yup=True)
    tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
    print(f"RESULT {name}: {len(rig.data.bones)} bones{' (skirt)' if m['skirt'] else ''}, {tris} tris, {os.path.getsize(out) // 1024} KB")
    return rig, body


def preview(rig, body, path):
    """The character in a row of poses, seen from front-left."""
    scene = bpy.context.scene
    shots = [("idle", 0), ("walk", 7), ("walk", 15), ("run", 5), ("sit", 0), ("jump", 0), ("jump", 15), ("jump", 30),
             ("swim", 0), ("swim", 22), ("tread", 15), ("fish", 24), ("badminton", 14), ("badminton", 20), ("sing", 18)]
    actions = {t.name: t.strips[0].action for t in rig.animation_data.nla_tracks}
    for t in rig.animation_data.nla_tracks:
        t.mute = True
    for i, (clip, frame) in enumerate(shots):
        rig.animation_data.action = actions[clip]
        scene.frame_set(frame)
        bpy.context.view_layer.update()
        deps = bpy.context.evaluated_depsgraph_get()
        mesh = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
        copy = bpy.data.objects.new(f"shot{i}", mesh)
        copy.location = (i * 1.2, 0, 0)
        scene.collection.objects.link(copy)
    body.hide_render = True
    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = len(shots) * 1.2 + 0.4
    cam = bpy.data.objects.new("cam", cam_data)
    scene.collection.objects.link(cam)
    centre = Vector(((len(shots) - 1) * 0.6, 0, 0.9))
    cam.location = centre + Vector((6, -8, 1.5))
    cam.rotation_euler = (centre - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "FLAT"
    scene.display.shading.color_type = "TEXTURE"
    scene.render.resolution_x = 2600
    scene.render.resolution_y = 520
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else list(CHARACTERS)
    made = None
    for character in wanted:
        source_file, metres = CHARACTERS[character]
        if os.path.exists(os.path.join(SRC, source_file)):
            made = rig_character(character, source_file, metres) or made
    if made and os.environ.get("RIG_PREVIEW"):
        preview(*made, os.environ["RIG_PREVIEW"])
