# Blender script: builds the Slorg queen's circlet and renders the three RimWorld head-attachment views.
#
#   blender -b -P Art/QueenCirclet/circlet.py -- <output_dir> [resolution]
#
# Writes circlet_south.png, circlet_east.png and circlet_north.png at the given resolution (default 512).
# Art/QueenCirclet/make_sprites.py turns those into the 128px game textures.
#
# Layout: the head is an ellipsoid centred at the origin, facing -Y. The camera always looks from the
# front; the east and north views rotate the model instead. The head itself is a holdout, so whatever it
# hides is left transparent, and the game draws its own head underneath.

import math
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = args[0] if args else "/tmp"
RES = int(args[1]) if len(args) > 1 else 512

# Head proportions (half-widths). 128px of the game canvas = ORTHO units.
HEAD = Vector((0.50, 0.55, 0.60))
ORTHO = 2.286
CAMERA_Z = 0.10          # head sits a little below the canvas centre
CAMERA_TILT = 12.0       # degrees looking down, so the ring reads as a ring

BAND_Z = 0.27            # forehead height
BAND_FRONT_DIP = 0.035   # the band dips slightly at the front, like a worn circlet
BAND_CLEARANCE = 1.01   # how far the band stands off the head

# ---------------------------------------------------------------- scene

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 96
scene.cycles.use_denoising = False
scene.render.film_transparent = True
scene.render.resolution_x = RES
scene.render.resolution_y = RES
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.view_settings.view_transform = "Standard"

world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.32, 0.30, 0.36, 1.0)
bg.inputs[1].default_value = 0.6


def material(name, color, metallic=0.0, roughness=0.5, emission=None, strength=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission:
        bsdf.inputs["Emission Color"].default_value = (*emission, 1.0)
        bsdf.inputs["Emission Strength"].default_value = strength
    return mat


METAL = material("Metal", (0.62, 0.56, 0.72), metallic=0.85, roughness=0.3)
METAL_DARK = material("MetalDark", (0.22, 0.17, 0.30), metallic=0.7, roughness=0.4)
GEM = material("Gem", (0.03, 0.70, 0.12), roughness=0.15, emission=(0.05, 1.0, 0.15), strength=1.3)
INLAY = material("Inlay", (0.03, 0.6, 0.12), emission=(0.05, 0.9, 0.15), strength=1.1)


def holdout_material():
    mat = bpy.data.materials.new("Holdout")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    hold = nodes.new("ShaderNodeHoldout")
    mat.node_tree.links.new(hold.outputs[0], out.inputs[0])
    return mat


root = bpy.data.objects.new("Circlet", None)
scene.collection.objects.link(root)


def add_mesh(name, bm, mat):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        poly.use_smooth = True
    scene.collection.objects.link(obj)
    obj.parent = root
    return obj


# ---------------------------------------------------------------- geometry helpers

def head_radius_at(z):
    """Half-widths of the head's cross-section at height z."""
    k = max(0.0, 1.0 - (z / HEAD.z) ** 2) ** 0.5
    return HEAD.x * k, HEAD.y * k


def band_point(angle, lift=0.0, clearance=BAND_CLEARANCE):
    """A point on the band. angle 0 = front (-Y), increasing toward the head's left."""
    front = max(0.0, math.cos(angle))
    z = BAND_Z - BAND_FRONT_DIP * front ** 2 + lift
    rx, ry = head_radius_at(BAND_Z)
    return Vector((math.sin(angle) * rx * clearance, -math.cos(angle) * ry * clearance, z))


def outward(angle):
    rx, ry = head_radius_at(BAND_Z)
    # normal of the ellipse x = rx sin a, y = -ry cos a
    return Vector((math.sin(angle) / rx, -math.cos(angle) / ry, 0.0)).normalized()


def sweep(points, normals, width, thickness, closed=False):
    """Sweeps a flat rectangular ribbon along points. width runs along 'up', thickness along the normal."""
    bm = bmesh.new()
    rings = []
    n = len(points)
    for i, p in enumerate(points):
        a = points[(i - 1) % n] if (closed or i > 0) else points[i]
        b = points[(i + 1) % n] if (closed or i < n - 1) else points[i]
        tangent = (b - a).normalized()
        normal = normals[i]
        up = tangent.cross(normal).normalized()
        normal = up.cross(tangent).normalized()
        w = width[i] if isinstance(width, list) else width
        t = thickness[i] if isinstance(thickness, list) else thickness
        corners = [p + up * w / 2 + normal * t / 2, p - up * w / 2 + normal * t / 2,
                   p - up * w / 2 - normal * t / 2, p + up * w / 2 - normal * t / 2]
        rings.append([bm.verts.new(c) for c in corners])
    count = n if closed else n - 1
    for i in range(count):
        r1, r2 = rings[i], rings[(i + 1) % n]
        for j in range(4):
            bm.faces.new((r1[j], r1[(j + 1) % 4], r2[(j + 1) % 4], r2[j]))
    if not closed:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def subdivided(bm, levels=2):
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=levels, use_grid_fill=True, smooth=0.0)
    return bm


