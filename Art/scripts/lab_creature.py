"""Kaçak deney yaratığı: erimiş, çığlık atan bir hamur. Gözleri ve kolları ayrı parçadır, Unity'de sallanır."""
import sys, os, math
sys.path.append(os.path.dirname(__file__))
from modelkit import *

start()
c = Model("LabCreature")

# ---- Gövde: altı yayılmış, tepesi yana devrik damla ----
c.part("Body", (0, 0, 0))
lobes = lambda a, i: 1 + max(0, .16 - i * .045) * math.sin(5 * a + .6) + .03 * math.sin(3 * a + i * 1.7)
c.lathe([(0, .34, 0, 0), (.05, .40, 0, 0), (.13, .35, 0, 0), (.27, .30, 0, .01), (.44, .285, 0, .01), (.60, .265, .01, .01),
         (.74, .22, .02, .02), (.86, .15, .045, .04), (.94, .085, .08, .06), (.98, .03, .11, .075)], "flesh", 18, lobes, True)
for a, r, s in ((20, .40, .10), (95, .39, .12), (160, .42, .09), (215, .37, .11), (320, .38, .12)):  # yere akan parçalar
    t = math.radians(a); c.ball((math.cos(t) * r, math.sin(t) * r, .03), (s, s * .8, .05), "flesh", 2, Matrix.Rotation(t, 3, "Z"), True)
drip = lambda v: Vector((v.x * (1 - .55 * max(0, v.z)), v.y * (1 - .55 * max(0, v.z)), v.z))
for a, z, r, h in ((-35, .30, .295, .13), (-150, .36, .30, .15), (60, .40, .295, .16), (120, .28, .30, .12), (180, .52, .275, .12), (10, .58, .27, .10)):
    t = math.radians(a); c.ball((math.cos(t) * r, math.sin(t) * r, z), (.05, .05, h), "flesh2", 2, None, True, drip)

# Ağız: dudak halkası, karanlık boşluk, dişler, dil
mz, my = .42, -.275
lip = [Vector((math.cos(a) * .125, my - .015 + abs(math.sin(a)) * .015, mz + math.sin(a) * .155)) for a in (2 * math.pi * k / 12 for k in range(12))]
for p, q in zip(lip, lip[1:] + lip[:1]): c.cyl(p, q, .034, .034, "flesh2", 7)
for p in lip: c.ball(p, (.036,) * 3, "flesh2", 1, None, True)
c.ball((0, my + .02, mz), (.12, .05, .15), "mouth", 2, None, True)
c.ball((.01, my - .035, mz - .085), (.065, .055, .05), "tongue", 2, None, True)
for x, w in ((-.055, .034), (-.01, .04), (.045, .032)): c.box((w, .025, .045), (x, my - .035, mz + .115), "white", None, .006)
c.box((.03, .025, .035), (-.05, my - .035, mz - .115), "white", None, .006)

# Deneyden kalanlar: bel kelepçesi ve parlayan kabarcıklar
for k in range(12):
    a, b = (2 * math.pi * (k + j) / 12 for j in (0, 1))
    if k in (8, 9): continue                                # önü kopuk
    ring = lambda t: Vector((math.cos(t) * .335, math.sin(t) * .335, .20 + math.sin(t) * .02))
    c.beam(ring(a), ring(b), .02, .05, "steel", 1, .004)
c.box((.10, .05, .09), (.24, -.25, .19), "yellow", Matrix.Rotation(math.radians(40), 3, "Z"), .01)
c.ball((.255, -.275, .20), (.02,) * 3, "red", 1)
for a, z, r, s in ((75, .66, .245, .045), (110, .55, .27, .06), (145, .70, .21, .035), (30, .74, .20, .04), (250, .82, .15, .03)):
    t = math.radians(a); c.ball((math.cos(t) * r + .02, math.sin(t) * r + .02, z), (s,) * 3, "cyan", 2, None, True)

# ---- Gözler: biri büyük, biri küçük ----
for name, at, r, look in (("EyeL", (.105, -.215, .70), .105, (.02, -1, .1)), ("EyeR", (-.105, -.215, .74), .075, (-.1, -1, -.05))):
    at, look = Vector(at), Vector(look).normalized()
    c.part(name, at)
    c.ball(at, (r,) * 3, "white", 2, None, True)
    c.cyl(at + look * r * .93, at + look * r * 1.02, r * .36, r * .30, "black", 9)
    c.ball(at + Vector((0, r * .16, r * .18)), (r * 1.12, r * 1.05, r * 1.0), "flesh2", 2, None, True)

# ---- Kollar: kısa, üç parmaklı ----
for name, s, tip in (("ArmL", 1, (.46, -.20, .30)), ("ArmR", -1, (-.44, -.24, .58))):
    root, tip = Vector((.23 * s, -.06, .50)), Vector(tip); mid = root.lerp(tip, .55) + Vector((.05 * s, .02, .02))
    c.part(name, root)
    c.cyl(root, mid, .075, .055, "flesh", 8); c.ball(mid, (.057,) * 3, "flesh", 2, None, True)
    c.cyl(mid, tip, .055, .045, "flesh", 8); c.ball(tip, (.06,) * 3, "flesh", 2, None, True)
    d = (tip - mid).normalized(); side = d.cross(Vector((0, 0, 1))).normalized()
    for k in (-1, 0, 1):
        end = tip + (d + side * k * .75).normalized() * .115
        c.cyl(tip, end, .028, .020, "flesh2", 6); c.ball(end, (.024,) * 3, "flesh2", 1, None, True)

c.build(1024)
c.export()
if "--" in sys.argv: preview(sys.argv[-1], (0, 0, .45), 2.2, [(25, 15), (30, 50), (-150, 30), (0, 5)])
