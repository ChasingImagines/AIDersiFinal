"""Oda nesneleri. Ölçüler sahnedeki yer tutucularla aynıdır; "Lamp" ile başlayan parçaların rengini oyun kodu verir.
Seçmeli çalıştırma: MODELS=TankA blender -b --python Art/scripts/props.py"""
import sys, os, math, random
sys.path.append(os.path.dirname(__file__))
from modelkit import *

ALL = {}
def model(size=512, grain=.8):
    """İşlevin adını modelin adı yapar ve listeye ekler."""
    def wrap(fn):
        def run():
            m = Model(fn.__name__, grain); m.part("Body", (0, 0, 0)); fn(m, random.Random(fn.__name__)); finish(m, size)
        ALL[fn.__name__] = run
        return run
    return wrap


def moss(m, rnd, count, w, d, z):
    for _ in range(max(1, count // 5)):            # az ama büyük: gözü yormasın
        a = rnd.uniform(.22, .36); m.ball((rnd.uniform(-w, w), rnd.uniform(-d, d), z), (a, a * .8, .04), rnd.choice(("leaf", "leaf2")), 1)

def puddle(m, rnd, at, rx, ry, mat):
    """Yerde yayılmış, kenarı dalgalı ince birikinti."""
    p, q = rnd.uniform(0, 6), rnd.uniform(0, 6); wave = lambda a, i: 1 + .13 * math.sin(2 * a + p) + .09 * math.sin(5 * a + q)
    x, y, z = at; bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, segments=28, radius=1)
    for v in bm.verts: a = math.atan2(v.co.y, v.co.x); v.co = Vector((x + math.cos(a) * rx * wave(a, 0), y + math.sin(a) * ry * wave(a, 0), z))
    m._add(bm, mat)


def monitor(m, at, w, h, rot):
    """Dikey yüzeye yapışık ekran; üstünde birkaç satır yazı. rot: Z ekseninde açı (0 = öne bakar)."""
    r = Matrix.Rotation(math.radians(rot), 3, "Z"); p = lambda x, y, z: Vector(at) + r @ Vector((x, y, z))
    m.box((w, .08, h), p(0, 0, 0), "dark", r, .015); m.box((w * .86, .03, h * .82), p(0, -.045, 0), "screen", r, .0)
    for k in range(4): m.box((w * (.55 - .1 * (k % 3)), .02, h * .05), p(-w * .08 + w * .03 * (k % 2), -.062, h * (.25 - .16 * k)), "cyan", r, 0)


# ---- Siperler (2,5 m yüksek, dolu) ----

@model(1024, .6)
def ServerBlock(m, rnd):
    """3 x 2,5 x 3: dört yanı ekranlı sunucu bloğu."""
    m.box((2.9, 2.9, 2.3), (0, 0, 1.2), "paint", None, .04); m.box((3, 3, .25), (0, 0, .125), "dark", None, .04)
    m.box((3, 3, .16), (0, 0, 2.4), "rust", None, .04)
    for a in range(4):
        r = Matrix.Rotation(math.radians(90 * a), 3, "Z"); p = lambda x, y, z: r @ Vector((x, y, z))
        for x in (-1.43, -.47, .47, 1.43): m.box((.10, .10, 2.1), p(x, -1.44, 1.25), "rust", r, .015)
        monitor(m, p(-.95, -1.46, 1.75), .8, .65, 90 * a); monitor(m, p(0, -1.46, 1.75), .8, .65, 90 * a)
        m.box((.8, .06, 1.7), p(.95, -1.45, 1.3), "dark", r, .02)
        for k in range(7): m.box((.7, .03, .05), p(.95, -1.485, .6 + k * .22), "steel", r, 0)
        for x in (-.95, 0):
            m.box((.8, .22, .08), p(x, -1.42, 1.18), "steel", r, .02)
            for k in range(3): m.box((.10, .03, .05), p(x - .25 + k * .22, -1.475, .85), ("amber", "red", "cyan")[k], r, 0)
    for x in (-.7, .7):
        m.cyl((x, .3, 2.45), (x, .3, 2.5), .5, .5, "dark", 12); m.box((.9, .08, .03), (x, .3, 2.505), "steel", None, 0); m.box((.08, .9, .03), (x, .3, 2.5), "steel", None, 0)
    moss(m, rnd, 8, 1.3, 1.3, 2.49)

@model(1024, .6)
def SupplyBlock(m, rnd):
    """2 x 2,5 x 3: üst üste yüklenmiş malzeme sandıkları."""
    def crate(cx, cy, z, w, d, h, body):
        m.box((w - .06, d - .06, h - .06), (cx, cy, z + h / 2), body, None, .02)
        for sx in (-1, 1):
            for sy in (-1, 1): m.box((.12, .12, h), (cx + sx * (w / 2 - .06), cy + sy * (d / 2 - .06), z + h / 2), "rust", None, .02)
            for zz in (z + .05, z + h - .05):
                m.box((w - .02, .09, .09), (cx, cy + sx * (d / 2 - .05), zz), "rust", None, .015); m.box((.09, d - .02, .09), (cx + sx * (w / 2 - .05), cy, zz), "rust", None, .015)
        m.box((w * .4, .03, .22), (cx, cy - d / 2 + .02, z + h * .55), "yellow", None, 0); m.box((.03, d * .4, .22), (cx - w / 2 + .02, cy, z + h * .55), "yellow", None, 0)
        m.box((w * .4, .03, .22), (cx, cy + d / 2 - .02, z + h * .55), "yellow", None, 0); m.box((.03, d * .4, .22), (cx + w / 2 - .02, cy, z + h * .55), "yellow", None, 0)
    crate(0, -.76, 0, 2, 1.48, 1.25, "paint"); crate(0, .76, 0, 2, 1.48, 1.25, "steel")
    crate(0, -.76, 1.25, 2, 1.48, 1.25, "steel"); crate(0, .76, 1.25, 2, 1.48, 1.25, "paint")
    moss(m, rnd, 7, .8, 1.3, 2.49); m.box((.3, .2, .08), (.5, -.9, 2.53), "cyan", Matrix.Rotation(.5, 3, "Z"), .015)

@model(512, .7)
def CageCrate(m, rnd):
    """2,5 x 1,5 x 2,5: kaçakların çıktığı kafes; içi dolu, lazeri keser."""
    m.box((2.2, 2.2, 1.35), (0, 0, .72), "dark", None, .02); m.box((2.5, 2.5, .16), (0, 0, .08), "rust", None, .03); m.box((2.5, 2.5, .16), (0, 0, 1.42), "paint", None, .03)
    for a in range(4):
        r = Matrix.Rotation(math.radians(90 * a), 3, "Z")
        for k in range(9): m.cyl(r @ Vector((-1.1 + k * .275, -1.16, .1)), r @ Vector((-1.1 + k * .275, -1.16, 1.4)), .03, .03, "steel", 6)
        m.box((.16, .16, 1.4), r @ Vector((-1.17, -1.17, .75)), "rust", None, .02)
        m.box((.6, .05, .3), r @ Vector((0, -1.2, .8)), "yellow", r, .01)
    m.box((1.2, .12, .06), (0, 0, 1.53), "steel", None, .015); moss(m, rnd, 5, 1, 1, 1.5)

@model(1024, .7)
def SpecimenTank(m, rnd):
    """Yarıçap 0,8, yükseklik 4: içinde deney örneği olan kapalı tüp."""
    m.cyl((0, 0, 0), (0, 0, .35), .82, .80, "dark", 14, .03); m.cyl((0, 0, .35), (0, 0, .75), .74, .66, "paint", 14, .03); m.cyl((0, 0, .72), (0, 0, .86), .74, .74, "rust", 14, .02)
    m.cyl((0, 0, .85), (0, 0, 2.95), .60, .60, "liquid", 14)
    for k in range(6):
        a = math.pi * k / 3; c = Vector((math.cos(a), math.sin(a), 0)) * .64
        m.cyl(c + Vector((0, 0, .8)), c + Vector((0, 0, 3)), .045, .045, "steel", 6)
    for k in range(3):                                      # tüpün içinde yüzen örneğin silueti ve kabarcıklar
        a = rnd.uniform(0, 6.28) if k else -1.2; c = Vector((math.cos(a), math.sin(a), 0)) * .5
        m.ball(c + Vector((0, 0, 1.75)), (.24, .24, .42), "leaf2", 2); m.ball(c * 1.05 + Vector((0, 0, 2.2)), (.17,) * 3, "leaf2", 2)
        for j in range(4): m.ball(c * 1.2 + Vector((rnd.uniform(-.2, .2), rnd.uniform(-.2, .2), rnd.uniform(1, 2.8))), (.04,) * 3, "cyan", 1)
    m.cyl((0, 0, 2.92), (0, 0, 3.1), .76, .76, "rust", 14, .02); m.cyl((0, 0, 3.1), (0, 0, 3.6), .72, .60, "paint", 14, .03)
    m.cyl((0, 0, 3.6), (0, 0, 3.85), .42, .34, "copper", 12, .02); m.cyl((0, 0, 3.85), (0, 0, 4), .2, .16, "dark", 10)
    for s in (-1, 1): m.pipe([(s * .3, .2, 3.7), (s * .68, .3, 3.75), (s * .74, .32, 3.2), (s * .74, .32, .4)], .06, "copper")
    m.box((.4, .12, .3), (0, -.74, .55), "dark", None, .02); m.box((.3, .04, .18), (0, -.80, .57), "cyan", None, 0); moss(m, rnd, 5, .4, .4, 3.62)


# ---- Tuzaklar ----

@model(512, 1)
def LaserHead(m, rnd):
    """Duvarda kayan lazer başlığı; pivot ortada, ışın öne çıkar."""
    m.box((.9, .4, .9), (0, .1, 0), "paint", None, .05); m.box((1.0, .16, .3), (0, .24, 0), "dark", None, .03)
    m.cyl((0, -.05, 0), (0, -.26, 0), .32, .26, "rust", 10, .02); m.cyl((0, -.2, 0), (0, -.32, 0), .2, .15, "dark", 10); m.cyl((0, -.3, 0), (0, -.335, 0), .11, .09, "red", 10)
    for s in (-1, 1): m.box((.1, .34, .7), (s * .42, .08, 0), "yellow", None, .02); m.pipe([(s * .25, .1, .42), (s * .25, .1, .54), (s * .1, .22, .56)], .035, "copper")
    m.box((.3, .1, .06), (0, -.08, .4), "red", None, .01)

@model(1024, .6)
def CrushPress(m, rnd):
    """1,5 x 3 x 4: koridoru ezen hidrolik pres; pivot altta."""
    m.box((1.5, 3.96, .5), (0, 0, .28), "steel", None, .04)
    for k in range(12): m.box((1.54, .17, .30), (0, -1.8 + k * .327, .34), "yellow" if k % 2 else "dark", None, 0)
    for k in range(9): m.box((1.3, .16, .1), (0, -1.6 + k * .4, .05), "dark", None, .03)
    m.box((1.2, 3.7, 1.5), (0, 0, 1.25), "paint", None, .05); m.box((1.5, 3.96, .25), (0, 0, 2.05), "rust", None, .04)
    for y in (-1.3, 0, 1.3):
        m.cyl((0, y, 2.1), (0, y, 2.6), .36, .32, "dark", 12, .02); m.cyl((0, y, 2.6), (0, y, 3.0), .2, .2, "steel", 10)
        for s in (-1, 1): m.box((.08, .7, .9), (s * .6, y, 1.25), "rust", None, .02)
    m.part("LampPress", (0, 0, 2.2))
    for s in (-1, 1): m.box((.06, 3.4, .16), (s * .63, 0, 1.86), "lamp", None, .01)
    for y in (-.65, .65): m.ball((0, y, 2.22), (.18, .18, .14), "lamp", 2)

@model(1024, .4)
def LeakPool(m, rnd):
    """12 x 8 m sızıntı birikintisi: parlak sıvı, kenarda uyarı şeridi."""
    m.cyl((0, 0, 0), (0, 0, .02), 1, 1, "slime", 40)
    ring = [v for v in m.bm.verts]
    for v in ring:
        a = math.atan2(v.co.y, v.co.x); k = 1 + .07 * math.sin(3 * a) + .05 * math.sin(7 * a + 1)
        v.co.x, v.co.y = max(-5.75, min(5.75, v.co.x * 5.9 * k)), max(-3.75, min(3.75, v.co.y * 3.9 * k))
    puddle(m, rnd, (-1.6, .5, .026), 3.2, 1.9, "slime2"); puddle(m, rnd, (3.0, -1.0, .026), 1.7, 1.2, "slime2")
    for _ in range(8): a = rnd.uniform(.15, .35); m.ball((rnd.uniform(-4.5, 4.5), rnd.uniform(-2.7, 2.7), .02), (a, a, a * .4), "slime2", 1)
    for s in (-1, 1):
        for k in range(24): m.box((.48, .2, .03), (-5.75 + k * .5, s * 3.9, .015), "yellow" if k % 2 else "dark", None, 0)
        for k in range(15): m.box((.2, .48, .03), (s * 5.9, -3.5 + k * .5, .015), "yellow" if k % 2 else "dark", None, 0)


# ---- Konsollar ----

@model(512, .8)
def PowerConsole(m, rnd):
    """2 x 2 x 2: kapıya güç veren jeneratör; tepedeki kubbe durumu gösterir."""
    m.cyl((0, 0, 0), (0, 0, .2), .98, .95, "dark", 10, .03); m.cyl((0, 0, .2), (0, 0, 1.2), .78, .72, "paint", 10, .03); m.cyl((0, 0, 1.15), (0, 0, 1.32), .86, .84, "rust", 10, .03)
    for k in range(5):
        a = math.radians(18 + 72 * k); r = Matrix.Rotation(a, 3, "Z"); m.box((.24, .3, .95), r @ Vector((.82, 0, .6)), "copper", r, .03)
    monitor(m, (0, -.80, .85), .8, .5, 0); m.box((.9, .3, .1), (0, -.86, .5), "steel", Matrix.Rotation(-.3, 3, "X"), .02)
    m.part("LampDome", (0, 0, 1.3)); m.cyl((0, 0, 1.3), (0, 0, 1.75), .5, .42, "lamp", 12); m.ball((0, 0, 1.75), (.42, .42, .22), "lamp", 2)
    m.part("Cage", (0, 0, 1.3))
    for k in range(4):
        a = math.pi * k / 2 + .4; c = Vector((math.cos(a), math.sin(a), 0)); m.pipe([c * .56 + Vector((0, 0, 1.3)), c * .52 + Vector((0, 0, 1.8)), Vector((0, 0, 2.0))], .035, "dark", 6)

@model(512, 1)
def LeverSwitch(m, rnd):
    """1 x 2 x 1: şalter kolu."""
    m.box((1, 1, .2), (0, 0, .1), "dark", None, .04); m.box((.7, .6, 1.3), (0, .05, .8), "paint", None, .04); m.box((.8, .7, .12), (0, .05, 1.46), "rust", None, .03)
    m.box((.45, .06, .8), (0, -.27, .85), "yellow", None, .02); m.box((.12, .05, .66), (0, -.3, .85), "dark", None, 0)
    m.cyl((0, -.3, .95), (0, -.55, 1.25), .04, .04, "steel", 7); m.cyl((-.14, -.56, 1.27), (.14, -.56, 1.27), .055, .055, "red", 8)
    m.pipe([(.35, .1, .3), (.44, .1, .5), (.44, .1, 1.3), (.3, .1, 1.5)], .04, "copper")
    m.part("LampSwitch", (0, 0, 1.5)); m.cyl((0, .05, 1.52), (0, .05, 1.8), .24, .2, "lamp", 10); m.ball((0, .05, 1.8), (.2, .2, .14), "lamp", 2)

@model(512, .9)
def CoreConsole(m, rnd):
    """2 x 2 x 1: çekirdeği kapatan ana konsol."""
    m.box((2, 1, .18), (0, 0, .09), "dark", None, .03); m.box((1.8, .7, .85), (0, .1, .55), "paint", None, .04)
    m.box((1.9, .6, .1), (0, -.2, 1.0), "steel", Matrix.Rotation(.35, 3, "X"), .02); m.box((1.9, .3, 1.0), (0, .32, 1.45), "rust", None, .04)
    for x in (-.62, .62): monitor(m, (x, .15, 1.5), .5, .6, 0)
    for k in range(9): m.box((.1, .1, .05), (-.72 + k * .18, -.28, 1.03), ("amber", "cyan", "red")[k % 3], Matrix.Rotation(.35, 3, "X"), .01)
    m.part("LampConsole", (0, 0, 1.5)); m.box((.58, .06, .62), (0, .15, 1.5), "lamp", None, .02); m.box((1.7, .1, .08), (0, .3, 1.96), "lamp", None, .01)

@model(512, 1)
def FuseBox(m, rnd):
    """1,4 geniş, 2 yüksek, 0,6 derin: konsola güç veren pano."""
    m.box((1.3, .4, 1.8), (0, .08, 1.05), "paint", None, .04); m.box((1.4, .56, .16), (0, 0, .08), "dark", None, .03); m.box((1.4, .5, .1), (0, .05, 1.95), "rust", None, .02)
    m.box((.55, .06, 1.2), (-.32, -.14, 1.0), "dark", None, .02)
    for k in range(5): m.box((.36, .07, .12), (-.32, -.19, .55 + k * .22), "copper", None, .01)
    m.box((.5, .05, 1.2), (.34, -.16, 1.0), "steel", Matrix.Rotation(-.12, 3, "Z"), .02); m.box((.3, .03, .3), (.34, -.2, 1.15), "yellow", None, 0)
    for x in (-.4, 0, .4): m.cyl((x, .1, 1.95), (x, .1, 2.0), .07, .07, "dark", 8)
    m.part("LampFuse", (0, 0, 1.7)); m.box((1.0, .07, .13), (0, -.14, 1.76), "lamp", None, .02)

@model(512, .8)
def ChargePad(m, rnd):
    """8 x 8 m şarj platformu; çerçevesi ve halkaları parlar."""
    m.box((8, 8, .03), (0, 0, .015), "dark", None, 0)
    for x in range(4):
        for y in range(4): m.box((1.7, 1.7, .03), (-2.7 + x * 1.8, -2.7 + y * 1.8, .035), "floor2", None, .01)
    m.part("LampPad", (0, 0, .05))
    for s in (-1, 1): m.box((7.8, .14, .05), (0, s * 3.8, .04), "lamp", None, 0); m.box((.14, 7.5, .05), (s * 3.8, 0, .04), "lamp", None, 0)
    for r in (1.2, 2.4):
        for k in range(24):
            if k % 6 == 5: continue
            a, b = (2 * math.pi * (k + j) / 24 for j in (0, 1)); p = lambda t: Vector((math.cos(t) * r, math.sin(t) * r, .055))
            m.beam(p(a), p(b), .02, .10, "lamp", 1, 0)


# ---- 5. oda ----

@model(512, 1)
def EnergyCore(m, rnd):
    """1,2 m: kafes içinde açık unutulmuş çekirdek; pivot ortada."""
    m.ball((0, 0, 0), (.36,) * 3, "cyan", 2)
    for z in (-1, 1): m.cyl((0, 0, z * .4), (0, 0, z * .58), .42, .32, "rust", 10, .03); m.cyl((0, 0, z * .3), (0, 0, z * .42), .22, .3, "dark", 10)
    for k in range(5):
        a = 2 * math.pi * k / 5; c = Vector((math.cos(a), math.sin(a), 0)); m.pipe([c * .34 + Vector((0, 0, -.44)), c * .56, c * .34 + Vector((0, 0, .44))], .04, "steel", 6)
    for k in range(10):
        a, b = (2 * math.pi * (k + j) / 10 for j in (0, 1)); m.cyl((math.cos(a) * .56, math.sin(a) * .56, 0), (math.cos(b) * .56, math.sin(b) * .56, 0), .03, .03, "yellow", 6)

@model(512, 1)
def KeyCard(m, rnd):
    m.box((.6, .9, .05), (0, 0, 0), "white", None, .015); m.box((.6, .16, .06), (0, .3, 0), "black", None, 0); m.box((.24, .28, .06), (-.13, -.12, .003), "cyan", None, 0)
    for k in range(3): m.box((.18, .035, .06), (.14, -.02 - k * .1, .003), "suit", None, 0)

@model(512, .8)
def VentDuct(m, rnd):
    """1,2 x 0,8 x 6: hırsızın süründüğü kanal; uzunluğu y ekseninde."""
    m.box((1.12, 5.96, .72), (0, 0, .4), "steel", None, .03)
    for k in range(7): m.box((1.2, .12, .8), (0, -2.94 + k * .98, .4), "rust", None, .02)
    for k in range(6): m.box((.8, .5, .05), (0, -2.45 + k * .98, .77), "dark", None, .01); [m.box((.72, .05, .04), (0, -2.6 + k * .98 + j * .15, .795), "steel", None, 0) for j in range(3)]
    moss(m, rnd, 8, .45, 2.7, .8)

@model(512, 1)
def VentCover(m, rnd):
    m.box((1.5, 1.5, .1), (0, 0, .05), "dark", None, .02); m.box((1.34, 1.34, .68), (0, 0, .4), "paint", None, .05); m.box((1.5, 1.5, .1), (0, 0, .75), "rust", None, .025)
    for a in range(4):
        r = Matrix.Rotation(math.radians(90 * a), 3, "Z"); m.box((1.0, .04, .5), r @ Vector((0, -.67, .4)), "dark", r, .01)
        for k in range(4): m.box((.95, .06, .05), r @ Vector((0, -.69, .22 + k * .12)), "steel", r, 0)
    m.box((.9, .25, .02), (0, 0, .805), "yellow", None, 0)


# ---- Süsler ----

@model(512, 1)
def Barrel(m, rnd):
    m.cyl((0, 0, 0), (0, 0, 1.0), .34, .34, "yellow", 12, .02)
    for z in (.04, .35, .66, .94): m.cyl((0, 0, z - .03), (0, 0, z + .03), .365, .365, "rust", 12)
    m.cyl((.12, .1, 1), (.12, .1, 1.05), .06, .06, "dark", 8); m.box((.3, .04, .24), (0, -.335, .5), "dark", None, .0); m.box((.12, .05, .12), (0, -.34, .5), "yellow", Matrix.Rotation(.78, 3, "Y"), 0)

@model(512, 1)
def GlowPlant(m, rnd):
    """Çatlaktan büyüyen, parlayan bitki."""
    for k in range(13):
        a = rnd.uniform(0, 6.28); l = rnd.uniform(.35, .8); t = Vector((math.cos(a) * l * .7, math.sin(a) * l * .7, l * .75))
        mid = t * .5 + Vector((0, 0, .16)); m.beam((0, 0, 0), mid, .03, .10, "leaf2", 1.5, 0); m.beam(mid, t, .03, .15, "leaf", .15, 0)
    for k in range(6):
        a = rnd.uniform(0, 6.28); d = rnd.uniform(.1, .4); h = rnd.uniform(.25, .7); p = Vector((math.cos(a) * d, math.sin(a) * d, h))
        m.cyl((p.x * .5, p.y * .5, 0), p, .018, .014, "leaf2", 5); m.ball(p, (.09, .09, .11), "cyan", 1)
    for k in range(6): a = rnd.uniform(.1, .22); m.ball((rnd.uniform(-.5, .5), rnd.uniform(-.5, .5), .01), (a, a, .05), "leaf2", 1)

@model(512, 1)
def BrokenDesk(m, rnd):
    m.box((1.8, .8, .08), (0, 0, .78), "steel", None, .02)
    for x in (-.8, .8): m.box((.1, .7, .76), (x, 0, .38), "rust", None, .02)
    monitor(m, (-.35, .1, 1.12), .7, .5, 12); m.box((.12, .12, .1), (-.35, .16, .85), "dark", None, .01); m.box((.55, .2, .04), (-.3, -.22, .84), "dark", Matrix.Rotation(.2, 3, "Z"), .01)
    m.box((.3, .22, .02), (.45, -.1, .83), "white", Matrix.Rotation(.5, 3, "Z"), 0); m.box((.3, .22, .02), (.55, .05, .84), "white", Matrix.Rotation(-.3, 3, "Z"), 0); m.cyl((.7, .2, .82), (.7, .2, .94), .05, .05, "vest", 8)
    m.box((.5, .5, .1), (.3, -.95, .3), "dark", Matrix.Rotation(1.2, 3, "X"), .03); m.box((.5, .1, .6), (.3, -.75, .12), "rust", Matrix.Rotation(1.4, 3, "X"), .02); m.cyl((.3, -1.0, .3), (.3, -1.5, .25), .04, .04, "steel", 6)

@model(512, 1)
def Debris(m, rnd):
    """Dökülmüş levha, boru ve kablo yığını."""
    for k in range(5): m.box((rnd.uniform(.4, .9), rnd.uniform(.3, .6), .05), (rnd.uniform(-.5, .5), rnd.uniform(-.4, .4), .06 + k * .05), rnd.choice(("paint", "rust", "steel")), Matrix.Rotation(rnd.uniform(0, 3), 3, "Z") @ Matrix.Rotation(rnd.uniform(-.25, .25), 3, "X"), .01)
    for k in range(3): a = rnd.uniform(0, 3.1); d = Vector((math.cos(a), math.sin(a), 0)) * .7; c = Vector((rnd.uniform(-.3, .3), rnd.uniform(-.3, .3), .12 + k * .06)); m.cyl(c - d, c + d, .05, .05, "copper", 7)
    m.pipe([(-.8, .3, .03), (-.5, .55, .04), (-.1, .5, .03), (.3, .7, .04), (.8, .5, .03)], .025, "dark", 5); m.box((.12, .12, .06), (.8, .5, .05), "amber", None, .01)

@model(512, 1)
def PipeCluster(m, rnd):
    """Duvar dibinde dikey borular ve vana (2 m geniş)."""
    for x, r, c in ((-.7, .16, "copper"), (-.25, .11, "steel"), (.15, .13, "rust")):
        m.cyl((x, 0, 0), (x, 0, 3.2), r, r, c, 9)
        for z in (.1, 1.4, 2.7): m.cyl((x, 0, z), (x, 0, z + .14), r + .05, r + .05, "dark", 9)
        m.pipe([(x, 0, 3.15), (x, .02, 3.3), (x, .4, 3.35)], r, c, 9)
    m.pipe([(.15, 0, .9), (.75, 0, .9), (.75, 0, 0)], .1, "copper", 8)
    for k in range(12): a, b = (2 * math.pi * (k + j) / 12 for j in (0, 1)); m.cyl((.45 + math.cos(a) * .22, -.22, .9 + math.sin(a) * .22), (.45 + math.cos(b) * .22, -.22, .9 + math.sin(b) * .22), .028, .028, "red", 5)
    m.cyl((.45, 0, .9), (.45, -.22, .9), .03, .03, "steel", 6); m.box((.42, .03, .04), (.45, -.22, .9), "steel", None, 0)


@model(512, .6)
def MossPile(m, rnd):
    """Köşede birikip duvara tırmanan yosun: köşe (0,0), +x ve -y yönüne yayılır; dıştakiler alçalır."""
    green = lambda: rnd.choice(("leaf", "leaf2", "leaf2"))
    for k in range(34):                             # yerdeki yığın
        d = rnd.random() ** 1.3 * 5.2; a = rnd.uniform(0, math.pi / 2); r = rnd.uniform(.45, .95) * (1.15 - d / 7)
        m.ball((math.cos(a) * d + .1, -math.sin(a) * d - .1, 0), (r, r * rnd.uniform(.7, 1), r * .42 * (1.2 - d / 7)), green(), 1, Matrix.Rotation(rnd.uniform(0, 3), 3, "Z"))
    for k in range(22):                             # iki duvara tırmanan kısım
        d = rnd.random() ** 1.4 * 3.6; h = rnd.random() * 2.4 * (1 - d / 4.2); r = rnd.uniform(.28, .6) * (1.1 - h / 4)
        if k % 2: m.ball((d, -.04, h), (r, .14, r * .9), green(), 1)
        else: m.ball((.04, -d, h), (.14, r, r * .9), green(), 1)
    for k in range(9): d = rnd.uniform(.5, 3.2); a = rnd.uniform(.1, 1.4); m.ball((math.cos(a) * d + .1, -math.sin(a) * d - .1, .34), (.10, .10, .13), "cyan", 1)

@model(256, .6)
def Vines(m, rnd):
    """4 m'lik duvarın üstünden sarkan sarmaşık (2,5 m geniş). Duvar yüzü y=0; oda -y tarafında."""
    for k in range(9): a = rnd.uniform(.22, .42); m.ball((rnd.uniform(-1.1, 1.1), rnd.uniform(-.05, .75), 4.02), (a, a * .8, .14), rnd.choice(("leaf", "leaf2")), 1)
    for k in range(5):                              # üstte geniş, uca doğru incelen yaprak salkımları
        x, z, r = -1.0 + k * .5 + rnd.uniform(-.12, .12), 3.95, rnd.uniform(.26, .4)
        while r > .1:
            m.ball((x, -.05, z), (r, .09, r * .8), rnd.choice(("leaf", "leaf", "leaf2")), 1, Matrix.Rotation(rnd.uniform(0, 3), 3, "Y")); z -= r * .95; x += rnd.uniform(-.1, .1); r *= .8

@model(256, .6)
def LeakSpot(m, rnd):
    """Yere sızmış, parlayan sıvı (yaklaşık 3 m)."""
    puddle(m, rnd, (0, 0, .012), 1.5, 1.1, "liquid"); puddle(m, rnd, (.1, 0, .02), .85, .6, "cyan")
    for k in range(5): a = rnd.uniform(0, 6.28); puddle(m, rnd, (math.cos(a) * 1.9, math.sin(a) * 1.5, .012), .16, .13, "liquid")

@model(256, 1)
def Crystal(m, rnd):
    """Çekirdeğin yaydığı enerjiyle büyüyen mor kristal öbeği."""
    for k in range(8):
        a = 2.4 * k; lean = .12 + .07 * k; h = 1.0 - .09 * k; b = Vector((math.cos(a), math.sin(a), 0)) * (.05 * k); t = b + Vector((math.cos(a) * lean, math.sin(a) * lean, h * .75))
        m.cyl(b, t, .09, .11, "purple", 5); m.cyl(t, t + (t - b).normalized() * .2, .11, .0, "purple", 5)

@model(256, .6)
def FloorGrate(m, rnd):
    """2 x 1,5 m zemin ızgarası."""
    m.box((2, 1.5, .03), (0, 0, .012), "dark", None, .01)
    for y in (-.7, .7): m.box((2, .1, .04), (0, y, .02), "steel", None, 0)
    for k in range(9): m.box((.08, 1.32, .035), (-.88 + k * .22, 0, .02), "steel", None, 0)


# ---- Borular ve kablolar: duvar y=0'da, oda -y tarafında; 5 m'lik parçalar uç uca eklenir ----

@model(512, .7)
def PipeRun(m, rnd):
    """Duvar boyunca giden kalın ve ince boru."""
    m.cyl((-2.5, -.34, 2.75), (2.5, -.34, 2.75), .24, .24, "copper", 12); m.cyl((-2.5, -.2, 2.2), (2.5, -.2, 2.2), .11, .11, "steel", 8)
    for x in (-2.42, .6): m.cyl((x, -.34, 2.75), (x + .16, -.34, 2.75), .32, .32, "dark", 12, .02)
    for x in (-1.2, 1.7): m.box((.14, .5, .1), (x, -.24, 2.46), "dark", None, .015); m.box((.14, .08, 1.0), (x, -.03, 2.5), "dark", None, .015)

@model(512, .7)
def PipeElbow(m, rnd):
    """Duvardan inip zeminden giden, vanalı kalın boru."""
    m.tube([(-1.6, -.4, 3.9), (-1.6, -.4, 2.6), (-1.6, -.4, 1.3), (-1.45, -.4, .7), (-.9, -.4, .42), (.2, -.4, .4), (1.6, -.4, .4)], .27, "rust", 12)
    m.cyl((-1.6, -.4, 2.3), (-1.6, -.4, 2.48), .36, .36, "dark", 12, .02); m.cyl((1.5, -.4, .4), (1.7, -.4, .4), .38, .38, "dark", 12, .02)
    m.tube([(1.6, -.4, .4), (2.1, -.4, .38), (2.35, -.4, .15), (2.4, -.4, -.1)], .27, "rust", 12); m.cyl((2.38, -.4, 0), (2.38, -.4, .08), .42, .42, "dark", 12)
    ring = [(.3 + math.cos(a) * .3, -.95, .5 + math.sin(a) * .3) for a in (2 * math.pi * k / 10 for k in range(11))]
    m.cyl((.3, -.6, .45), (.3, -.95, .5), .05, .05, "steel", 6); m.tube(ring, .045, "red", 5); m.box((.56, .05, .06), (.3, -.95, .5), "red", None, 0)

@model(256, .7)
def CableHang(m, rnd):
    """Duvarda iki kanca arasında sarkan kablolar."""
    for i, (sag, r, c) in enumerate(((.55, .06, "cable"), (.95, .045, "cable"), (.75, .04, "vest"))):
        y = -.1 - i * .05; m.tube([(-2.5, y, 3.35), (-1.3, y, 3.35 - sag * .75), (0, y, 3.35 - sag), (1.3, y, 3.35 - sag * .75), (2.5, y, 3.35)], r, c)
    for x in (-2.46, 2.46): m.box((.12, .3, .22), (x, -.14, 3.37), "steel", None, .02)

@model(256, .7)
def CableDrop(m, rnd):
    """Duvar kutusundan inip zemine yayılan kablo demeti."""
    m.box((.9, .3, .7), (0, -.15, 3.0), "paint", None, .03); m.box((.5, .05, .12), (0, -.31, 3.1), "amber", None, .01)
    for k in range(5):
        x = -.32 + k * .16; e = rnd.uniform(-1.3, 1.3)
        m.tube([(x, -.18, 2.7), (x + rnd.uniform(-.1, .1), -.2, 1.5), (x, -.22, .4), (x + e * .2, -.55, .06), (x + e * .7, -1.3, .05), (x + e, -2.0 - rnd.uniform(0, .8), .05)], .05, "vest" if k == 3 else "cable")

@model(256, .7)
def CableFloor(m, rnd):
    """Zeminde kıvrılarak giden 5 m'lik kablolar; iki ucunda bağlantı kutusu."""
    for k in range(3):
        y = -.14 + k * .14; m.tube([(-2.5, y, .05)] + [(-1.7 + i * .85, y + rnd.uniform(-.32, .32), .05 + .05 * (i % 2 and k == 1)) for i in range(5)] + [(2.5, y, .05)], .05, "vest" if k == 1 else "cable")
    for x in (-2.5, 2.5): m.box((.3, .6, .16), (x, 0, .08), "dark", None, .03)


# ---- Çevre objeleri: arkası duvara (y=0) dayanır, önü -y ----

def screen(m, at, w, h, rnd, tilt=0.0):
    """Çerçeveli büyük ekran: üstünde birkaç parlak çizgi ya da grafik."""
    r = Matrix.Rotation(tilt, 3, "X"); c = Vector(at); put = lambda x, y, z: c + r @ Vector((x, y, z))
    m.box((w, .10, h), c, "dark", r, .02); m.box((w - .12, .04, h - .12), put(0, -.05, 0), "screen", r, 0)
    for k in range(3): l = rnd.uniform(.3, .75) * w; m.box((l, .02, .035), put(-(w - l) / 2 + .13, -.08, h * .25 - k * h * .2), "cyan", r, 0)

@model(512, .8)
def ControlDesk(m, rnd):
    """2,6 m kontrol konsolu: eğik klavye, iki büyük ekran."""
    m.box((2.6, .95, .15), (0, -.5, .075), "dark", None, .02); m.box((2.5, .75, .75), (0, -.45, .5), "wall", None, .03)
    m.box((2.6, .62, .10), (0, -.72, .95), "steel", Matrix.Rotation(.3, 3, "X"), .02); m.box((2.6, .3, 1.35), (0, -.16, 1.5), "paint", None, .04)
    for x in (-1.28, 1.28): m.box((.12, .98, 1.05), (x, -.5, .55), "rust", None, .03)
    for x in (-.63, .63): screen(m, (x, -.34, 1.62), 1.15, .8, rnd, -.12)
    for k in range(7): m.box((.16, .10, .05), (-.96 + k * .32, -.80, 1.0), ("amber", "cyan", "red", "cyan")[k % 4], Matrix.Rotation(.3, 3, "X"), .01)

@model(512, .8)
def MonitorBank(m, rnd):
    """2,4 x 2,9 m ekran duvarı."""
    m.box((2.4, .6, 2.8), (0, -.3, 1.45), "wall", None, .04); m.box((2.5, .7, .2), (0, -.35, .1), "dark", None, .03); m.box((2.5, .7, .14), (0, -.35, 2.86), "rust", None, .03)
    for x in (-.58, .58):
        for z in (2.2, 1.35): screen(m, (x, -.63, z), 1.05, .74, rnd)
    m.box((2.1, .08, .4), (0, -.62, .6), "dark", None, .02)
    for k in range(6): m.cyl((-.8 + k * .32, -.64, .6), (-.8 + k * .32, -.7, .6), .06, .05, ("cyan", "amber", "steel")[k % 3], 8)

@model(512, .8)
def Cabinet(m, rnd):
    """0,95 m genişlikte dolap tipi sunucu."""
    m.box((.95, .85, 2.5), (0, -.44, 1.3), "wall", None, .04); m.box((1.0, .9, .14), (0, -.45, .07), "dark", None, .02); m.box((1.0, .9, .12), (0, -.45, 2.58), "rust", None, .02)
    m.box((.75, .05, 1.0), (0, -.88, 1.85), "dark", None, .02); m.box((.75, .05, .75), (0, -.88, .75), "steel", None, .02)
    for k in range(4): m.box((.6, .03, .06), (0, -.91, 2.2 - k * .22), "cyan" if k % 2 == 0 else "steel", None, 0)
    m.box((.06, .06, .3), (.28, -.92, .8), "yellow", None, .01)

@model(256, 1)
def Chair(m, rnd):
    """Yere devrilmiş ofis sandalyesi."""
    r = Matrix.Rotation(1.35, 3, "X") @ Matrix.Rotation(.3, 3, "Z"); o = Vector((0, 0, .32)); p = lambda *v: o + r @ (Vector(v) - Vector((0, 0, .5)))
    m.box((.55, .52, .10), p(0, 0, .5), "rust", r, .03); m.box((.5, .09, .62), p(0, .28, .88), "rust", r, .03); m.cyl(p(0, 0, .45), p(0, 0, .12), .04, .04, "steel", 7)
    for k in range(5): a = 2 * math.pi * k / 5; m.beam(p(0, 0, .12), p(math.cos(a) * .32, math.sin(a) * .32, .06), .06, .05, "dark", 1, .01)

@model(256, .8)
def FloorPlate(m, rnd):
    """Yerinden çıkmış zemin levhaları."""
    m.box((1.9, 1.3, .05), (0, 0, .07), "steel", Matrix.Rotation(.04, 3, "Y"), .012); m.box((1.3, 1.0, .05), (.9, .75, .10), "floor2", Matrix.Rotation(.5, 3, "Z") @ Matrix.Rotation(-.06, 3, "X"), .012)
    for x in (-.8, .8):
        for y in (-.5, .5): m.cyl((x, y, .06), (x, y, .13), .05, .045, "dark", 6)

@model(512, .9)
def MetalCrate(m, rnd):
    """1,3 m metal kasa, çapraz kuşaklı."""
    m.box((1.2, 1.2, 1.2), (0, 0, .65), "steel", None, .02)
    for a in range(4):
        r = Matrix.Rotation(math.pi / 2 * a, 3, "Z"); f = lambda x, z: r @ Vector((x, -.62, z))
        for x in (-.57, .57): m.beam(f(x, .05), f(x, 1.25), .16, .08, "wall", 1, .015)
        for z in (.12, 1.18): m.beam(f(-.6, z), f(.6, z), .06, .15, "wall", 1, .01)
        m.beam(f(-.5, .2), f(.5, 1.1), .07, .13, "wall", 1, .01)
    m.box((1.3, 1.3, .06), (0, 0, 1.28), "wall", None, .015); m.box((.4, .3, .02), (.2, -.1, 1.32), "amber", None, 0)

@model(512, .8)
def Generator(m, rnd):
    """2,4 x 1,8 x 1,8 m jeneratör: odadaki kablolar buradan çıkar."""
    m.box((2.4, 1.8, .2), (0, 0, .1), "dark", None, .03); m.box((2.1, 1.5, 1.2), (0, 0, .8), "rust", None, .05); m.box((2.2, 1.6, .12), (0, 0, 1.45), "steel", None, .03)
    for x in (-.55, .55):
        m.cyl((x, 0, 1.5), (x, 0, 1.85), .42, .38, "dark", 10, .03); m.cyl((x, 0, 1.85), (x, 0, 1.92), .24, .2, "amber", 10)
        m.box((.85, .06, .7), (x, -.76, .8), "dark", None, .02); [m.box((.72, .06, .07), (x, -.80, .58 + k * .15), "yellow", None, 0) for k in range(4)]
    for y in (-.45, .45): m.tube([(1.0, y, 1.0), (1.35, y, 1.0), (1.5, y, .6), (1.5, y, .05)], .1, "cable", 8)
    m.box((.06, .7, .5), (-1.07, 0, .9), "screen", None, .01)

@model(256, .9)
def WallBox(m, rnd):
    """Duvardaki elektrik kutuları."""
    for x, h, c in ((-.5, 1.1, "paint"), (.45, .8, "steel")):
        m.box((.75, .28, h), (x, -.14, 1.9), c, None, .03); m.box((.55, .04, .1), (x, -.29, 1.9 + h * .3), "amber" if x < 0 else "cyan", None, 0); m.box((.06, .06, .2), (x + .25, -.30, 1.85), "dark", None, .01)
        m.cyl((x, -.14, 1.9 + h / 2), (x, -.14, 4), .05, .05, "cable", 7); m.cyl((x, -.14, 1.9 - h / 2), (x, -.14, 0), .05, .05, "cable", 7)

@model(512, .8)
def ArcPipes(m, rnd):
    """Duvardan çıkıp zemine giren iki kalın kavisli boru."""
    for x in (-.65, .65):
        m.tube([(x, .1, 1.0), (x, -.5, 1.1), (x, -1.15, .95), (x, -1.45, .4), (x, -1.5, -.1)], .32, "rust", 12)
        m.cyl((x, -.02, 1.02), (x, -.14, 1.04), .44, .44, "dark", 12); m.cyl((x, -1.5, 0), (x, -1.5, .1), .46, .46, "dark", 12)


if __name__ == "__main__":
    for name in os.environ.get("MODELS", ",".join(ALL)).split(","):
        start(); ALL[name]()
