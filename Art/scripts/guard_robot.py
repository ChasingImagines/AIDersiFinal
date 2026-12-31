"""Bekçi robot: dört bacaklı, paslı örümcek robot; kollarının ucunda çift namlulu silah var."""
import sys, os, math
sys.path.append(os.path.dirname(__file__))
from modelkit import *

start()
g = Model("GuardRobot")
polar = lambda a, r, z: Vector((math.cos(a) * r, math.sin(a) * r, z))

# ---- Gövde ----
g.part("Body", (0, 0, 1.0))
g.cyl((0, 0, .84), (0, 0, 1.12), .37, .40, "paint", 8, .02)
g.cyl((0, 0, .66), (0, 0, .85), .16, .33, "dark", 8)
g.cyl((0, 0, .60), (0, 0, .68), .10, .13, "rust", 8)
g.cyl((0, 0, 1.11), (0, 0, 1.18), .44, .42, "rust", 8, .015)
for k in range(8):                                          # çevredeki havalandırma ağızları
    a = math.radians(22.5 + 45 * k)
    rot = Matrix.Rotation(a, 3, "Z")
    if abs(math.degrees(a) - 270) < 30: continue            # ön taraf göze ayrıldı
    g.box((.07, .17, .20), polar(a, .385, .98), "rust", rot, .015)
    g.box((.03, .11, .13), polar(a, .412, .98), "dark", rot, .0)
g.box((.24, .20, .10), (0, .30, 1.21), "steel", None, .015) # arka motor
g.pipe([(-.12, .32, 1.2), (-.12, .32, 1.40), (-.08, .12, 1.42)], .028, "rust")
g.pipe([(.12, .32, 1.2), (.12, .32, 1.40), (.08, .12, 1.42)], .028, "rust")
g.pipe([(.22, .02, 1.17), (.27, -.02, 1.30), (.16, -.02, 1.36)], .024, "dark")

# ---- Baş: üstteki kule ve öndeki göz ----
g.part("Head", (0, 0, 1.18))
g.cyl((0, 0, 1.17), (0, 0, 1.40), .23, .20, "paint", 10, .02)
g.cyl((0, 0, 1.40), (0, 0, 1.46), .17, .12, "rust", 10)
g.box((.26, .22, .17), (0, -.22, 1.28), "steel", None, .02)
g.cyl((0, -.30, 1.28), (0, -.37, 1.28), .085, .075, "dark", 10)
g.cyl((0, -.36, 1.28), (0, -.385, 1.28), .058, .045, "red", 10)
g.box((.30, .10, .04), (0, -.31, 1.385), "yellow", None, .008)
g.cyl((.10, .08, 1.42), (.10, .08, 1.66), .010, .006, "dark", 5)
g.ball((.10, .08, 1.67), (.022,) * 3, "red", 1)

# ---- Kollar: kıskaç yerine çift namlulu silah ----
for side, s in (("L", 1), ("R", -1)):                       # Blender +X, Unity'de sol taraftır
    g.part("Gun" + side, (.33 * s, -.24, 1.0))
    sh, el = Vector((.33 * s, -.24, 1.0)), Vector((.45 * s, -.42, .90))
    g.ball(sh, (.075,) * 3, "rust", 1)
    g.beam(sh, el, .08, .08, "steel")
    g.cyl(el + Vector((-.07, 0, 0)), el + Vector((.07, 0, 0)), .06, .06, "rust", 8)
    x, z = el.x, el.z
    g.box((.15, .34, .16), (x, -.56, z), "paint", None, .02)
    g.box((.17, .10, .18), (x, -.50, z), "yellow", None, .015)
    g.box((.10, .16, .10), (x + .10 * s, -.56, z - .05), "dark", None, .012)
    for dz in (-.038, .038):
        g.cyl((x, -.70, z + dz), (x, -1.0, z + dz), .024, .022, "steel", 8)
        g.cyl((x, -.96, z + dz), (x, -1.04, z + dz), .034, .034, "dark", 8)
    g.box((.07, .05, .13), (x, -.83, z), "rust", None, .008)

# ---- Bacaklar: her bacak iki parça, kalça ve diz kendi pivotunda döner ----
for name, deg in (("FL", -45), ("FR", 225), ("BL", 45), ("BR", 135)):
    a = math.radians(deg); t = Vector((-math.sin(a), math.cos(a), 0))
    hip, knee, foot = polar(a, .36, .98), polar(a, .72, 1.27), polar(a, .92, .04)
    g.part("Leg" + name, hip)
    g.cyl(hip - t * .08, hip + t * .08, .085, .085, "dark", 8)
    g.beam(hip, knee, .09, .12, "rust")
    mid = hip.lerp(knee, .52); n = frame(hip, knee, t)
    g.beam(hip.lerp(knee, .22) + Vector((0, 0, .075)), hip.lerp(knee, .86) + Vector((0, 0, .075)), .17, .035, "paint", .8)
    g.part("Shin" + name, knee)
    g.cyl(knee - t * .09, knee + t * .09, .075, .075, "steel", 8)
    g.cyl(knee - t * .11, knee + t * .11, .035, .035, "rust", 6)
    g.beam(knee, foot, .10, .08, "dark", .65)
    out = polar(a, .055, .018)
    g.beam(knee.lerp(foot, .20) + out, knee.lerp(foot, .72) + out, .19, .035, "paint", .6)
    g.beam(knee.lerp(foot, .30) + out * 1.35, knee.lerp(foot, .40) + out * 1.35, .185, .03, "yellow", .97, .005)
    side = knee.lerp(foot, .12) - out
    g.cyl(side, knee.lerp(foot, .6) - out, .022, .022, "steel", 6)
    g.beam(foot - t * .15, foot + t * .15, .07, .05, "rust", 1, .012)
    g.box((.10, .10, .10), foot + Vector((0, 0, .04)), "steel", Matrix.Rotation(a, 3, "Z"), .015, .7)

g.build(1024)
g.export()
if "--" in sys.argv: preview(sys.argv[-1], (0, 0, .8), 3.6, [(25, 15), (30, 50), (-150, 30), (0, 5)])
