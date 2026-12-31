"""Last Shift model kiti: Blender'da low-poly parça ekleme, paslı metal dokusu pişirme ve Unity'ye FBX verme.
Kullanım: blender -b --python Art/scripts/guard_robot.py
Eksenler: Z yukarı, modelin önü -Y (Unity'de +Z olur). Birim metre."""
import math, os, bpy, bmesh
from mathutils import Vector, Matrix

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Models")

# ad: (renk, metalik, pürüz, pas miktarı 0-1, ışıma)
MATS = {
    "paint":  ("5E8285", 0.75, 0.50, 0.42, 0),
    "steel":  ("8A8F92", 0.95, 0.38, 0.25, 0),
    "dark":   ("2B3136", 0.85, 0.55, 0.15, 0),
    "rust":   ("8C4A30", 0.55, 0.78, 0.60, 0),
    "yellow": ("D8A022", 0.45, 0.55, 0.38, 0),
    "red":    ("FF3A1C", 0.0, 0.30, 0.0, 1),
    "cyan":   ("45E6DC", 0.0, 0.30, 0.0, 1),
    "flesh":  ("E08A4C", 0.0, 0.34, 0.0, 0),
    "flesh2": ("C25F3C", 0.0, 0.40, 0.0, 0),
    "white":  ("F1EBD6", 0.0, 0.20, 0.0, 0),
    "black":  ("17110F", 0.0, 0.30, 0.0, 0),
    "mouth":  ("4A1218", 0.0, 0.35, 0.0, 0),
    "tongue": ("D4566A", 0.0, 0.28, 0.0, 0),
}
NAMES = list(MATS)