def gem(name, center, radius, stretch=(1.0, 1.0, 1.0), facing=None):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=radius)
    bmesh.ops.scale(bm, vec=Vector(stretch), verts=bm.verts)
    if facing is not None:
        rot = Vector((0, -1, 0)).rotation_difference(facing).to_matrix().to_4x4()
        bmesh.ops.transform(bm, matrix=rot, verts=bm.verts)
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return add_mesh(name, bm, GEM)


# ---------------------------------------------------------------- the circlet

STEPS = 160
angles = [2 * math.pi * i / STEPS for i in range(STEPS)]

# Main band: slim at the back, widening toward the front.
band_pts = [band_point(a) for a in angles]
band_nrm = [outward(a) for a in angles]
band_w = [0.040 + 0.030 * max(0.0, math.cos(a)) ** 2 for a in angles]
add_mesh("Band", sweep(band_pts, band_nrm, band_w, 0.022, closed=True), METAL)

# A fine green inlay line running along the band's face.
inlay_pts = [band_point(a, clearance=BAND_CLEARANCE + 0.012) for a in angles]
add_mesh("Inlay", sweep(inlay_pts, band_nrm, 0.010, 0.006, closed=True), INLAY)

# Thin upper and lower rims.
for name, lift in (("RimTop", 0.032), ("RimBottom", -0.032)):
    pts = [band_point(a, lift=lift * (0.6 + 0.9 * max(0.0, math.cos(a)) ** 2)) for a in angles]
    add_mesh(name, sweep(pts, band_nrm, 0.012, 0.026, closed=True), METAL_DARK)


def arch(name, center_angle, half_span, height, wire=0.022, lean=0.05):
    """A pointed filigree arch standing on the band, leaning slightly outward."""
    pts, nrm = [], []
    n = 40
    for i in range(n + 1):
        u = -1.0 + 2.0 * i / n                    # -1 .. 1 across the arch
        a = center_angle + u * half_span
        # Pointed (ogee-ish) profile: steep near the tip.
        h = height * (1.0 - abs(u)) ** 0.75
        base = band_point(a, lift=0.03)
        p = base + Vector((0, 0, h)) + outward(a) * (lean * h)
        pts.append(p)
        nrm.append(outward(a))
    return add_mesh(name, sweep(pts, nrm, wire, wire * 0.9), METAL)


def spire(name, angle, height, wire=0.024, lean=0.05):
    """A straight rising point from the band to an arch tip."""
    base = band_point(angle, lift=0.03)
    tip = base + Vector((0, 0, height)) + outward(angle) * (lean * height)
    pts = [base.lerp(tip, t / 12) for t in range(13)]
    widths = [wire * (1.0 - 0.55 * t / 12) for t in range(13)]
    return add_mesh(name, sweep(pts, [outward(angle)] * 13, widths, wire * 0.9), METAL), tip


