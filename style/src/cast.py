"""生成 4 个角色的设定图（style/cast/<id>.png）。

用法：zcode-python -B -X utf8 style/src/cast.py [角色 id ...]
不写 id 就全部生成。另存一张 style/samples/cast_front.png（正面区块放大 2 倍）供人检查。

设定图的排法和 pixelkit.cast 的约定一致：每个朝向一个区块（front、side、back 从左到右），
区块里一行一种姿势（顺序同 style.json 的 poses），一列一种表情（顺序同 faces）。
人物是 Q 版：头大身体小，站姿约 66 像素高，脚底在格子的 y=106。
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools"))

import pixelkit as pk  # noqa: E402
from PIL import Image, ImageDraw  # noqa: E402
from surface import bevel, stroke

CELL_W, CELL_H = 72, 112
BLOCK_COL = {"front": 0, "side": 8, "back": 16}
CX = 36            # 身体中轴
FEET = 106         # 脚底
TOP = 38           # 头顶


def _line(d: ImageDraw.ImageDraw, a, b, color: int, width: int) -> None:
    d.line([a, b], fill=color, width=width)


def _limb(d: ImageDraw.ImageDraw, a, b, fill: int, ink: int, hand: int, width: int = 5) -> None:
    """一条手臂：先画墨色的粗线当描边，再画衣袖，末端一只手。"""
    _line(d, a, b, ink, width + 2)
    _line(d, a, b, fill, width)
    hx, hy = b
    d.rectangle([hx - 3, hy - 3, hx + 3, hy + 3], fill=ink)
    d.rectangle([hx - 2, hy - 2, hx + 2, hy + 2], fill=hand)


def _face_front(d: ImageDraw.ImageDraw, face: str, ink: int, white: int, skin_sh: int, hx: int, hy: int) -> None:
    lx, rx, ey, my = 29 + hx, 43 + hx, 55 + hy, 63 + hy
    cx = CX + hx
    if face == "neutral":
        d.rectangle([lx - 1, ey - 1, lx + 1, ey + 1], fill=ink)
        d.rectangle([rx - 1, ey - 1, rx + 1, ey + 1], fill=ink)
        _line(d, (lx + 3, my), (rx - 3, my), ink, 1)
    elif face == "curious":
        for ex in (lx, rx):
            d.rectangle([ex - 1, ey - 1, ex + 1, ey + 1], fill=ink)
            d.point((ex - 1, ey - 1), fill=white)
            _line(d, (ex - 2, ey - 4), (ex + 2, ey - 5), ink, 1)
        d.ellipse([cx - 2, my - 2, cx + 2, my + 1], outline=ink, fill=skin_sh)
    elif face == "focus":
        _line(d, (lx - 2, ey - 5), (lx + 2, ey - 3), ink, 1)
        _line(d, (rx + 2, ey - 5), (rx - 2, ey - 3), ink, 1)
        d.rectangle([lx - 1, ey - 1, lx + 1, ey], fill=ink)
        d.rectangle([rx - 1, ey - 1, rx + 1, ey], fill=ink)
        _line(d, (cx - 3, my), (cx + 3, my), ink, 1)
    elif face == "worry":
        _line(d, (lx - 2, ey - 3), (lx + 2, ey - 5), ink, 1)
        _line(d, (rx + 2, ey - 3), (rx - 2, ey - 5), ink, 1)
        d.rectangle([lx - 1, ey - 1, lx, ey + 1], fill=ink)
        d.rectangle([rx, ey - 1, rx + 1, ey + 1], fill=ink)
        d.line([(cx - 4, my), (cx - 2, my + 1), (cx, my), (cx + 2, my + 1), (cx + 4, my)], fill=ink)
    elif face == "surprise":
        for ex in (lx, rx):
            d.ellipse([ex - 3, ey - 3, ex + 3, ey + 3], outline=ink, fill=white)
            d.rectangle([ex - 1, ey - 1, ex + 1, ey + 1], fill=ink)
        d.ellipse([cx - 3, my - 2, cx + 3, my + 3], outline=ink, fill=skin_sh)
    elif face == "proud":
        for ex in (lx, rx):
            d.line([(ex - 2, ey), (ex, ey - 2), (ex + 2, ey)], fill=ink)
        d.line([(cx - 4, my - 1), (cx - 2, my + 1), (cx + 2, my + 1), (cx + 4, my - 1)], fill=ink)
        d.rectangle([lx - 4, my - 3, lx - 3, my - 2], fill=skin_sh)
        d.rectangle([rx + 3, my - 3, rx + 4, my - 2], fill=skin_sh)
    elif face == "regret":
        d.line([(lx - 2, ey - 2), (lx + 1, ey), (lx - 2, ey + 2)], fill=ink)
        d.line([(rx + 2, ey - 2), (rx - 1, ey), (rx + 2, ey + 2)], fill=ink)
        d.line([(cx - 4, my + 1), (cx - 2, my), (cx, my + 1), (cx + 2, my), (cx + 4, my + 1)], fill=ink)
    elif face == "tired":
        for ex in (lx, rx):
            _line(d, (ex - 2, ey), (ex + 1, ey), ink, 1)
            d.point((ex, ey + 1), fill=ink)
            _line(d, (ex - 2, ey + 2), (ex + 1, ey + 2), skin_sh, 1)
        _line(d, (cx - 2, my + 1), (cx + 2, my + 1), ink, 1)
    d.rectangle([cx - 1, ey + 4, cx, ey + 5], fill=skin_sh)   # 鼻子


def _face_side(d: ImageDraw.ImageDraw, face: str, ink: int, white: int, skin: int, skin_sh: int, hx: int, hy: int) -> None:
    ex, ey, my = 44 + hx, 55 + hy, 63 + hy
    d.polygon([(50 + hx, 56 + hy), (52 + hx, 57 + hy), (55 + hx, 59 + hy),
               (53 + hx, 61 + hy), (50 + hx, 61 + hy)], fill=skin)
    d.line([(51 + hx, 57 + hy), (55 + hx, 59 + hy), (53 + hx, 61 + hy)], fill=ink)
    if face == "neutral":
        d.rectangle([ex - 1, ey - 1, ex + 1, ey + 1], fill=ink)
        _line(d, (ex + 2, my), (ex + 5, my), ink, 1)
    elif face == "curious":
        d.rectangle([ex - 1, ey - 1, ex + 1, ey + 1], fill=ink)
        d.point((ex - 1, ey - 1), fill=white)
        _line(d, (ex - 2, ey - 4), (ex + 2, ey - 5), ink, 1)
        d.ellipse([ex + 2, my - 2, ex + 5, my + 1], outline=ink, fill=skin_sh)
    elif face == "focus":
        _line(d, (ex - 2, ey - 5), (ex + 2, ey - 3), ink, 1)
        d.rectangle([ex - 1, ey - 1, ex + 1, ey], fill=ink)
        _line(d, (ex, my), (ex + 5, my), ink, 1)
    elif face == "worry":
        _line(d, (ex - 2, ey - 3), (ex + 2, ey - 5), ink, 1)
        d.rectangle([ex - 1, ey - 1, ex, ey + 1], fill=ink)
        d.line([(ex, my), (ex + 2, my + 1), (ex + 4, my)], fill=ink)
    elif face == "surprise":
        d.ellipse([ex - 3, ey - 3, ex + 3, ey + 3], outline=ink, fill=white)
        d.rectangle([ex - 1, ey - 1, ex + 1, ey + 1], fill=ink)
        d.ellipse([ex + 1, my - 2, ex + 6, my + 3], outline=ink, fill=skin_sh)
    elif face == "proud":
        d.line([(ex - 2, ey), (ex, ey - 2), (ex + 2, ey)], fill=ink)
        d.line([(ex, my - 1), (ex + 2, my + 1), (ex + 5, my - 1)], fill=ink)
    elif face == "regret":
        d.line([(ex - 2, ey - 2), (ex + 1, ey), (ex - 2, ey + 2)], fill=ink)
        d.line([(ex, my + 1), (ex + 2, my), (ex + 4, my + 1)], fill=ink)
    elif face == "tired":
        _line(d, (ex - 2, ey), (ex + 1, ey), ink, 1)
        d.point((ex, ey + 1), fill=ink)
        _line(d, (ex - 2, ey + 2), (ex + 1, ey + 2), skin_sh, 1)
        _line(d, (ex + 1, my + 1), (ex + 5, my + 1), ink, 1)


def _hair(d: ImageDraw.ImageDraw, look: dict, facing: str, c: dict, hx: int, hy: int) -> None:
    """画头发。hx、hy 是头相对默认位置的偏移。"""
    style, hair, ink = look.get("hair", "short"), c[look.get("hairColor", "hair_brn")], c["ink"]
    skin = c[look.get("skin", "skin")]
    if style == "bald" and facing == "front" and not look.get("baldFront"):
        pass                                                  # 秃顶：正面什么都不画
    if style == "short":
        d.ellipse([20 + hx, 36 + hy, 52 + hx, 56 + hy], fill=hair)
        if facing == "front":
            pts = [(21, 46), (25, 51), (29, 46), (33, 52), (37, 47), (41, 52), (45, 46), (49, 50), (51, 46), (51, 42), (21, 42)]
            d.polygon([(x + hx, y + hy) for x, y in pts], fill=hair)
            for a, b in (((21, 46), (25, 51)), ((25, 51), (29, 46)), ((29, 46), (33, 52)), ((33, 52), (37, 47)),
                         ((37, 47), (41, 52)), ((41, 52), (45, 46)), ((45, 46), (49, 50)), ((49, 50), (51, 46))):
                _line(d, (a[0] + hx, a[1] + hy), (b[0] + hx, b[1] + hy), ink, 1)
            d.rectangle([21 + hx, 46 + hy, 23 + hx, 55 + hy], fill=hair)
            d.rectangle([48 + hx, 46 + hy, 50 + hx, 55 + hy], fill=hair)
        elif facing == "side":
            d.polygon([(20 + hx, 40 + hy), (44 + hx, 40 + hy), (40 + hx, 50 + hy), (30 + hx, 52 + hy),
                       (24 + hx, 62 + hy), (20 + hx, 62 + hy)], fill=hair)
            d.line([(44 + hx, 40 + hy), (40 + hx, 50 + hy), (30 + hx, 52 + hy), (24 + hx, 62 + hy)], fill=ink)
        else:
            d.ellipse([20 + hx, 36 + hy, 52 + hx, 64 + hy], fill=hair)
    elif style == "bald":
        if facing == "front":
            d.rectangle([20 + hx, 46 + hy, 23 + hx, 60 + hy], fill=hair)
            d.rectangle([48 + hx, 46 + hy, 51 + hx, 60 + hy], fill=hair)
            _line(d, (23 + hx, 46 + hy), (23 + hx, 60 + hy), ink, 1)
            _line(d, (48 + hx, 46 + hy), (48 + hx, 60 + hy), ink, 1)
        elif facing == "side":
            d.rectangle([20 + hx, 44 + hy, 27 + hx, 66 + hy], fill=hair)
            _line(d, (27 + hx, 44 + hy), (27 + hx, 66 + hy), ink, 1)
        else:
            d.pieslice([20 + hx, 38 + hy, 52 + hx, 70 + hy], 0, 180, fill=hair)
            d.rectangle([20 + hx, 52 + hy, 24 + hx, 64 + hy], fill=hair)
            d.rectangle([48 + hx, 52 + hy, 52 + hx, 64 + hy], fill=hair)
    elif style == "ponytail":
        d.ellipse([20 + hx, 36 + hy, 52 + hx, 56 + hy], fill=hair)
        if facing == "front":
            pts = [(21, 46), (26, 50), (30, 45), (35, 50), (40, 45), (45, 50), (51, 46), (51, 42), (21, 42)]
            d.polygon([(x + hx, y + hy) for x, y in pts], fill=hair)
            for a, b in (((21, 46), (26, 50)), ((26, 50), (30, 45)), ((30, 45), (35, 50)), ((35, 50), (40, 45)),
                         ((40, 45), (45, 50)), ((45, 50), (51, 46))):
                _line(d, (a[0] + hx, a[1] + hy), (b[0] + hx, b[1] + hy), ink, 1)
            for x0 in (19, 48):                              # 两侧垂下来的长发
                d.rectangle([x0 + hx, 44 + hy, x0 + 4 + hx, 74 + hy], fill=hair)
                _line(d, (x0 + hx, 50 + hy), (x0 + hx, 74 + hy), ink, 1)
                _line(d, (x0 + 4 + hx, 50 + hy), (x0 + 4 + hx, 74 + hy), ink, 1)
        elif facing == "side":
            d.polygon([(19 + hx, 40 + hy), (45 + hx, 40 + hy), (42 + hx, 50 + hy), (30 + hx, 52 + hy),
                       (26 + hx, 64 + hy), (19 + hx, 64 + hy)], fill=hair)
            d.polygon([(20 + hx, 44 + hy), (13 + hx, 54 + hy), (14 + hx, 70 + hy), (21 + hx, 66 + hy), (23 + hx, 52 + hy)], fill=hair)
            d.line([(20 + hx, 44 + hy), (13 + hx, 54 + hy), (14 + hx, 70 + hy), (21 + hx, 66 + hy)], fill=ink)
            d.rectangle([19 + hx, 44 + hy, 23 + hx, 76 + hy], fill=hair)
        else:
            d.ellipse([20 + hx, 36 + hy, 52 + hx, 66 + hy], fill=hair)
            d.polygon([(33 + hx, 60 + hy), (39 + hx, 60 + hy), (41 + hx, 84 + hy), (36 + hx, 90 + hy), (31 + hx, 84 + hy)], fill=hair)
            d.line([(33 + hx, 60 + hy), (31 + hx, 84 + hy), (36 + hx, 90 + hy), (41 + hx, 84 + hy), (39 + hx, 60 + hy)], fill=ink)


def person(kit: pk.Kit, look: dict, facing: str, pose: str, face: str) -> Image.Image:
    c = {name: kit.color(name) for name in
         ("ink", "white", "paper_sh", "skin", "skin_sh", "hair_blk", "hair_brn", "gold")}
    skin = c[look.get("skin", "skin")]
    top, top_sh, bottom = kit.color(look["top"]), kit.color(look["topSh"]), kit.color(look["bottom"])
    ink, white = c["ink"], c["white"]
    im = kit.new_image(CELL_W, CELL_H, fill="key")
    d = ImageDraw.Draw(im)

    build = look.get("build", "normal")
    spread = {"stocky": 4, "normal": 0, "slim": -2}.get(build, 0)
    hx, hy = 0, 0                      # 头的偏移
    crouch = pose == "crouch"
    if crouch:
        hx, hy = 0, 12
    elif pose == "bend":
        hx, hy = 5, 9

    # ---------- 腿 ----------
    feet = FEET
    if pose == "sit":
        d.rectangle([24, 89, 48, 97], fill=ink)
        d.rectangle([25, 89, 47, 96], fill=bottom)
        for x0 in (27, 39):
            d.rectangle([x0 - 1, 96, x0 + 8, 106], fill=ink)
            d.rectangle([x0, 96, x0 + 7, 105], fill=bottom)
        d.rectangle([25, 104, 36, 107], fill=ink)
        d.rectangle([38, 104, 49, 107], fill=ink)
    elif crouch:
        d.rectangle([22, 92, 50, 100], fill=ink)
        d.rectangle([23, 92, 49, 99], fill=bottom)
        for x0 in (24, 41):
            d.rectangle([x0 - 1, 98, x0 + 8, 106], fill=ink)
            d.rectangle([x0, 98, x0 + 7, 105], fill=bottom)
        d.rectangle([21, 104, 33, 107], fill=ink)
        d.rectangle([40, 104, 52, 107], fill=ink)
    elif facing == "side":
        for x0 in (29, 37):
            d.rectangle([x0 - 1, 89, x0 + 8, 104], fill=ink)
            d.rectangle([x0, 89, x0 + 7, 104], fill=bottom)
        d.rectangle([27, 103, 38, 107], fill=ink)
        d.rectangle([36, 103, 48, 107], fill=ink)
    else:
        for x0 in (26 - spread, 38 + spread):
            d.rectangle([x0 - 1, 89, x0 + 8, 103], fill=ink)
            d.rectangle([x0, 89, x0 + 7, 103], fill=bottom)
        d.rectangle([23 - spread, 103, 35 - spread, 107], fill=ink)
        d.rectangle([37 + spread, 103, 49 + spread, 107], fill=ink)

    # ---------- 身体 ----------
    ty = 12 if crouch else 0                      # 蹲下时躯干整体下移
    if facing == "side":
        body = [(27, 70 + ty), (45, 70 + ty), (46, 91 + ty), (26, 91 + ty)]
    else:
        lean = 4 if pose == "bend" else 0
        body = [(22 - spread, 70 + ty), (50 + spread, 70 + ty), (47 + spread + lean, 91 + ty), (25 - spread + lean, 91 + ty)]
    d.polygon(body, fill=ink)
    inner = [(x, y + 1) for x, y in body]
    d.polygon([(inner[0][0] + 1, inner[0][1]), (inner[1][0] - 1, inner[1][1]), (inner[2][0] - 1, inner[2][1] - 1), (inner[3][0] + 1, inner[3][1] - 1)], fill=top)
    shade_x = body[3][0]
    d.polygon([(shade_x + 2, 72 + ty), (shade_x + 7, 72 + ty), (shade_x + 7, 89 + ty), (shade_x + 2, 89 + ty)], fill=top_sh)
    d.line([(shade_x + 9, 85 + ty), (shade_x + 12, 85 + ty),
            (shade_x + 14, 87 + ty), (shade_x + 17, 87 + ty)], fill=top_sh)
    if facing != "side":
        d.line([(CX - 4, 72 + ty), (CX - 2, 75 + ty), (CX + 2, 75 + ty),
                (CX + 4, 72 + ty)], fill=top_sh)
        if facing == "front" and look["top"] in ("shirt_gn", "shirt_rd"):
            d.line([(41, 78 + ty), (46, 78 + ty), (46, 82 + ty), (43, 83 + ty)], fill=top_sh)
        elif facing == "front":
            d.line([(34, 77 + ty), (34, 81 + ty)], fill=top_sh)
            d.line([(38, 77 + ty), (38, 79 + ty)], fill=top_sh)

    # ---------- 手臂 ----------
    ty2 = ty
    if pose == "point":
        if facing == "side":
            _limb(d, (40, 74 + ty2), (57, 70 + ty2), top, ink, skin)
        else:
            _limb(d, (23 - spread, 74 + ty2), (19 - spread, 90 + ty2), top, ink, skin)
            _limb(d, (49 + spread, 74 + ty2), (63 + spread, 68 + ty2), top, ink, skin)
    elif pose == "raise":
        if facing == "side":
            _limb(d, (32, 74 + ty2), (24, 46 + ty2), top, ink, skin)
            _limb(d, (40, 74 + ty2), (45, 90 + ty2), top, ink, skin)
        else:
            _limb(d, (23 - spread, 74 + ty2), (16 - spread, 46 + ty2), top, ink, skin)
            _limb(d, (49 + spread, 74 + ty2), (53 + spread, 90 + ty2), top, ink, skin)
    elif pose == "crouch":
        _limb(d, (23 - spread, 82), (20 - spread, 97), top, ink, skin)
        _limb(d, (49 + spread, 82), (52 + spread, 97), top, ink, skin)
    elif pose == "bend":
        _limb(d, (23 - spread, 76), (48, 98), top, ink, skin)
        _limb(d, (49 + spread, 76), (58 + spread, 94), top, ink, skin)
    elif pose == "sit":
        _limb(d, (23 - spread, 74), (31, 88), top, ink, skin)
        _limb(d, (49 + spread, 74), (41, 88), top, ink, skin)
    else:
        if facing == "side":
            _limb(d, (41, 74 + ty2), (46, 90 + ty2), top, ink, skin)
        else:
            _limb(d, (23 - spread, 74 + ty2), (19 - spread, 90 + ty2), top, ink, skin)
            _limb(d, (49 + spread, 74 + ty2), (53 + spread, 90 + ty2), top, ink, skin)

    # ---------- 头 ----------
    d.rectangle([33 + hx, 66 + hy, 39 + hx, 72 + hy], fill=skin)
    contour = [(27, 38), (46, 38), (50, 42), (51, 48), (51, 62), (47, 67),
               (42, 70), (30, 70), (25, 67), (21, 63), (21, 46), (23, 41)]
    d.polygon([(x + hx, y + hy) for x, y in contour], fill=skin, outline=ink)
    cheek = [(44, 54), (49, 52), (50, 60), (47, 65), (42, 68), (31, 68), (27, 65),
             (37, 66), (42, 64)]
    d.polygon([(x + hx, y + hy) for x, y in cheek], fill=c["skin_sh"])
    d.line([(26 + hx, 47 + hy), (26 + hx, 51 + hy), (24 + hx, 53 + hy)], fill=c["skin_sh"])
    _hair(d, look, facing, c, hx, hy)
    if facing != "back":
        if look.get("beard"):
            d.polygon([(24 + hx, 60 + hy), (48 + hx, 60 + hy), (46 + hx, 69 + hy), (36 + hx, 73 + hy), (26 + hx, 69 + hy)], fill=c["paper_sh"])
            d.line([(24 + hx, 60 + hy), (26 + hx, 69 + hy), (36 + hx, 73 + hy), (46 + hx, 69 + hy), (48 + hx, 60 + hy)], fill=ink)
        if look.get("mustache"):
            d.rectangle([31 + hx, 60 + hy, 41 + hx, 61 + hy], fill=c["hair_blk"])
        if facing == "front":
            _face_front(d, face, ink, white, c["skin_sh"], hx, hy)
        else:
            _face_side(d, face, ink, white, skin, c["skin_sh"], hx, hy)
        glasses = look.get("glasses", "none")
        if glasses == "round":
            for ex in ((29, 43) if facing == "front" else (44,)):
                d.ellipse([ex - 4 + hx, 51 + hy, ex + 4 + hx, 59 + hy], outline=ink)
            if facing == "front":
                _line(d, (33 + hx, 55 + hy), (39 + hx, 55 + hy), ink, 1)
            else:
                _line(d, (40 + hx, 55 + hy), (38 + hx, 55 + hy), ink, 1)
        elif glasses == "square":
            for ex in ((29, 43) if facing == "front" else (44,)):
                d.rectangle([ex - 4 + hx, 51 + hy, ex + 4 + hx, 59 + hy], outline=ink)
            if facing == "front":
                _line(d, (33 + hx, 55 + hy), (39 + hx, 55 + hy), ink, 1)
    # 胡子盖住了嘴：重画嘴
    if facing != "back" and (look.get("beard") or look.get("mustache")):
        my = 63 + hy
        if face in ("proud",):
            d.line([(32 + hx, my - 2), (34 + hx, my), (38 + hx, my), (40 + hx, my - 2)], fill=ink)
        elif face in ("surprise", "curious"):
            d.ellipse([34 + hx, my - 2, 38 + hx, my + 1], outline=ink, fill=c["skin_sh"])
        else:
            _line(d, (33 + hx, my), (39 + hx, my), ink, 1)
    hair = look["hairColor"]
    glint = {"hair_brn": "wood", "hair_blk": "hair_brn", "paper_sh": "white", "gold": "paper_sh"}[hair]
    for path in ([(24, 43), (28, 40), (36, 39), (41, 40)],
                 [(28, 45), (32, 43), (37, 42)],
                 [(45, 45), (47, 48), (47, 51)]):
        stroke(kit, im, hair, glint, [(x + hx, y + hy) for x, y in path])
    if look["hair"] == "ponytail" and facing == "back":
        stroke(kit, im, hair, glint, [(34 + hx, 67 + hy), (33 + hx, 81 + hy)])
    bevel(kit, im, (
        (look["top"], {"shirt_y": "gold", "shirt_gn": "led_grn", "shirt_rd": "dusk_or",
                       "shirt_bl": "sky_sh"}[look["top"]], look["topSh"]),
        (look["bottom"], "shirt_bl" if look["bottom"] == "denim" else "denim", "night"),
    ))
    return im


def build(kit: pk.Kit, who: str) -> Path:
    entry = kit.characters[who]
    look = entry.get("look", {})
    poses, faces = list(entry["poses"]), list(entry["faces"])
    facings = list(entry.get("facing") or ["front", "side", "back"])
    sheet = kit.new_image(CELL_W * 24, CELL_H * len(poses), fill="key")
    for facing in facings:
        col0 = BLOCK_COL[facing]
        for r, pose in enumerate(poses):
            for c, face in enumerate(faces):
                cell = person(kit, look, facing, pose, face)
                sheet.paste(cell, ((col0 + c) * CELL_W, r * CELL_H))
    out = ROOT / "style" / "cast" / f"{who}.png"
    kit.save_image(sheet, out, transparent="key")
    return out


def preview(kit: pk.Kit, who: str) -> Path:
    """正面区块放大 2 倍，给人检查用。"""
    sheet = kit.load_image(who)
    block = sheet.crop((0, 0, CELL_W * 8, CELL_H * len(kit.characters[who]["poses"])))
    block = block.resize((block.width * 2, block.height * 2), Image.Resampling.NEAREST)
    out = ROOT / "style" / "samples" / f"cast_{who}.png"
    kit.save_image(block, out, transparent="key")
    return out


def main(argv: list[str]) -> int:
    kit = pk.load()
    wanted = argv or list(kit.characters)
    for who in wanted:
        print("生成", build(kit, who).relative_to(ROOT), "预览", preview(kit, who).relative_to(ROOT))
    print("OK")
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