def rgb(hexa):
    c = [int(hexa[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c) + (1,)


def frame(p0, p1, up=(0, 0, 1)):
    """p0'dan p1'e bakan eksen takımı (yerel Z = yön)."""
    z = (Vector(p1) - Vector(p0)).normalized()
    x = Vector(up).cross(z)
    x = x.normalized() if x.length > 1e-4 else Vector((1, 0, 0))
    return Matrix((x, z.cross(x), z)).transposed()


class Model:
    def __init__(self, name):
        self.name, self.parts, self.bm = name, [], bmesh.new()
        self.layer = self.bm.faces.layers.int.new("part")
        self.current = 0

    def part(self, name, pivot):
        """Sonra eklenen parçalar bu ada ait olur; pivot Unity'de dönme noktasıdır."""
        self.parts.append((name, Vector(pivot)))
        self.current = len(self.parts) - 1

    def _add(self, bm, mat, smooth=False):
        me = bpy.data.meshes.new("t"); bm.to_mesh(me); bm.free()
        old = set(self.bm.faces); self.bm.from_mesh(me); bpy.data.meshes.remove(me)
        for f in self.bm.faces:
            if f not in old:
                f[self.layer], f.material_index, f.smooth = self.current, NAMES.index(mat), smooth

    def box(self, size, at, mat, rot=None, bevel=0.012, taper=1.0):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
        for v in bm.verts:
            k = taper if v.co.z > 0 else 1
            v.co = Vector((v.co.x * size[0] * k, v.co.y * size[1] * k, v.co.z * size[2]))
        if bevel:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect="EDGES")
        bm.transform(Matrix.Translation(at) @ (rot.to_4x4() if rot else Matrix()))
        self._add(bm, mat)

    def beam(self, p0, p1, w, d, mat, taper=1.0, bevel=0.012, up=(0, 0, 1)):
        p0, p1 = Vector(p0), Vector(p1)
        self.box((w, d, (p1 - p0).length), (p0 + p1) / 2, mat, frame(p0, p1, up), bevel, taper)

    def cyl(self, p0, p1, r0, r1, mat, sides=10, bevel=0.0):
        p0, p1 = Vector(p0), Vector(p1); bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=sides, radius1=r0, radius2=r1, depth=(p1 - p0).length)
        if bevel:
            caps = [e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) < 1e-5]
            bmesh.ops.bevel(bm, geom=caps, offset=bevel, segments=1, affect="EDGES")
        bm.transform(Matrix.Translation((p0 + p1) / 2) @ frame(p0, p1).to_4x4())
        self._add(bm, mat)

    def pipe(self, points, r, mat, sides=7):
        for a, b in zip(points, points[1:]):
            self.cyl(a, b, r, r, mat, sides)
        for p in points[1:-1]:
            self.ball(p, (r * 1.25,) * 3, mat, 1)

    def ball(self, at, radii, mat, detail=2, rot=None, smooth=False, shape=None):
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1)
        for v in bm.verts:
            if shape: v.co = shape(v.co)
            v.co = Vector((v.co.x * radii[0], v.co.y * radii[1], v.co.z * radii[2]))
        bm.transform(Matrix.Translation(at) @ (rot.to_4x4() if rot else Matrix()))
        self._add(bm, mat, smooth)

    def lathe(self, rings, mat, sides=14, wobble=None, smooth=False):
        """rings: (z, yarıçap, x kayması, y kayması). wobble(açı, i) yarıçap çarpanı."""
        bm = bmesh.new(); loops = []
        for i, (z, r, ox, oy) in enumerate(rings):
            loops.append([bm.verts.new((ox + math.cos(a) * r * (wobble(a, i) if wobble else 1),
                                        oy + math.sin(a) * r * (wobble(a, i) if wobble else 1), z))
                          for a in (2 * math.pi * k / sides for k in range(sides))])
        for a, b in zip(loops, loops[1:]):
            for k in range(sides):
                bm.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
        bm.faces.new(reversed(loops[0])); bm.faces.new(loops[-1])
        self._add(bm, mat, smooth)

    # ---- doku ve dışa aktarma ----

    def build(self, size=1024):
        me = bpy.data.meshes.new(self.name); self.bm.to_mesh(me)
        ob = bpy.data.objects.new(self.name, me); bpy.context.collection.objects.link(ob)
        bpy.context.view_layer.objects.active = ob; ob.select_set(True)
        for n in NAMES: me.materials.append(material(n))
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.003)
        bpy.ops.object.mode_set(mode="OBJECT")
        self.ob = ob
        self.maps = self.bake(size)
        print("TRIS", self.name, sum(len(p.vertices) - 2 for p in me.polygons))

    def bake(self, size):
        scene = bpy.context.scene; scene.render.engine = "CYCLES"; scene.cycles.samples = 12
        scene.render.bake.margin = 6
        maps = {}
        for ch in ("Color", "Metal", "Smooth", "Glow"):
            img = bpy.data.images.new(ch, size, size); img.colorspace_settings.name = "sRGB" if ch in ("Color", "Glow") else "Non-Color"
            for m in self.ob.data.materials:
                nt = m.node_tree; t = nt.nodes["Bake"]; t.image = img; nt.nodes.active = t
                nt.links.new(nt.nodes[ch].outputs[0], nt.nodes["Emit"].inputs[0])
            bpy.ops.object.bake(type="EMIT"); maps[ch] = img
        # Unity URP: metalik R kanalında, pürüzsüzlük alfa kanalında tek dokudur
        import numpy as np
        m, s = (np.array(maps[c].pixels[:]).reshape(-1, 4) for c in ("Metal", "Smooth"))
        m[:, 3] = s[:, 0]
        out = bpy.data.images.new("MetalSmooth", size, size, alpha=True); out.colorspace_settings.name = "Non-Color"
        out.alpha_mode = "CHANNEL_PACKED"; out.pixels = m.ravel().tolist()
        folder = os.path.join(OUT, self.name); os.makedirs(folder, exist_ok=True)
        for ch, img in (("Color", maps["Color"]), ("MetalSmooth", out), ("Glow", maps["Glow"])):
            img.filepath_raw = os.path.join(folder, f"{self.name}_{ch}.png"); img.file_format = "PNG"; img.save()
        return maps

    def export(self):
        """Tek ağı parçalara ayırır (her parça kendi pivotunda), FBX ve .blend yazar.
        Parçalar FBX'te düz listedir; hangisinin hangisine bağlı olduğu Unity'deki prefab'da kurulur."""
        mat = preview_material(self.maps); objs = []
        for i, (name, pivot) in enumerate(self.parts):
            bm = bmesh.new(); bm.from_mesh(self.ob.data); lay = bm.faces.layers.int["part"]
            bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[lay] != i], context="FACES")
            bm.transform(Matrix.Translation(-pivot))
            for f in bm.faces: f.material_index = 0
            me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat)
            o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); objs.append(o)
            o.location = pivot
        bpy.data.objects.remove(self.ob)
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs: o.select_set(True)
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, self.name, self.name + ".fbx"), use_selection=True,
                                 apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, bake_anim=False,
                                 mesh_smooth_type="FACE", path_mode="STRIP")
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Art", self.name + ".blend"))


