"""Oda parçaları: duvar, zemin, kapı ve kasa. Hepsi yan yana dizilir; Unity'de RoomDresser dizer.
Seçmeli çalıştırma: MODELS=WallA,FloorRoom1 blender -b --python Art/scripts/rooms.py"""
import sys, os, math
sys.path.append(os.path.dirname(__file__))
from modelkit import *


def wall(name, kind):
    """5 m genişlik, 1 m kalınlık, 4 m yükseklik. Yüzeyi sade; kamera yukarıdan baktığı için üst kapak belirgin.
    A düz, B turuncu panelli, C ızgaralı ve lambalı, R baştan sona turuncu (iç bölmeler)."""
    m = Model(name, .3); m.part("Body", (0, 0, 0))
    m.box((5, .86, 3.86), (0, 0, 1.93), "rust" if kind == "R" else "wall", None, 0)
    m.box((5, .96, .35), (0, 0, .175), "dark", None, 0)
    m.box((5, 1.0, .25), (0, 0, 3.875), "rust" if kind in "BR" else "paint", None, .035)
    for s in (-1, 1):
        m.box((.06, .02, 3.4), (-2.47, s * .435, 2.05), "dark", None, 0)      # panel birleşim çizgisi
        if kind == "B": m.box((4.5, .06, 1.5), (.02, s * .44, 1.35), "rust", None, .04)
        if kind == "C":
            m.box((1.8, .06, 1.0), (-1.1, s * .45, 2.3), "dark", None, .03)
            for k in range(3): m.box((1.6, .05, .12), (-1.1, s * .48, 2.02 + k * .28), "steel", None, 0)
            m.box((1.4, .06, .12), (1.1, s * .46, 2.9), "cyan", None, .02)
    finish(m, 512)


def floor(name, w, d, size):
    """Tek parça oda zemini, üst yüzü tam 0'da. Bütün desen "ground" malzemesinden gelir."""
    m = Model(name, 1); m.part("Body", (0, 0, 0))
    m.box((w, d, .1), (0, 0, -.05), "ground", None, 0)
    finish(m, size)


def door(name, width, vault):
    """Kapı kanadı: kalınlık x, genişlik y (0,3 m kalın, 3 m yüksek)."""
    m = Model(name, .6); m.part("Body", (0, 0, 0)); h = width / 2
    m.box((.22, width - .14, 2.94), (0, 0, 1.5), "steel" if vault else "paint", None, .03)
    for y in (-h + .1, h - .1): m.box((.28, .2, 2.97), (0, y - .035 * (1 if y > 0 else -1), 1.5), "rust", None, .025)
    for z in (.1, 2.9): m.box((.30, width, .2), (0, 0, z), "rust", None, .025)
    for s in (-1, 1):
        if vault:
            for z in (.7, 1.5, 2.3): m.box((.05, width - .5, .12), (s * .125, 0, z), "dark", None, .015)
            for k in range(6):
                a = math.pi * k / 3; c = Vector((s * .17, 0, 1.5)); d = Vector((0, math.cos(a), math.sin(a)))
                m.beam(c, c + d * .42, .05, .05, "yellow"); m.ball(c + d * .42, (.06,) * 3, "steel", 1)
            m.cyl((s * .12, 0, 1.5), (s * .2, 0, 1.5), .13, .11, "dark", 10)
        else:
            m.box((.05, width * .7, .9), (s * .115, 0, 2.05), "dark", None, .02)
            for y in (-.8, 0, .8): m.box((.03, .5, .6), (s * .14, y, 2.05), "screen", None, .01)
            m.box((.04, width * .8, .28), (s * .12, 0, 1.0), "yellow", None, .01)
            for k in range(7): m.box((.045, .16, .36), (s * .121, -1.35 + k * .45, 1.0), "dark", Matrix.Rotation(.6, 3, "X"), 0)
            m.box((.10, .12, .5), (s * .15, h - .45, 1.45), "steel", None, .02)
    finish(m, 1024 if not vault else 512)


def vault_wall():
    """Kasa duvarı: 1 m genişlik, 0,5 m kalınlık, 3 m yükseklik."""
    m = Model("VaultWall", .6); m.part("Body", (0, 0, 0))
    m.box((1, .42, 2.9), (0, 0, 1.45), "rust", None, 0)
    m.box((1, .5, .14), (0, 0, 2.93), "copper", None, .025); m.box((1, .5, .2), (0, 0, .1), "dark", None, .025)
    for s in (-1, 1):
        m.box((.04, .02, 2.5), (-.48, s * .215, 1.55), "dark", None, 0)
    finish(m, 512)


ALL = {"DoorLeaf": lambda: door("DoorLeaf", 4, False), "VaultDoor": lambda: door("VaultDoor", 2, True), "VaultWall": vault_wall,
       "FloorCorridor": lambda: floor("FloorCorridor", 8, 4, 256)}
for k in "ABCR": ALL["Wall" + k] = lambda k=k: wall("Wall" + k, k)
for k in "12345": ALL["FloorRoom" + k] = lambda k=k: floor("FloorRoom" + k, 28, 28, 2048)
for name in os.environ.get("MODELS", ",".join(ALL)).split(","):
    start(); ALL[name]()
