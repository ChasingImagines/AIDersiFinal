"""Last Shift model kiti: Blender'da low-poly parça ekleme, paslı metal dokusu pişirme ve Unity'ye FBX verme.
Kullanım: blender -b --python Art/scripts/guard_robot.py
Eksenler: Z yukarı, modelin önü -Y (Unity'de +Z olur). Birim metre."""
import math, os, bpy, bmesh
from mathutils import Vector, Matrix

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Models")

# ad: (renk, metalik, pürüz, pas miktarı 0-1, ışıma)
MATS = {
    "paint":  ("4F8488", 0.55, 0.50, 0.30, 0),
    "steel":  ("8E979C", 0.80, 0.38, 0.0, 0),
    "dark":   ("2A3138", 0.60, 0.55, 0.0, 0),
    "rust":   ("B0593A", 0.40, 0.62, 0.0, 0),
    "yellow": ("DDA52A", 0.35, 0.50, 0.12, 0),
    "red":    ("FF3A1C", 0.0, 0.30, 0.0, 1),
    "lamp":   ("FFFFFF", 0.0, 0.30, 0.0, 0),      # rengi oyunda kod verir (Lamp.mat)
    "purple": ("9A4DF0", 0.0, 0.20, 0.0, 0.35),
    "amber":  ("FFB347", 0.0, 0.30, 0.0, 1),
    "liquid": ("1C8F8C", 0.0, 0.10, 0.0, 0.45),
    "wing":   ("BFF5E8", 0.0, 0.15, 0.0, 0.25),
    "cable":  ("1D2227", 0.0, 0.55, 0.0, 0),
    "slime":  ("3F9A45", 0.0, 0.12, 0.0, 0.10),
    "slime2": ("6CC24A", 0.0, 0.10, 0.0, 0.15),
    "screen": ("0E3B42", 0.1, 0.20, 0.0, 0.50),
    "copper": ("BF7044", 0.70, 0.42, 0.0, 0),
    "wall":   ("49666E", 0.45, 0.58, 0.18, 0),
    "ground": ("525D66", 0.50, 0.55, 0.0, 0),
    "floor2": ("4A545B", 0.45, 0.60, 0.0, 0),
    "leaf":   ("42B086", 0.0, 0.65, 0.0, 0),
    "leaf2":  ("2B8068", 0.0, 0.70, 0.0, 0),
    "suit":   ("2F6DB8", 0.0, 0.75, 0.0, 0),
    "suit2":  ("244B80", 0.0, 0.80, 0.0, 0),
    "vest":   ("F07F22", 0.0, 0.65, 0.0, 0),
    "helmet": ("F2B705", 0.0, 0.45, 0.0, 0),
    "boot":   ("26292E", 0.0, 0.70, 0.0, 0),
    "hood":   ("4B3270", 0.0, 0.85, 0.0, 0),
    "hood2":  ("2C2142", 0.0, 0.85, 0.0, 0),
    "skin":   ("D9A07A", 0.0, 0.60, 0.0, 0),
    "cyan":   ("45E6DC", 0.0, 0.30, 0.0, 1),
    "flesh":  ("E08A4C", 0.0, 0.34, 0.0, 0),
    "flesh2": ("C25F3C", 0.0, 0.40, 0.0, 0),
    "white":  ("F1EBD6", 0.0, 0.20, 0.0, 0),
    "black":  ("17110F", 0.0, 0.30, 0.0, 0),
    "mouth":  ("4A1218", 0.0, 0.35, 0.0, 0),
    "tongue": ("D4566A", 0.0, 0.28, 0.0, 0),
}
NAMES = list(MATS)
PLATE = 7.0          # zemindeki büyük plakanın kenarı (m)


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
    def __init__(self, name, grain=1.0):
        """grain: leke sıklığı; büyük parçalarda küçültülür ki lekeler benek gibi durmasın."""
        self.grain = grain; self.name, self.parts, self.bm = name, [], bmesh.new()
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

    def tube(self, points, r, mat, sides=6):
        """Noktaların arasından yumuşak geçen kablo ya da dirsekli boru."""
        pts = [Vector(p) for p in points]; path = []
        for i in range(len(pts) - 1):                       # Catmull-Rom eğrisi
            a, b, c, d = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, len(pts) - 1)]
            for k in range(5):
                t = k / 5; path.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
        path.append(pts[-1]); bm = bmesh.new(); rings = []
        for i, p in enumerate(path):
            f = frame(path[max(i - 1, 0)], path[min(i + 1, len(path) - 1)], (.13, .21, .97))
            rings.append([bm.verts.new(p + f @ Vector((math.cos(2 * math.pi * k / sides) * r, math.sin(2 * math.pi * k / sides) * r, 0))) for k in range(sides)])
        for a, b in zip(rings, rings[1:]):
            for k in range(sides): bm.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
        self._add(bm, mat, True)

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
        for n in NAMES: me.materials.append(material(n, self.grain, sum(map(ord, self.name)) * 1.37))
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.003)
        bpy.ops.object.mode_set(mode="OBJECT")
        self.ob = ob
        self.maps = self.bake(size)
        print("TRIS", self.name, sum(len(p.vertices) - 2 for p in me.polygons))

    def bake(self, size):
        scene = bpy.context.scene; scene.render.engine = "CYCLES"
        scene.render.bake.margin = 6
        maps = {}
        for ch in ("Color", "Metal", "Smooth", "Glow"):
            scene.cycles.samples = 8 if ch == "Color" else 3
            img = bpy.data.images.new(ch, size, size); img.colorspace_settings.name = "sRGB" if ch in ("Color", "Glow") else "Non-Color"
            for m in self.ob.data.materials:
                nt = m.node_tree; t = nt.nodes["Bake"]; t.image = img; nt.nodes.active = t
                nt.links.new(nt.nodes[ch].outputs[0], nt.nodes["Emit"].inputs[0])
            bpy.ops.object.bake(type="EMIT"); maps[ch] = img
        # Normal map: yuvarlatılmış kenarlar ve malzemenin hafif kabartısı ışıkta görünsün
        scene.cycles.samples = 12
        img = bpy.data.images.new("Normal", size, size); img.colorspace_settings.name = "Non-Color"
        for m in self.ob.data.materials:
            nt = m.node_tree; nt.nodes["Bake"].image = img; nt.nodes.active = nt.nodes["Bake"]
            nt.links.new(nt.nodes["Relief"].outputs[0], nt.nodes["Out"].inputs[0])
        bpy.ops.object.bake(type="NORMAL"); maps["Normal"] = img
        # Unity URP: metalik R kanalında, pürüzsüzlük alfa kanalında tek dokudur
        import numpy as np
        m, s = (np.array(maps[c].pixels[:]).reshape(-1, 4) for c in ("Metal", "Smooth"))
        m[:, 3] = s[:, 0]
        out = bpy.data.images.new("MetalSmooth", size, size, alpha=True); out.colorspace_settings.name = "Non-Color"
        out.alpha_mode = "CHANNEL_PACKED"; out.pixels = m.ravel().tolist()
        folder = os.path.join(OUT, self.name); os.makedirs(folder, exist_ok=True)
        for ch, img in (("Color", maps["Color"]), ("MetalSmooth", out), ("Glow", maps["Glow"]), ("Normal", maps["Normal"])):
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


