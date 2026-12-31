"""İnsanlar, destek dronu ve ateş böceği. İnsanlarda Thigh/Calf bacağın üst ve alt parçasıdır.
Seçmeli çalıştırma: MODELS=Technician blender -b --python Art/scripts/characters.py"""
import sys, os, math
sys.path.append(os.path.dirname(__file__))
from modelkit import *


def person(name, cloth, cloth2, glove, boot, torso, head):
    """Ortak gövde: 1,9 m, köşeli low-poly. torso ve head işlevleri kişiye özel parçaları ekler."""
    m = Model(name, 1.2)
    m.part("Body", (0, 0, .92))
    m.box((.44, .30, .16), (0, 0, .95), cloth2, None, .03); m.box((.50, .32, .46), (0, 0, 1.24), cloth, None, .05, 1.12)
    m.box((.46, .34, .06), (0, 0, 1.03), "dark", None, .01); m.box((.10, .04, .07), (0, -.175, 1.03), "yellow", None, .01)
    torso(m)
    m.part("Head", (0, 0, 1.47)); m.cyl((0, 0, 1.44), (0, 0, 1.54), .08, .08, "skin", 8); head(m)
    for side, s in (("L", 1), ("R", -1)):
        sh, el, ha = Vector((.32 * s, 0, 1.40)), Vector((.38 * s, .02, 1.12)), Vector((.40 * s, -.08, .86))
        m.part("Arm" + side, sh); m.ball(sh, (.10, .10, .10), cloth2, 1); m.beam(sh, el, .14, .13, cloth, .9, .02)
        m.beam(el, ha, .13, .12, cloth2, .85, .02); m.box((.12, .13, .14), ha + Vector((0, -.01, -.03)), glove, None, .025)
    for side, s in (("L", 1), ("R", -1)):
        hip, knee, foot = Vector((.12 * s, 0, .92)), Vector((.13 * s, -.01, .49)), Vector((.13 * s, .01, .10))
        m.part("Thigh" + side, hip); m.beam(hip, knee, .19, .20, cloth, .85, .025)
        m.part("Calf" + side, knee); m.beam(knee, foot, .17, .18, cloth2, .9, .025); m.box((.15, .05, .14), knee + Vector((0, -.10, 0)), "boot", None, .02)
        m.box((.18, .32, .13), foot + Vector((0, -.05, -.035)), boot, None, .03)
    finish(m, 1024)

def technician():
    def torso(m):
        m.box((.54, .36, .34), (0, 0, 1.28), "vest", None, .04, 1.08)
        for x in (-.15, .15): m.box((.06, .385, .36), (x, 0, 1.28), "yellow", None, .01)
        m.box((.36, .18, .42), (0, .25, 1.27), "steel", None, .04); m.cyl((-.11, .30, 1.08), (-.11, .30, 1.55), .065, .065, "copper", 8, .01)
        m.cyl((.11, .30, 1.08), (.11, .30, 1.55), .065, .065, "copper", 8, .01)
        for x in (-.31, .31): m.box((.20, .26, .10), (x, 0, 1.46), "vest", Matrix.Rotation(.35 if x > 0 else -.35, 3, "Y"), .03)      # omuzluklar: yukarıdan bakınca gövde seçilsin
        m.part("LampPack", (0, .3, 1.3)); m.box((.09, .06, .26), (0, .36, 1.32), "lamp", None, .015); m.ball((0, .28, 1.56), (.05, .05, .05), "lamp", 1)
    def head(m):
        m.box((.27, .27, .27), (0, -.01, 1.66), "skin", None, .05); m.box((.29, .10, .11), (0, -.12, 1.69), "dark", None, .025)
        for x in (-.065, .065): m.box((.10, .03, .075), (x, -.175, 1.69), "cyan", None, .015)
        m.box((.13, .09, .08), (0, -.14, 1.585), "steel", None, .02)
        m.ball((0, 0, 1.76), (.17, .18, .13), "white", 2, None, False, lambda v: Vector((v.x, v.y, max(v.z, -.1)))); m.box((.28, .12, .03), (0, -.16, 1.76), "white", None, .01); m.box((.07, .33, .05), (0, 0, 1.875), "vest", None, .02)
        m.cyl((0, -.17, 1.83), (0, -.23, 1.83), .05, .045, "dark", 8); m.cyl((0, -.225, 1.83), (0, -.24, 1.83), .036, .033, "amber", 8)
    person("Technician", "suit", "suit2", "vest", "boot", torso, head)