def material(name):
    """Pişirme malzemesi: boya + pas lekesi + aşınmış kenar + yukarıda yosun + köşe gölgesi."""
    color, metal, rough, rust, glow = MATS[name]
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N, L = nt.nodes, nt.links
    def node(kind, **kw):
        n = N.new(kind)
        for k, v in kw.items(): setattr(n, k, v)
        return n
    def math_(op, a, b=0.0, c=0.0):
        n = node("ShaderNodeMath", operation=op, use_clamp=op != "SUBTRACT")
        for s, v in zip(n.inputs, (a, b, c)):
            if hasattr(v, "node"): L.new(v, s)
            else: s.default_value = v
        return n.outputs[0]
    def mix(f, a, b, blend="MIX"):
        n = node("ShaderNodeMixRGB", blend_type=blend)
        for s, v in zip(n.inputs, (f, a, b)):
            if hasattr(v, "node"): L.new(v, s)
            else: s.default_value = v
        return n.outputs[0]
    def noise(scale, detail=2.0):
        n = node("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale; n.inputs["Detail"].default_value = detail
        L.new(pos, n.inputs["Vector"]); return n.outputs[0]
    def step(v, edge, soft=0.02):
        return math_("DIVIDE", math_("SUBTRACT", v, edge - soft), 2 * soft)
    geo = node("ShaderNodeNewGeometry"); pos = node("ShaderNodeTexCoord").outputs["Object"]
    ao = node("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value = 0.12; ao.samples = 8
    shade = math_("ADD", math_("MULTIPLY", ao.outputs["AO"], 0.55), 0.45)

    base = mix(math_("MULTIPLY", step(noise(5), 0.52), 0.30 if not glow else 0), rgb(color), mix(1, rgb(color), (.55, .6, .65, 1), "MULTIPLY"))
    met, rgh = metal, rough
    if rust:
        r = step(noise(7, 4), 0.72 - rust * 0.40, 0.012)                        # keskin kenarlı pas lekesi
        tone = mix(step(noise(16, 3), 0.5), rgb("6E3524"), rgb("9C5230"))
        base = mix(r, base, tone)
        bev = node("ShaderNodeBevel", samples=6); bev.inputs["Radius"].default_value = 0.012
        dot = node("ShaderNodeVectorMath", operation="DOT_PRODUCT")
        L.new(bev.outputs[0], dot.inputs[0]); L.new(geo.outputs["Normal"], dot.inputs[1])
        edge = math_("MULTIPLY", step(math_("SUBTRACT", 1.0, dot.outputs["Value"]), 0.035, 0.02), step(noise(22), 0.42, 0.05))
        base = mix(edge, base, rgb("B9BEBB" if name != "rust" else "D98A55"))   # boyası dökülmüş kenar
        up = node("ShaderNodeSeparateXYZ"); L.new(geo.outputs["Normal"], up.inputs[0])
        moss = math_("MULTIPLY", step(up.outputs["Z"], 0.6, 0.1), step(noise(9, 3), 0.63, 0.01))
        base = mix(moss, base, rgb("3E8F62"))
        met = math_("MULTIPLY", math_("SUBTRACT", metal, math_("MULTIPLY", r, metal * 0.75)), math_("SUBTRACT", 1.0, moss))
        rgh = math_("ADD", math_("ADD", rough, math_("MULTIPLY", r, 0.3)), math_("MULTIPLY", moss, 0.3))
    if not glow: base = mix(1, base, node_rgb(node, L, shade), "MULTIPLY")
    def out(label, v):
        n = node("ShaderNodeMixRGB", name=label); n.inputs[0].default_value = 0
        if hasattr(v, "node"): L.new(v, n.inputs[1])
        else: n.inputs[1].default_value = v if isinstance(v, tuple) else (v, v, v, 1)
    out("Color", base); out("Metal", met)
    out("Smooth", math_("SUBTRACT", 1.0, rgh)); out("Glow", rgb(color) if glow else (0, 0, 0, 1))
    node("ShaderNodeTexImage", name="Bake"); node("ShaderNodeEmission", name="Emit"); node("ShaderNodeOutputMaterial", name="Out")
    L.new(N["Emit"].outputs[0], N["Out"].inputs[0])
    return m


def node_rgb(node, L, value):
    n = node("ShaderNodeCombineColor")
    for i in range(3): L.new(value, n.inputs[i])
    return n.outputs[0]


def preview_material(maps):
    m = bpy.data.materials.new("Preview"); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links
    b = next(n for n in N if n.type == "BSDF_PRINCIPLED")
    def tex(ch):
        t = N.new("ShaderNodeTexImage"); t.image = maps[ch]; return t.outputs[0]
    L.new(tex("Color"), b.inputs["Base Color"]); L.new(tex("Metal"), b.inputs["Metallic"])
    inv = N.new("ShaderNodeInvert"); L.new(tex("Smooth"), inv.inputs[1]); L.new(inv.outputs[0], b.inputs["Roughness"])
    L.new(tex("Glow"), b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 4
    return m


def preview(path, target, dist, views):
    """Kontrol için birkaç açıdan görüntü: views = (yön açısı, yükseklik açısı)."""
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = 24; s.cycles.use_denoising = True
    s.render.resolution_x = s.render.resolution_y = 640; s.view_settings.view_transform = "Standard"
    s.world = s.world or bpy.data.worlds.new("w"); s.world.use_nodes = True
    s.world.node_tree.nodes["Background"].inputs[0].default_value = (0.16, 0.2, 0.24, 1); s.world.node_tree.nodes["Background"].inputs[1].default_value = 1.6
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 4; sun.rotation_euler = (0.7, 0.3, 0.6); bpy.context.collection.objects.link(sun)
    bpy.ops.mesh.primitive_plane_add(size=8); g = bpy.context.object
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.collection.objects.link(cam); s.camera = cam
    for i, (az, el) in enumerate(views):
        a, e = math.radians(az - 90), math.radians(el)
        cam.location = Vector(target) + dist * Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)))
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
        s.render.filepath = f"{path}_{i}.png"; bpy.ops.render.render(write_still=True)


def start():
    bpy.ops.wm.read_factory_settings(use_empty=True)