def material(name, grain=1.0, seed=0.0):
    """Pişirme malzemesi: sade boya + birkaç büyük pas lekesi + aşınmış kenar + köşe gölgesi."""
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
    def noise(scale, detail=2.0, stretch=None):
        n = node("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = scale * grain; n.inputs["Detail"].default_value = detail
        v = moved.outputs[0]
        if stretch:                                                             # deseni bir eksende uzatır (akma izi)
            k = node("ShaderNodeVectorMath", operation="MULTIPLY"); L.new(v, k.inputs[0]); k.inputs[1].default_value = stretch; v = k.outputs[0]
        L.new(v, n.inputs["Vector"]); return n.outputs[0]
    def step(v, edge, soft=0.02):
        return math_("DIVIDE", math_("SUBTRACT", v, edge - soft), 2 * soft)
    geo = node("ShaderNodeNewGeometry"); pos = node("ShaderNodeTexCoord").outputs["Object"]
    moved = node("ShaderNodeVectorMath", operation="ADD"); L.new(pos, moved.inputs[0]); moved.inputs[1].default_value = (0, 0, seed)
    ao = node("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value = 0.12 / grain; ao.samples = 4
    shade = math_("ADD", math_("MULTIPLY", ao.outputs["AO"], 0.55), 0.45)

    # Sade yüzey: tek renk + çok hafif, büyük ton farkı. Ayrıntıyı doku değil, şekil verir.
    base = mix(math_("MULTIPLY", step(noise(1.1), 0.5, 0.12), 0.16 if not glow else 0), rgb(color), mix(1, rgb(color), (.55, .6, .65, 1), "MULTIPLY"))
    met, rgh, shine = metal, rough, None
    height = math_("MULTIPLY", noise(9, 3), 0.25 if name != "ground" else 0.0)    # hafif dövülmüş yüzey
    if metal and name != "ground":                                              # yukarıdan aşağı akmış soluk kir izleri
        base = mix(math_("MULTIPLY", step(noise(2.6, 3, (1, 1, 0.10)), 0.55, 0.07), 0.24), base, rgb("2E2A28"))
    if rust:                                                                    # az sayıda büyük pas lekesi, kenarı koyu
        patch = noise(1.6, 3)
        base = mix(math_("MULTIPLY", step(patch, 0.75 - rust * 0.40, 0.015), 0.75), base, rgb("5C3527"))
        r = math_("MULTIPLY", step(patch, 0.79 - rust * 0.40, 0.015), 0.9)
        height = math_("ADD", math_("MULTIPLY", math_("SUBTRACT", 1.0, r), 0.5), math_("MULTIPLY", noise(14, 4), math_("ADD", 0.10, math_("MULTIPLY", r, 0.4))))   # boya kalkmış, pas pürüzlü
        base = mix(r, base, rgb("A85A33"))
        met = math_("SUBTRACT", metal, math_("MULTIPLY", r, metal * 0.75))
        rgh = math_("ADD", rough, math_("MULTIPLY", r, 0.25))
    if metal and name != "ground":                                              # açık renk, düzgün aşınmış kenar
        bev = node("ShaderNodeBevel", samples=4); bev.inputs["Radius"].default_value = 0.012 / grain
        dot = node("ShaderNodeVectorMath", operation="DOT_PRODUCT")
        L.new(bev.outputs[0], dot.inputs[0]); L.new(geo.outputs["Normal"], dot.inputs[1])
        base = mix(math_("MULTIPLY", step(math_("SUBTRACT", 1.0, dot.outputs["Value"]), 0.035, 0.02), math_("ADD", 0.12, math_("MULTIPLY", step(noise(2.4, 3), 0.50, 0.03), 0.55))), base, rgb("C9D2D0"))
    if name == "ground":
        base, rgh, shine, height = ground(node, L, math_, mix, noise, step, pos, base, rough)
    if not glow: base = mix(1, base, node_rgb(node, L, shade), "MULTIPLY")
    def out(label, v):
        n = node("ShaderNodeMixRGB", name=label); n.inputs[0].default_value = 0
        if hasattr(v, "node"): L.new(v, n.inputs[1])
        else: n.inputs[1].default_value = v if isinstance(v, tuple) else (v, v, v, 1)
    out("Color", base); out("Metal", met)
    out("Smooth", math_("SUBTRACT", 1.0, rgh)); out("Glow", shine or tuple(c * glow for c in rgb(color)[:3]) + (1,))
    round_ = node("ShaderNodeBevel", samples=6); round_.inputs["Radius"].default_value = 0.018 / grain
    bump = node("ShaderNodeBump"); bump.inputs["Strength"].default_value = 0.45; bump.inputs["Distance"].default_value = 0.10
    L.new(height, bump.inputs["Height"]); L.new(round_.outputs[0], bump.inputs["Normal"])
    L.new(bump.outputs[0], node("ShaderNodeBsdfDiffuse", name="Relief").inputs["Normal"])
    node("ShaderNodeTexImage", name="Bake"); node("ShaderNodeEmission", name="Emit"); node("ShaderNodeOutputMaterial", name="Out")
    L.new(N["Emit"].outputs[0], N["Out"].inputs[0])
    return m


def ground(node, L, math_, mix, noise, step, pos, base, rough):
    """28 x 28 m oda zemini: ortası sade; duvar dibinde koyulaşır, köşelerde yosun birikir ve hafifçe parlar."""
    xyz = node("ShaderNodeSeparateXYZ"); L.new(pos, xyz.inputs[0])
    def absolute(v):
        n = node("ShaderNodeMath", operation="ABSOLUTE"); L.new(v, n.inputs[0]); return n.outputs[0]
    def ramp(v, a, b):
        n = node("ShaderNodeMapRange"); L.new(v, n.inputs[0]); n.inputs[1].default_value = a; n.inputs[2].default_value = b; return n.outputs[0]
    def plain(op, a, b):
        n = node("ShaderNodeMath", operation=op); L.new(a, n.inputs[0]); L.new(b, n.inputs[1]); return n.outputs[0]
    x, y = absolute(xyz.outputs["X"]), absolute(xyz.outputs["Y"])
    edge = ramp(plain("MAXIMUM", x, y), 11.0, 14.0)
    corner = ramp(plain("ADD", x, y), 16.0, 26.5)
    spread = math_("ADD", math_("MULTIPLY", noise(0.45, 3), 0.75), math_("ADD", math_("MULTIPLY", corner, 0.46), math_("MULTIPLY", edge, 0.16)))
    outer, inner = step(spread, 0.57, 0.012), step(spread, 0.65, 0.012)
    # 7 x 7 m'lik büyük plakalar: her birinin tonu çok az farklı, araları ince ve soluk çizgi
    cell = node("ShaderNodeVectorMath", operation="SCALE"); L.new(pos, cell.inputs[0]); cell.inputs["Scale"].default_value = 1 / PLATE
    whole = node("ShaderNodeVectorMath", operation="FLOOR"); L.new(cell.outputs[0], whole.inputs[0])
    flat = node("ShaderNodeVectorMath", operation="MULTIPLY"); L.new(whole.outputs[0], flat.inputs[0]); flat.inputs[1].default_value = (1, 1, 0)
    tone = node("ShaderNodeTexWhiteNoise"); L.new(flat.outputs[0], tone.inputs["Vector"])
    base = mix(math_("MULTIPLY", tone.outputs["Value"], 0.28), base, rgb("3C4750"))
    height = math_("ADD", math_("MULTIPLY", noise(1.1, 5), 0.35), math_("MULTIPLY", noise(5, 3), 0.12))
    for v in (x, y):
        away = node("ShaderNodeMath", operation="PINGPONG"); L.new(v, away.inputs[0]); away.inputs[1].default_value = PLATE / 2
        seam = math_("SUBTRACT", 1.0, step(away.outputs[0], 0.045, 0.03))
        base = mix(math_("MULTIPLY", seam, 0.55), base, rgb("232A30"))
        height = math_("MULTIPLY", height, math_("SUBTRACT", 1.0, math_("MULTIPLY", seam, 0.9)))
    stain = math_("ADD", noise(0.22, 4), math_("MULTIPLY", edge, 0.08))          # tek tük büyük pas izi, duvar dibinde biraz daha çok
    base = mix(math_("MULTIPLY", step(stain, 0.63, 0.012), 0.30), base, rgb("5C3B2E"))
    base = mix(math_("MULTIPLY", step(stain, 0.67, 0.012), 0.45), base, rgb("95583A"))
    rough = math_("ADD", rough - 0.12, math_("MULTIPLY", step(noise(0.5, 3), 0.5, 0.1), 0.24))   # yer yer parlak, yer yer mat metal
    base = mix(math_("MULTIPLY", edge, 0.45), base, rgb("262D33"))
    base = mix(math_("MULTIPLY", outer, 0.75), base, rgb("2F5A50"))
    base = mix(inner, base, rgb("3B8068"))
    return base, math_("ADD", rough, math_("MULTIPLY", outer, 0.25)), mix(inner, (0, 0, 0, 1), rgb("0E3A30")), \
        math_("ADD", height, math_("MULTIPLY", outer, math_("ADD", 0.15, math_("MULTIPLY", noise(3, 4), 0.45))))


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


def preview(path, target, dist, views, ground=0):
    """Kontrol için birkaç açıdan görüntü: views = (yön açısı, yükseklik açısı)."""
    s = bpy.context.scene; s.render.engine = "CYCLES"; s.cycles.samples = 8; s.cycles.use_denoising = True
    s.render.resolution_x = s.render.resolution_y = 420; s.view_settings.view_transform = "Standard"
    s.world = s.world or bpy.data.worlds.new("w"); s.world.use_nodes = True
    s.world.node_tree.nodes["Background"].inputs[0].default_value = (0.10, 0.13, 0.16, 1); s.world.node_tree.nodes["Background"].inputs[1].default_value = 1.6
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN")); sun.data.energy = 2.6; sun.rotation_euler = (0.7, 0.3, 0.6); bpy.context.collection.objects.link(sun)
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, ground)); g = bpy.context.object
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.collection.objects.link(cam); s.camera = cam
    for i, (az, el) in enumerate(views):
        a, e = math.radians(az - 90), math.radians(el)
        cam.location = Vector(target) + dist * Vector((math.cos(a) * math.cos(e), math.sin(a) * math.cos(e), math.sin(e)))
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
        s.render.filepath = f"{path}_{i}.png"; bpy.ops.render.render(write_still=True)


def finish(m, size=512):
    """Dokuyu pişir, FBX yaz; "-- klasör" verilmişse kontrol görüntüsü de al."""
    import sys
    m.build(size); m.export()
    if "--" in sys.argv:
        pts = [o.matrix_world @ Vector(c) for o in bpy.data.objects if o.type == "MESH" for c in o.bound_box]
        lo, hi = (Vector([f(p[i] for p in pts) for i in range(3)]) for f in (min, max))
        preview(os.path.join(sys.argv[-1], m.name), (lo + hi) / 2, (hi - lo).length * 1.7, [(28, 38)], lo.z - .01)


def start():
    bpy.ops.wm.read_factory_settings(use_empty=True)