# Tiara front: a tall central arch flanked by smaller ones, all on the front half.
TIP_GEM = 0.024
tiers = [  # (centre angle, half span, height)
    (0.00, 0.32, 0.36),
    (0.44, 0.24, 0.23),
    (-0.44, 0.24, 0.23),
    (0.82, 0.20, 0.13),
    (-0.82, 0.20, 0.13),
]
for i, (a, span, h) in enumerate(tiers):
    arch(f"Arch{i}", a, span, h)
    # inner arch for filigree depth
    arch(f"ArchInner{i}", a, span * 0.6, h * 0.6, wire=0.015)
    tip = band_point(a, lift=0.03) + Vector((0, 0, h)) + outward(a) * (0.05 * h)
    gem(f"TipGem{i}", tip + Vector((0, 0, TIP_GEM * 0.8)), TIP_GEM * (1.5 if i == 0 else 1.0), facing=outward(a))

# Central spire and the queen's gem: a teardrop set in the band at the brow.
spire("Spire", 0.0, 0.36)
gem("BrowGem", band_point(0.0, lift=0.045, clearance=BAND_CLEARANCE + 0.03), 0.045,
    stretch=(0.8, 0.55, 1.25), facing=outward(0.0))

# Small studs around the back half.
for k in range(10):
    a = math.pi * 0.55 + (math.pi * 0.9) * k / 9
    gem(f"Stud{k}", band_point(a, clearance=BAND_CLEARANCE + 0.02), 0.011, facing=outward(a))

# ---------------------------------------------------------------- head holdout

bpy.ops.mesh.primitive_uv_sphere_add(segments=64, ring_count=32, radius=1.0)
head = bpy.context.active_object
head.name = "HeadHoldout"
head.scale = HEAD
head.data.materials.append(holdout_material())
bpy.ops.object.shade_smooth()
head.parent = root

# ---------------------------------------------------------------- camera and lights

cam_data = bpy.data.cameras.new("Camera")
cam_data.type = "ORTHO"
cam_data.ortho_scale = ORTHO
cam = bpy.data.objects.new("Camera", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
tilt = math.radians(CAMERA_TILT)
dist = 10.0
cam.location = (0.0, -dist * math.cos(tilt), CAMERA_Z + dist * math.sin(tilt))
cam.rotation_euler = (math.radians(90.0) - tilt, 0.0, 0.0)
# keep the head's centre where the plain front camera would put it
cam.location.z -= 0.0


def light(name, kind, energy, location, rotation, size=1.0, color=(1, 1, 1)):
    data = bpy.data.lights.new(name, kind)
    data.energy = energy
    data.color = color
    if kind == "AREA":
        data.size = size
    obj = bpy.data.objects.new(name, data)
    obj.location = location
    obj.rotation_euler = [math.radians(v) for v in rotation]
    scene.collection.objects.link(obj)
    return obj


light("Key", "AREA", 400, (-2.5, -3.0, 3.5), (50, 0, -40), size=2.5)
light("Fill", "AREA", 150, (3.0, -2.5, 1.0), (75, 0, 50), size=3.0, color=(0.85, 0.8, 1.0))
light("Rim", "AREA", 250, (0.0, 3.0, 2.5), (-50, 0, 180), size=2.0, color=(0.7, 1.0, 0.8))

# ---------------------------------------------------------------- render the three facings

# South faces the camera; east turns the face to screen right; north shows the back.
for facing, degrees in (("south", 0.0), ("east", 90.0), ("north", 180.0)):
    root.rotation_euler = (0.0, 0.0, math.radians(degrees))
    scene.render.filepath = f"{OUT}/circlet_{facing}.png"
    bpy.ops.render.render(write_still=True)
    print("rendered", facing)