def thief():
    def torso(m):
        m.box((.56, .37, .30), (0, .01, 1.345), "hood", None, .06, 1.02); m.beam((-.22, -.19, 1.46), (.20, -.19, 1.05), .02, .08, "dark")
        m.ball((0, .30, 1.22), (.23, .18, .26), "hood2", 2); m.box((.10, .05, .08), (0, .40, 1.40), "yellow", None, .01)
        for x in (-.16, 0, .16): m.box((.08, .05, .11), (x, -.185, .97), "steel", None, .015)
    def head(m):
        m.box((.25, .25, .27), (0, 0, 1.65), "black", None, .05)
        m.ball((0, .03, 1.69), (.20, .21, .22), "hood", 2, None, False, lambda v: Vector((v.x, v.y if v.y > -.55 else -.55, v.z))); m.beam((0, .15, 1.78), (0, .30, 1.62), .14, .12, "hood", .3, .02)
        m.box((.24, .03, .16), (0, -.115, 1.64), "black", None, .02)
        for x in (-.062, .062): m.cyl((x, -.12, 1.67), (x, -.17, 1.67), .052, .045, "steel", 8); m.cyl((x, -.165, 1.67), (x, -.178, 1.67), .036, .032, "purple", 8)
        m.box((.20, .04, .09), (0, -.13, 1.56), "hood2", None, .02)
    person("Thief", "hood", "hood2", "black", "black", torso, head)

def drone():
    """0,9 m; pivot ortada. Pervaneler ayrı parçadır, Unity'de döner."""
    m = Model("SupportDrone", 1.3); m.part("Body", (0, 0, 0))
    m.ball((0, 0, .02), (.24, .28, .15), "paint", 2); m.box((.30, .36, .06), (0, 0, -.02), "rust", None, .02); m.box((.20, .22, .08), (0, .02, .14), "steel", None, .025)
    m.cyl((0, -.22, .01), (0, -.31, .01), .13, .12, "dark", 12); m.cyl((0, -.30, .01), (0, -.325, .01), .09, .075, "cyan", 12)
    m.box((.16, .05, .05), (0, -.24, .13), "yellow", None, .01); m.box((.06, .025, .14), (0, .06, .19), "white", None, .005); m.box((.14, .025, .055), (0, .06, .20), "red", None, .005)
    for x in (-.09, .09): m.cyl((x, .02, -.1), (x, -.06, -.22), .02, .015, "steel", 6)
    m.cyl((0, -.08, -.08), (0, -.08, -.16), .05, .035, "cyan", 8)
    for i, (sx, sy) in enumerate(((1, -1), (-1, -1), (1, 1), (-1, 1))):
        c = Vector((.36 * sx, .30 * sy, .06)); m.part(f"Arm{i}", c)
        m.beam(Vector((.14 * sx, .12 * sy, .03)), c, .05, .05, "rust")
        for k in range(10):
            a, b = (2 * math.pi * (k + j) / 10 for j in (0, 1)); ring = lambda t: c + Vector((math.cos(t) * .17, math.sin(t) * .17, 0)); m.cyl(ring(a), ring(b), .02, .02, "dark", 5)
        m.cyl(c - Vector((0, 0, .05)), c + Vector((0, 0, .03)), .04, .035, "steel", 8)
        m.part(f"Rotor{i}", c + Vector((0, 0, .04))); m.box((.29, .045, .012), c + Vector((0, 0, .045)), "white", None, 0); m.box((.045, .29, .012), c + Vector((0, 0, .045)), "white", None, 0)
    finish(m, 1024)

def firefly():
    """0,45 m; pivot ortada. LampTail'in rengini FlockAgent verir."""
    m = Model("Firefly", 1.5); m.part("LampTail", (0, 0, 0)); m.ball((0, .10, 0), (.15, .19, .14), "lamp", 2)
    m.part("Body", (0, 0, 0)); m.ball((0, -.10, .02), (.10, .11, .10), "dark", 1); m.ball((0, -.21, .03), (.08, .07, .07), "copper", 1)
    for s in (-1, 1):
        m.ball((s * .05, -.26, .05), (.03,) * 3, "white", 1); m.beam((s * .03, -.25, .08), (s * .09, -.34, .17), .012, .012, "dark", 1, 0)
    for side, s in (("L", 1), ("R", -1)):                       # kanatlar ayrı parça: Unity'de WingFlap çırpar
        m.part("Wing" + side, (s * .05, -.04, .11))
        m.box((.40, .17, .012), (s * .25, -.01, .11), "wing", Matrix.Rotation(s * .25, 3, "Z"), 0, .9); m.box((.24, .12, .012), (s * .17, .12, .105), "wing", Matrix.Rotation(s * .7, 3, "Z"), 0)
    finish(m, 256)

ALL = {"Technician": technician, "Thief": thief, "SupportDrone": drone, "Firefly": firefly}
for name in os.environ.get("MODELS", ",".join(ALL)).split(","):
    start(); ALL[name]()
