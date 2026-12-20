# -*- coding: utf-8 -*-
"""12 张场景背景 + 8 张前景桌沿条带。全部用 pixelkit 画，限色调色板。

用法（在工程根目录）::

    zcode-python -B -X utf8 style/src/scenes.py
"""
from __future__ import annotations

import sys
import pathlib

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "tools"))

import pixelkit as pk  # noqa: E402
import numpy as np
from surface import bevel, stroke, timber

W, H = 360, 480
G = 448  # 地面线

kit = pk.load()


# Extra marks are painted only where the named surface is exposed.
SCENE_STROKES = {
    "newsstand_dusk": [
        ("dusk_pu", "dusk_or", [(0, 174), (46, 174), (58, 172), (105, 172)]),
        ("dusk_pu", "dusk_or", [(104, 211), (149, 211), (169, 208), (225, 208)]),
        ("night", "dusk_pu", [(43, 98), (88, 98), (109, 100), (152, 100)]),
        ("wood_sh", "wood", [(242, 359), (267, 359), (272, 357), (345, 357)]),
    ],
    "kitchen_day": [
        ("sky", "white", [(46, 123), (64, 105), (82, 105)]),
        ("sky", "sky_sh", [(62, 174), (78, 166), (101, 166), (117, 158)]),
        ("paper", "paper_sh", [(32, 368), (99, 368), (123, 367), (306, 367)]),
    ],
    "club_room": [
        ("paper_sh", "paper", [(12, 73), (24, 67), (169, 67), (187, 63), (256, 63)]),
        ("paper_sh", "paper", [(30, 278), (102, 278), (113, 275), (196, 275)]),
        ("night", "sky_sh", [(265, 126), (274, 126), (280, 120), (287, 129), (299, 121), (314, 121)]),
    ],
    "bedroom_night": [
        ("night", "sky_sh", [(230, 106), (235, 106)]),
        ("night", "sky_sh", [(296, 120), (301, 120)]),
        ("night", "sky_sh", [(244, 144), (246, 144), (246, 142)]),
        ("wood", "gold", [(46, 361), (91, 361), (104, 359), (183, 359)]),
    ],
    "mailbox_day": [
        ("sky", "white", [(6, 145), (29, 145), (36, 142), (59, 142)]),
        ("sky", "sky_sh", [(203, 194), (234, 194), (248, 190), (278, 190)]),
        ("shirt_gn", "shirt_gn_sh", [(22, 419), (65, 419), (77, 415), (126, 415)]),
    ],
    "surplus_shop": [
        ("paper_sh", "paper", [(30, 76), (105, 76), (115, 73), (220, 73)]),
        ("metal", "paper", [(285, 366), (295, 366), (297, 364), (334, 364)]),
        ("wood", "paper_sh", [(27, 393), (120, 393), (127, 392), (327, 392)]),
    ],
    "yard_sale": [
        ("metal", "paper_sh", [(39, 287), (42, 284), (139, 284)]),
        ("metal", "paper_sh", [(39, 318), (42, 315), (139, 315)]),
        ("sky", "white", [(245, 304), (254, 295), (265, 295)]),
        ("paper_sh", "paper", [(43, 371), (90, 371), (98, 368), (232, 368)]),
    ],
    "campus_lab": [
        ("paper", "paper_sh", [(22, 62), (133, 62), (149, 69), (347, 69)]),
        ("paper", "paper_sh", [(48, 72), (132, 72), (145, 79), (223, 79)]),
        ("metal", "white", [(24, 170), (24, 152), (28, 148), (52, 148)]),
    ],
    "parts_market": [
        ("wood_sh", "wood", [(8, 64), (65, 64), (81, 61), (143, 61)]),
        ("wood", "gold", [(23, 390), (86, 390), (95, 389), (331, 389)]),
        ("wood_sh", "wood", [(268, 333), (288, 333), (294, 331), (316, 331)]),
    ],
    "workbench": [
        ("paper", "paper_sh", [(96, 151), (148, 151), (148, 155), (205, 155)]),
        ("paper", "paper_sh", [(96, 166), (164, 166), (164, 162), (224, 162)]),
        ("wood", "gold", [(7, 347), (63, 347), (83, 345), (157, 345)]),
    ],
    "desk_wall": [
        ("sky", "white", [(255, 142), (274, 123), (284, 123)]),
        ("sky", "sky_sh", [(272, 195), (290, 195), (303, 188), (324, 188)]),
        ("wood", "gold", [(27, 362), (90, 362), (103, 360), (199, 360)]),
    ],
    "bedroom_dawn": [
        ("paper", "white", [(139, 171), (160, 171), (177, 168), (224, 168)]),
        ("paper", "white", [(141, 180), (170, 180), (181, 177), (220, 177)]),
        ("wood", "gold", [(139, 365), (164, 365), (178, 362), (240, 362)]),
    ],
}


def save_scene(im, name, foreground=False):
    bevel(kit, im, (
        ("wood", "gold", "wood_sh"),
        ("metal", "paper_sh", "metal_sh"),
        ("sky", "white", "sky_sh"),
    ))
    for material, color, path in SCENE_STROKES.get(name, ()):
        stroke(kit, im, material, color, path)
    timber(kit, im, (0, 420 if foreground else 326, W, 60 if foreground else 118), "wood", "wood_sh")
    timber(kit, im, (0, 432 if foreground else 334, W, 48 if foreground else 112), "wood_sh", "wood")
    kit.save_image(im, f"style/scenes/{name}.png", transparent="key" if foreground else None)


# ---------- 小工具 ----------

def band(im, y0, y1, color):
    """横向整条色带。"""
    kit.rect(im, (0, y0, W, y1 - y0), fill=color)


def hline(im, x0, x1, y, color="ink"):
    kit.line(im, [(x0, y), (x1, y)], color=color)


def vline(im, x, y0, y1, color="ink"):
    kit.line(im, [(x, y0), (x, y1)], color=color)


def glow(im, cx, cy, layers):
    """同心椭圆光晕，从大到小画。layers: [(rx, ry, color), ...]"""
    for rx, ry, color in layers:
        # Touch only the rim, keeping large areas and the light source solid.
        yy, xx = np.ogrid[:im.height, :im.width]
        distance = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
        spread = 6 / max(12, min(rx, ry))
        checker = ((xx + 2 * yy) % 5 == 0) & (distance < 1 + spread)
        sparse = ((xx + 3 * yy) % 11 == 0) & (distance < 1 + 1.55 * spread)
        rim = np.argwhere((distance > 1) & (checker | sparse))
        kit.points(im, [(int(x), int(y)) for y, x in rim], color=color)
        kit.ellipse(im, (cx - rx, cy - ry, rx * 2, ry * 2), fill=color)


def cloud(im, cx, cy):
    kit.ellipse(im, (cx - 26, cy - 6, 52, 20), fill="white")
    kit.ellipse(im, (cx - 6, cy - 14, 40, 18), fill="white")
    kit.ellipse(im, (cx - 40, cy + 2, 32, 12), fill="white")


def box(im, x, y, w, h, color, dividers=False, dots=None):
    """一只零件盒/纸箱。dots 是盒内小点 (颜色, [(x, y), ...])。"""
    kit.rect(im, (x, y, w, h), fill=color, outline="ink")
    hline(im, x + 2, x + w - 3, y + 1, "paper_sh")
    hline(im, x + 2, x + w - 3, y + h - 2, "wood_sh")
    if dividers:
        vline(im, x + w // 2, y, y + h)
        hline(im, x, x + w, y + h // 2)
    if dots:
        kit.points(im, dots[1], color=dots[0])


def books(im, x, y_bottom, specs):
    """一排书。specs: [(w, h, color), ...]，返回下一根 x。"""
    for w, h, color in specs:
        kit.rect(im, (x, y_bottom - h, w, h), fill=color, outline="ink")
        if w >= 6:
            hline(im, x + 2, x + w - 3, y_bottom - h + 3, "paper_sh")
            hline(im, x + 2, x + w - 3, y_bottom - 5, "wood_sh")
        x += w + 1
    return x


def bin_row(im, x, y_bottom, w, h, n, gap, colors, dividers=False, dots=False):
    """货架上的一排盒子。"""
    dot_colors = ["led_red", "gold", "led_grn", "metal_sh"]
    for i in range(n):
        color = colors[i % len(colors)]
        bx = x + i * (w + gap)
        by = y_bottom - h
        if dots and i % 2 == 0:
            pts = [(bx + 5 + (k % 3) * 7, by + 7 + (k // 3) * 7) for k in range(5)]
            box(im, bx, by, w, h, color, dots=(dot_colors[i % 4], pts))
        else:
            box(im, bx, by, w, h, color, dividers=dividers and i % 2 == 1)


def radio_box(im, x, y, w, h, body="wood", face="paper_sh"):
    """一台带旋钮和刻度的小电台。"""
    kit.rect(im, (x, y, w, h), fill=body, outline="ink")
    kit.rect(im, (x + 4, y + 4, w - 8, max(4, h - 14)), fill=face, outline="ink")
    kit.ellipse(im, (x + 6, y + h - 11, 7, 7), fill="gold", outline="ink")
    kit.ellipse(im, (x + 16, y + h - 11, 7, 7), fill="gold", outline="ink")
    dh = max(4, min(h - 14, 12))
    kit.rect(im, (x + w - 18, y + 6, 10, dh), fill="white", outline="ink")
    vline(im, x + w - 13, y + 8, y + 6 + dh - 1)
    for grille_y in range(y + 7, y + h - 15, 3):
        hline(im, x + 7, x + w - 23, grille_y, "metal_sh")


def machine(im, x, y, w, h, reels=2):
    """一台带卷盘和指示灯的机柜。"""
    kit.rect(im, (x, y, w, h), fill="metal", outline="ink")
    if reels == 2:
        r = min(30, w // 3)
        kit.ellipse(im, (x + 8, y + 10, r, r), fill="metal_sh", outline="ink")
        kit.ellipse(im, (x + 8 + r // 2 - 4, y + 10 + r // 2 - 4, 8, 8), fill="night")
        kit.ellipse(im, (x + 14 + r, y + 10, r, r), fill="metal_sh", outline="ink")
        kit.ellipse(im, (x + 14 + r + r // 2 - 4, y + 10 + r // 2 - 4, 8, 8), fill="night")
    elif reels == 1:
        r = 26
        kit.ellipse(im, (x + w // 2 - r // 2, y + 10, r, r), fill="metal_sh", outline="ink")
        kit.ellipse(im, (x + w // 2 - 4, y + 10 + r // 2 - 4, 8, 8), fill="night")
    py = y + 12 + min(30, w // 3) + 10
    n = max(3, (w - 20) // 12)
    for i in range(n):
        kit.rect(im, (x + 10 + i * 12, py, 7, 7), fill="metal_sh", outline="ink")
    led_colors = ["led_red", "led_grn"]
    ly = py + 16
    kit.points(im, [(x + 12 + i * 10, ly) for i in range(n)],
               color="led_red")
    kit.points(im, [(x + 17 + i * 10, ly) for i in range(n - 1) if i % 2 == 0],
               color="led_grn")
    for i in range(max(2, n // 2)):
        kit.line(im, [(x + 14 + i * 18, ly + 8), (x + 14 + i * 18, ly + 16)],
                 color="ink", width=1)
    # 中段：圆表盘和走纸卡槽
    kit.ellipse(im, (x + w // 2 - 12, py + 44, 24, 24), fill="metal_sh", outline="ink")
    kit.line(im, [(x + w // 2, py + 56), (x + w // 2 + 7, py + 50)], color="ink")
    kit.rect(im, (x + 10, py + 78, w - 20, 8), fill="night", outline="ink")
    for k in range(3):
        hline(im, x + 10, x + w - 10, y + h - 34 + k * 7, color="metal_sh")
    for sx, sy in ((x + 4, y + 5), (x + w - 5, y + 5),
                   (x + 4, y + h - 6), (x + w - 5, y + h - 6)):
        kit.points(im, [(sx, sy), (sx + 1, sy)], color="metal_sh")
        kit.points(im, [(sx, sy - 1)], color="white")


def reel_deck(im, x, y, w, h):
    """开盘磁带机：两只卷盘。"""
    kit.rect(im, (x, y, w, h), fill="wood_sh", outline="ink")
    r = h - 22
    kit.ellipse(im, (x + 8, y + 10, r, r), fill="metal", outline="ink")
    kit.ellipse(im, (x + 8 + r // 2 - 4, y + 10 + r // 2 - 4, 8, 8), fill="night")
    kit.ellipse(im, (x + w - 8 - r, y + 10, r, r), fill="metal", outline="ink")
    kit.ellipse(im, (x + w - 8 - r + r // 2 - 4, y + 10 + r // 2 - 4, 8, 8), fill="night")
    hline(im, x + 8 + r, x + w - 8 - r, y + 10 + r // 2)


def wall_lamp(im, cx, top, shade_color="metal"):
    """垂下来的吊灯。"""
    kit.rect(im, (cx - 1, top, 2, 26), fill="ink")
    y0 = top + 26
    glow(im, cx, y0 + 26, [(30, 12, "gold"), (16, 7, "paper")])
    kit.polygon(im, [(cx - 24, y0), (cx + 24, y0), (cx + 12, y0 + 18), (cx - 12, y0 + 18)],
                fill=shade_color, outline="ink")
    kit.rect(im, (cx - 2, y0 + 18, 4, 6), fill="gold", outline="ink")


# ======================================================================
# 背景 1：newsstand_dusk 街头报摊·黄昏
# ======================================================================

def newsstand_dusk():
    im = kit.new_image(W, H, fill="night")
    band(im, 0, 118, "night")
    band(im, 118, 252, "dusk_pu")
    band(im, 252, 344, "dusk_or")
    kit.points(im, [(24, 20), (52, 44), (88, 18), (120, 60), (150, 30), (200, 50),
                    (240, 26), (286, 66), (320, 40), (338, 84), (180, 86), (70, 92)],
               color="paper")
    # 远处楼群剪影
    kit.rect(im, (0, 316, 70, 132), fill="night_sh")
    kit.rect(im, (70, 350, 70, 98), fill="dusk_pu")
    kit.rect(im, (140, 300, 90, 148), fill="night_sh")
    kit.rect(im, (166, 258, 26, 24), fill="night_sh")       # 水塔
    kit.line(im, [(170, 282), (170, 300)], color="night_sh")
    kit.line(im, [(188, 282), (188, 300)], color="night_sh")
    kit.line(im, [(120, 300), (120, 284)], color="night_sh")  # 天线
    for wx, wy in [(8, 330), (24, 330), (40, 346), (8, 362), (40, 378), (24, 394),
                   (154, 316), (176, 316), (198, 316), (154, 340), (198, 356),
                   (176, 380), (154, 404), (78, 364), (100, 380), (120, 398)]:
        kit.rect(im, (wx, wy, 7, 9), fill="gold")
    # 路灯（先画光晕）
    glow(im, 60, 248, [(38, 28, "dusk_or"), (22, 16, "gold")])
    kit.rect(im, (58, 248, 4, 200), fill="metal_sh", outline="ink")
    kit.polygon(im, [(44, 240), (76, 240), (70, 232), (50, 232)], fill="ink")
    kit.rect(im, (50, 240, 20, 12), fill="gold", outline="ink")
    kit.rect(im, (52, 442, 16, 6), fill="ink")
    # 报摊亭（右侧）
    kit.rect(im, (232, 238, 124, 16), fill="shirt_rd", outline="ink")
    kit.rect(im, (246, 204, 96, 32), fill="white", outline="ink")
    kit.rect(im, (254, 212, 22, 16), fill="paper_sh", outline="ink")
    hline(im, 257, 273, 217)
    hline(im, 257, 269, 222)
    hline(im, 284, 324, 214)
    hline(im, 284, 316, 220)
    hline(im, 284, 324, 226)
    kit.rect(im, (240, 254, 112, 194), fill="wood", outline="ink")
    kit.rect(im, (248, 262, 96, 72), fill="night_sh", outline="ink")
    cover_colors = ["shirt_y", "shirt_bl", "shirt_rd", "gold", "shirt_gn"]
    for row, cy in enumerate((267, 301)):
        for col in range(5):
            cx = 251 + col * 18
            c = cover_colors[(col + row) % 5] if row else cover_colors[col]
            kit.rect(im, (cx, cy, 13, 30), fill=c, outline="ink")
            hline(im, cx + 2, cx + 11, cy + 6)
            kit.rect(im, (cx + 2, cy + 12, 9, 8), fill="white")
    kit.rect(im, (244, 334, 104, 10), fill="wood_sh", outline="ink")
    kit.rect(im, (252, 324, 26, 10), fill="white", outline="ink")
    kit.rect(im, (284, 326, 20, 8), fill="paper", outline="ink")
    kit.rect(im, (240, 344, 112, 104), fill="wood_sh", outline="ink")
    vline(im, 268, 348, 444)
    vline(im, 296, 348, 444)
    vline(im, 324, 348, 444)
    vline(im, 240, 254, 448)
    vline(im, 352, 254, 448)
    # 街面
    band(im, G, H, "night_sh")
    hline(im, 0, W, G)
    hline(im, 24, 70, 462, color="dusk_pu")
    hline(im, 110, 156, 462, color="dusk_pu")
    hline(im, 196, 242, 472, color="dusk_pu")
    kit.ellipse(im, (24, 444, 72, 10), fill="dusk_or")
    kit.check_image(im, label="newsstand_dusk")
    save_scene(im, "newsstand_dusk")


# ======================================================================
# 背景 2：kitchen_day 厨房·白天
# ======================================================================

def kitchen_day():
    im = kit.new_image(W, H, fill="paper")
    band(im, 260, H, "paper_sh")
    hline(im, 0, W, 260)
    # 窗户
    kit.rect(im, (32, 76, 108, 12), fill="shirt_rd", outline="ink")   # 窗帘盒
    kit.rect(im, (36, 84, 100, 132), fill="wood", outline="ink")
    kit.rect(im, (44, 92, 84, 116), fill="sky")
    kit.rect(im, (44, 160, 84, 24), fill="sky_sh")
    kit.rect(im, (44, 184, 84, 24), fill="paper")
    hline(im, 44, 128, 150)
    vline(im, 86, 92, 208)
    kit.polygon(im, [(36, 84), (52, 84), (46, 150), (36, 170)], fill="shirt_rd", outline="ink")
    kit.polygon(im, [(136, 84), (120, 84), (126, 150), (136, 170)], fill="shirt_rd", outline="ink")
    kit.rect(im, (32, 216, 108, 8), fill="wood", outline="ink")
    # 挂钟
    kit.ellipse(im, (148, 116, 24, 24), fill="white", outline="ink")
    kit.line(im, [(160, 128), (160, 120)], color="ink")
    kit.line(im, [(160, 128), (166, 128)], color="ink")
    # 吊柜
    kit.rect(im, (172, 64, 178, 100), fill="wood", outline="ink")
    vline(im, 261, 64, 164)
    kit.ellipse(im, (250, 108, 8, 8), fill="gold", outline="ink")
    kit.ellipse(im, (266, 108, 8, 8), fill="gold", outline="ink")
    # 灶台+水槽
    kit.rect(im, (168, 236, 186, 10), fill="metal", outline="ink")
    kit.rect(im, (172, 246, 178, 84), fill="wood", outline="ink")
    hline(im, 172, 350, 274)
    hline(im, 172, 350, 302)
    kit.rect(im, (182, 254, 6, 6), fill="gold", outline="ink")
    kit.rect(im, (182, 280, 6, 6), fill="gold", outline="ink")
    kit.rect(im, (182, 306, 6, 6), fill="gold", outline="ink")
    kit.rect(im, (282, 230, 52, 8), fill="metal_sh", outline="ink")
    kit.line(im, [(306, 230), (306, 220)], color="ink")
    hline(im, 300, 312, 220)
    # 餐桌（桌沿是前景）
    kit.rect(im, (24, 348, 312, 84), fill="paper", outline="ink")
    for sx in range(40, 320, 40):
        kit.rect(im, (sx, 349, 8, 82), fill="shirt_y")
    hline(im, 24, 336, 428)
    kit.rect(im, (36, 432, 8, 48), fill="wood", outline="ink")
    kit.rect(im, (316, 432, 8, 48), fill="wood", outline="ink")
    band(im, G, H, "wood_sh")
    kit.check_image(im, label="kitchen_day")
    save_scene(im, "kitchen_day")


# ======================================================================
# 背景 3：club_room 无线电俱乐部
# ======================================================================

def club_room():
    im = kit.new_image(W, H, fill="paper_sh")
    band(im, 0, 18, "paper")
    hline(im, 0, W, 18)
    # 吊灯
    wall_lamp(im, 180, 18)
    # 双层货架
    kit.rect(im, (28, 96, 6, 162), fill="wood", outline="ink")
    kit.rect(im, (326, 96, 6, 162), fill="wood", outline="ink")
    kit.rect(im, (28, 148, 304, 6), fill="wood", outline="ink")
    kit.rect(im, (28, 252, 304, 6), fill="wood", outline="ink")
    # 上层：电台一、电台二、开盘机、灯箱
    radio_box(im, 40, 104, 56, 44)
    kit.rect(im, (106, 108, 50, 40), fill="metal", outline="ink")
    kit.ellipse(im, (112, 114, 20, 20), fill="night_sh", outline="ink")
    kit.line(im, [(122, 124), (116, 118)], color="paper")
    kit.ellipse(im, (138, 120, 8, 8), fill="gold", outline="ink")
    kit.ellipse(im, (138, 132, 8, 8), fill="gold", outline="ink")
    reel_deck(im, 166, 96, 84, 52)
    kit.rect(im, (258, 104, 66, 44), fill="night", outline="ink")
    kit.points(im, [(264 + i * 10, 116) for i in range(6)], color="led_red")
    kit.points(im, [(269 + i * 10, 116) for i in range(5)], color="led_grn")
    for i in range(4):
        kit.line(im, [(268 + i * 14, 130), (268 + i * 14, 138)], color="ink")
    kit.rect(im, (266, 138, 22, 8), fill="metal", outline="ink")
    # 下层：书、零件盒、喇叭、罐子、示波器
    books(im, 40, 252, [(9, 30, "shirt_rd"), (9, 34, "shirt_gn"), (9, 28, "shirt_bl"),
                        (9, 32, "gold"), (9, 30, "shirt_y"), (9, 34, "denim")])
    kit.polygon(im, [(104, 252), (114, 252), (106, 222)], fill="shirt_rd", outline="ink")
    kit.rect(im, (130, 224, 56, 28), fill="gold", outline="ink")
    vline(im, 149, 224, 252)
    vline(im, 168, 224, 252)
    hline(im, 130, 186, 238)
    kit.rect(im, (196, 214, 40, 38), fill="paper_sh", outline="ink")
    kit.screentone(im, None, color="metal_sh", step=4, box=(200, 218, 32, 30))
    kit.rect(im, (248, 230, 20, 22), fill="sky_sh", outline="ink")
    kit.rect(im, (246, 226, 24, 6), fill="metal", outline="ink")
    kit.points(im, [(252, 240), (258, 244), (262, 238)], color="metal_sh")
    kit.rect(im, (276, 214, 52, 38), fill="wood", outline="ink")
    kit.rect(im, (282, 220, 26, 24), fill="led_grn", outline="ink")
    kit.line(im, [(284, 232), (290, 226), (296, 236), (304, 228)], color="night")
    kit.ellipse(im, (312, 226, 7, 7), fill="gold", outline="ink")
    kit.ellipse(im, (312, 240, 7, 7), fill="gold", outline="ink")
    # 长条桌（此图无前景文件，桌子画全）
    kit.rect(im, (28, 380, 304, 26), fill="wood", outline="ink")
    kit.rect(im, (32, 406, 296, 32), fill="wood_sh", outline="ink")
    kit.rect(im, (40, 438, 8, 42), fill="wood", outline="ink")
    kit.rect(im, (312, 438, 8, 42), fill="wood", outline="ink")
    radio_box(im, 60, 356, 44, 24)
    kit.rect(im, (140, 366, 30, 12), fill="white", outline="ink")
    kit.rect(im, (230, 362, 14, 18), fill="shirt_bl", outline="ink")
    kit.ellipse(im, (244, 366, 8, 8), fill=None, outline="ink")
    # 地面
    band(im, G, H, "wood_sh")
    hline(im, 0, W, G)
    hline(im, 0, W, 462, color="wood")
    hline(im, 0, W, 470, color="wood")
    kit.check_image(im, label="club_room")
    save_scene(im, "club_room")


# ======================================================================
# 背景 4：bedroom_night 卧室书桌·夜
# ======================================================================

def bedroom_night():
    im = kit.new_image(W, H, fill="dusk_pu")
    band(im, 0, 26, "night")
    hline(im, 0, W, 26)
    # 窗户：夜空和月亮
    kit.rect(im, (212, 58, 108, 6), fill="wood", outline="ink")
    kit.rect(im, (216, 64, 100, 124), fill="wood_sh", outline="ink")
    kit.rect(im, (224, 72, 84, 108), fill="night")
    kit.points(im, [(232, 84), (252, 76), (276, 96), (296, 80), (300, 120),
                    (236, 130), (258, 150), (288, 140)], color="paper")
    kit.ellipse(im, (272, 88, 26, 26), fill="white")
    kit.ellipse(im, (266, 84, 22, 22), fill="night")
    vline(im, 266, 72, 180)
    hline(im, 224, 308, 126)
    kit.polygon(im, [(216, 64), (234, 64), (228, 130), (216, 150)], fill="dusk_pu", outline="ink")
    kit.polygon(im, [(316, 64), (298, 64), (304, 130), (316, 150)], fill="dusk_pu", outline="ink")
    # 海报
    kit.rect(im, (44, 108, 72, 84), fill="paper_sh", outline="ink")
    glow(im, 80, 136, [(12, 12, "gold")])
    for dx, dy in [(-16, -4), (16, -4), (-12, -12), (12, -12), (0, -18)]:
        kit.line(im, [(80 + dx // 2, 136 + dy // 2), (80 + dx, 136 + dy)], color="dusk_or")
    kit.polygon(im, [(48, 186), (80, 152), (112, 186)], fill="dusk_pu", outline="ink")
    # 床（右侧）
    kit.rect(im, (244, 246, 108, 36), fill="wood", outline="ink")
    kit.rounded_rect(im, (252, 276, 44, 24), radius=6, fill="white", outline="ink")
    kit.rect(im, (240, 296, 112, 144), fill="denim", outline="ink")
    kit.rect(im, (240, 296, 112, 14), fill="paper_sh")
    hline(im, 240, 352, 310)
    hline(im, 240, 352, 344, color="denim_sh")
    hline(im, 240, 352, 380, color="denim_sh")
    hline(im, 240, 352, 414, color="denim_sh")
    # 书桌（桌沿是前景）
    kit.rect(im, (20, 334, 320, 92), fill="wood", outline="ink")
    hline(im, 20, 340, 366, color="wood_sh")
    hline(im, 20, 340, 398, color="wood_sh")
    kit.ellipse(im, (288, 388, 12, 6), fill=None, outline="wood_sh")
    # 台灯（亮着）：光晕 -> 灯体
    glow(im, 116, 310, [(44, 32, "dusk_or"), (26, 20, "gold"), (12, 9, "paper")])
    glow(im, 116, 366, [(60, 13, "dusk_or"), (36, 8, "gold"), (16, 4, "paper")])
    kit.ellipse(im, (74, 344, 26, 8), fill="metal_sh", outline="ink")
    kit.line(im, [(87, 346), (87, 312)], color="ink", width=2)
    kit.line(im, [(87, 312), (110, 298)], color="ink", width=2)
    kit.polygon(im, [(100, 286), (132, 286), (124, 306), (108, 306)], fill="gold", outline="ink")
    # 闹钟（书桌左角）
    kit.rect(im, (30, 316, 26, 16), fill="metal", outline="ink")
    kit.ellipse(im, (33, 310, 8, 6), fill="gold", outline="ink")
    kit.ellipse(im, (45, 310, 8, 6), fill="gold", outline="ink")
    kit.rect(im, (34, 319, 18, 10), fill="white", outline="ink")
    kit.line(im, [(43, 324), (43, 320)], color="ink")
    band(im, G, H, "night_sh")
    hline(im, 0, W, G)
    kit.check_image(im, label="bedroom_night")
    save_scene(im, "bedroom_night")


# ======================================================================
# 背景 5：mailbox_day 街边邮筒·白天
# ======================================================================

def mailbox_day():
    im = kit.new_image(W, H, fill="sky")
    band(im, 0, 150, "sky")
    band(im, 150, 240, "sky_sh")
    band(im, 240, 404, "paper")
    cloud(im, 60, 86)
    cloud(im, 256, 140)
    # 栅栏和草地
    hline(im, 0, 190, 352)
    hline(im, 0, 190, 376)
    for px in (16, 66, 116, 166):
        kit.rect(im, (px, 352, 7, 52), fill="wood", outline="ink")
    kit.rect(im, (0, 352, 190, 5), fill="wood", outline="ink")
    kit.rect(im, (0, 374, 190, 5), fill="wood", outline="ink")
    # 树
    kit.rect(im, (208, 336, 8, 68), fill="hair_brn", outline="ink")
    kit.ellipse(im, (188, 300, 48, 44), fill="shirt_gn", outline="ink")
    kit.ellipse(im, (196, 316, 32, 24), fill="shirt_gn_sh")
    band(im, 404, H, "shirt_gn")
    kit.points(im, [(20, 428), (44, 436), (92, 424), (130, 438), (168, 428),
                    (206, 434), (246, 426), (330, 436), (352, 428)], color="shirt_gn_sh")
    # 邮筒（右侧）
    kit.rect(im, (300, 396, 10, 52), fill="wood", outline="ink")
    kit.ellipse(im, (276, 314, 58, 44), fill="shirt_bl", outline="ink")
    kit.rect(im, (276, 336, 58, 60), fill="shirt_bl", outline="ink")
    kit.rect(im, (284, 344, 42, 44), fill="shirt_bl", outline="ink")
    kit.rect(im, (302, 360, 8, 8), fill="metal", outline="ink")
    kit.rect(im, (334, 320, 4, 20), fill="shirt_rd", outline="ink")
    kit.polygon(im, [(338, 318), (350, 326), (338, 332)], fill="shirt_rd", outline="ink")
    kit.ellipse(im, (276, 442, 58, 8), fill="shirt_gn_sh")
    # 人行道
    band(im, G, H, "paper_sh")
    hline(im, 0, W, G)
    for jx in (72, 144, 216, 288):
        vline(im, jx, G, H)
    kit.points(im, [(30, 462), (110, 470), (190, 464), (262, 472), (330, 462)], color="paper")
    kit.check_image(im, label="mailbox_day")
    save_scene(im, "mailbox_day")


# ======================================================================
# 背景 6：surplus_shop 处理品商店
# ======================================================================

def surplus_shop():
    im = kit.new_image(W, H, fill="paper_sh")
    band(im, 0, 22, "paper")
    hline(im, 0, W, 22)
    # 吊灯泡
    kit.rect(im, (177, 22, 2, 40), fill="ink")
    glow(im, 178, 70, [(24, 18, "paper"), (10, 9, "white")])
    kit.ellipse(im, (170, 62, 16, 18), fill="gold", outline="ink")
    # 货架
    kit.rect(im, (20, 84, 6, 356), fill="wood", outline="ink")
    kit.rect(im, (334, 84, 6, 356), fill="wood", outline="ink")
    for by in (148, 222, 296, 370):
        kit.rect(im, (20, by, 320, 6), fill="wood", outline="ink")
    bin_row(im, 32, 148, 26, 40, 10, 4, ["wood", "gold", "shirt_bl", "shirt_y", "metal", "shirt_gn"],
            dividers=True, dots=True)
    bin_row(im, 32, 222, 40, 40, 7, 4, ["wood", "wood_sh", "gold", "shirt_gn", "denim", "metal", "shirt_rd"],
            dots=True)
    bin_row(im, 32, 296, 22, 34, 12, 4, ["shirt_y", "metal", "shirt_gn", "gold", "shirt_bl", "wood"],
            dividers=True)
    # 最下层：大杂烩
    kit.rect(im, (32, 346, 52, 24), fill="wood_sh", outline="ink")
    hline(im, 32, 84, 358)
    kit.rect(im, (88, 338, 40, 32), fill="shirt_gn", outline="ink")
    kit.rect(im, (132, 344, 60, 26), fill="denim", outline="ink")
    kit.rect(im, (152, 350, 20, 10), fill="paper", outline="ink")
    radio_box(im, 200, 338, 44, 32)
    kit.rect(im, (252, 342, 20, 28), fill="sky_sh", outline="ink")
    kit.rect(im, (250, 338, 24, 6), fill="metal", outline="ink")
    kit.rect(im, (306, 332, 28, 38), fill="wood_sh", outline="ink")
    kit.rect(im, (311, 338, 18, 20), fill="sky_sh", outline="ink")
    # 收银机（画在柜台板之前，压出柜面）
    kit.rect(im, (282, 344, 58, 44), fill="metal", outline="ink")
    kit.rect(im, (296, 350, 30, 10), fill="night", outline="ink")
    kit.points(im, [(300, 355), (306, 355), (312, 355), (318, 355)], color="led_grn")
    for r in range(2):
        for c in range(4):
            kit.rect(im, (288 + c * 12, 366 + r * 11, 8, 7), fill="metal_sh", outline="ink")
    # 柜台面（前沿是前景）
    kit.rect(im, (16, 388, 328, 30), fill="wood", outline="ink")
    hline(im, 16, 344, 398, color="wood_sh")
    hline(im, 16, 344, 408, color="wood_sh")
    band(im, 446, H, "wood_sh")   # 柜台旁露出的一线地板
    kit.check_image(im, label="surplus_shop")
    save_scene(im, "surplus_shop")


# ======================================================================
# 背景 7：yard_sale 车库甩卖
# ======================================================================

def yard_sale():
    im = kit.new_image(W, H, fill="paper")
    band(im, 0, 110, "sky")
    band(im, 110, 190, "sky_sh")
    band(im, 190, 330, "paper")
    cloud(im, 70, 60)
    cloud(im, 286, 116)
    # 屋顶和墙
    kit.polygon(im, [(0, 206), (W, 178), (W, 202), (0, 232)], fill="wood", outline="ink")
    kit.rect(im, (0, 232, W, 10), fill="wood_sh", outline="ink")
    band(im, 242, 410, "paper")
    for sy in range(256, 404, 14):
        hline(im, 0, W, sy, color="paper_sh")
    # 车库门
    kit.rect(im, (20, 264, 140, 6), fill="metal_sh", outline="ink")
    kit.rect(im, (24, 270, 132, 178), fill="metal", outline="ink")
    hline(im, 24, 156, 314)
    hline(im, 24, 156, 358)
    hline(im, 24, 156, 402)
    vline(im, 90, 270, 448)
    kit.rect(im, (70, 414, 12, 6), fill="metal_sh", outline="ink")
    kit.rect(im, (100, 414, 12, 6), fill="metal_sh", outline="ink")
    # 小彩旗
    hline(im, 24, 156, 260)
    flag_colors = ["shirt_y", "shirt_rd", "shirt_bl", "shirt_gn"]
    for i, fx in enumerate(range(30, 150, 16)):
        kit.polygon(im, [(fx, 260), (fx + 12, 260), (fx + 6, 274)],
                    fill=flag_colors[i % 4], outline="ink")
    # 窗户和花箱
    kit.rect(im, (228, 280, 8, 68), fill="shirt_gn", outline="ink")
    kit.rect(im, (308, 280, 8, 68), fill="shirt_gn", outline="ink")
    kit.rect(im, (236, 280, 72, 68), fill="wood", outline="ink")
    kit.rect(im, (244, 288, 56, 52), fill="sky")
    kit.rect(im, (244, 318, 56, 22), fill="paper")
    vline(im, 272, 288, 340)
    hline(im, 244, 300, 314)
    kit.rect(im, (232, 348, 80, 6), fill="wood", outline="ink")
    kit.rect(im, (236, 354, 72, 12), fill="wood_sh", outline="ink")
    kit.points(im, [(244, 352), (256, 350), (268, 352), (280, 350), (292, 352), (304, 350)],
               color="shirt_rd")
    kit.points(im, [(250, 351), (262, 351), (286, 351), (298, 351)], color="gold")
    kit.points(im, [(247, 353), (275, 353), (295, 353)], color="shirt_gn")
    # 前门
    kit.rect(im, (326, 300, 30, 148), fill="wood", outline="ink")
    kit.ellipse(im, (332, 374, 6, 6), fill="gold", outline="ink")
    # 草地
    band(im, 410, H, "shirt_gn")
    kit.points(im, [(22, 424), (58, 432), (176, 426), (214, 434), (330, 424), (352, 432)],
               color="shirt_gn_sh")
    for tx, ty in [(40, 428), (198, 428), (300, 430)]:
        kit.line(im, [(tx, ty), (tx, ty - 4)], color="shirt_gn_sh")
    # 折叠桌（桌沿是前景）
    kit.rect(im, (28, 352, 304, 6), fill="metal", outline="ink")
    kit.rect(im, (28, 358, 304, 80), fill="paper_sh", outline="ink")
    kit.rect(im, (40, 438, 6, 42), fill="metal", outline="ink")
    kit.rect(im, (314, 438, 6, 42), fill="metal", outline="ink")
    # 桌后沿摆两件旧货
    books(im, 44, 352, [(30, 6, "shirt_rd"), (30, 6, "shirt_bl")])
    kit.rect(im, (44, 340, 30, 6), fill="gold", outline="ink")
    radio_box(im, 262, 330, 42, 22)
    kit.check_image(im, label="yard_sale")
    save_scene(im, "yard_sale")


# ======================================================================
# 背景 8：campus_lab 大学机房
# ======================================================================

def campus_lab():
    im = kit.new_image(W, H, fill="paper")
    band(im, 0, 26, "paper")
    # 顶灯
    for lx in (48, 202):
        kit.rect(im, (lx, 10, 110, 10), fill="metal_sh", outline="ink")
        kit.rect(im, (lx + 2, 12, 106, 6), fill="white")
    # 墙裙
    band(im, 330, H, "paper_sh")
    hline(im, 0, W, 330)
    kit.rect(im, (0, 436, W, 12), fill="metal_sh")
    hline(im, 0, W, 436)
    # 墙上的图表
    kit.rect(im, (282, 90, 60, 80), fill="white", outline="ink")
    for gx in (294, 306, 318, 330):
        vline(im, gx, 90, 170, color="metal_sh")
    for gy in (110, 130, 150):
        hline(im, 282, 342, gy, color="metal_sh")
    kit.line(im, [(286, 150), (300, 132), (312, 138), (326, 116), (338, 104)], color="shirt_rd")
    # 机柜
    machine(im, 36, 150, 84, 290, reels=2)
    machine(im, 128, 150, 84, 290, reels=2)
    machine(im, 220, 150, 66, 290, reels=1)
    # 浅色格子地板
    band(im, G, H, "paper_sh")
    hline(im, 0, W, G)
    hline(im, 0, W, 458, color="metal_sh")
    hline(im, 0, W, 468, color="metal_sh")
    for fx in range(24, W, 48):
        vline(im, fx, G, 458, color="metal_sh")
        vline(im, fx + 24, 458, 468, color="metal_sh")
        vline(im, fx, 468, H, color="metal_sh")
    kit.check_image(im, label="campus_lab")
    save_scene(im, "campus_lab")


# ======================================================================
# 背景 9：parts_market 零件市场
# ======================================================================

def parts_market():
    im = kit.new_image(W, H, fill="wood_sh")
    band(im, 0, 34, "wood_sh")
    hline(im, 0, W, 34)
    for bx in (40, 130, 220, 310):
        kit.rect(im, (bx, 0, 10, 34), fill="wood", outline="ink")
    band(im, 34, 388, "wood")
    for px in range(30, 360, 30):
        vline(im, px, 34, 388, color="wood_sh")
    # 三盏吊灯
    for lx, ly in ((76, 44), (180, 52), (284, 40)):
        wall_lamp(im, lx, ly)
    # 货架
    kit.rect(im, (20, 84, 6, 290), fill="wood", outline="ink")
    kit.rect(im, (334, 84, 6, 290), fill="wood", outline="ink")
    for by in (120, 196, 272):
        kit.rect(im, (20, by, 320, 6), fill="wood", outline="ink")
    bin_row(im, 30, 120, 24, 40, 11, 3, ["wood", "gold", "shirt_y", "shirt_bl", "metal", "shirt_gn"],
            dividers=True, dots=True)
    # 中层：摞起来的纸箱
    for i, bx in enumerate(range(30, 320, 44)):
        kit.rect(im, (bx, 177, 36, 19), fill="wood" if i % 2 else "wood_sh", outline="ink")
        hline(im, bx, bx + 36, 186)
    for i, bx in enumerate(range(52, 320, 44)):
        kit.rect(im, (bx, 158, 36, 19), fill="gold" if i % 2 else "shirt_gn", outline="ink")
        kit.rect(im, (bx + 12, 162, 12, 9), fill="paper", outline="ink")
    # 下层：敞口零件箱，里面有散件
    bin_row(im, 30, 272, 26, 40, 10, 4, ["wood_sh", "metal", "wood", "shirt_bl"],
            dots=True)
    # 货架和柜台之间的空墙：挂牌和摞起的纸箱
    kit.rect(im, (60, 310, 90, 44), fill="wood", outline="ink")
    kit.ellipse(im, (95, 322, 20, 20), fill="metal", outline="ink")
    kit.ellipse(im, (101, 328, 8, 8), fill="night")
    kit.rect(im, (258, 316, 64, 34), fill="wood_sh", outline="ink")
    hline(im, 258, 322, 333)
    kit.rect(im, (266, 350, 56, 34), fill="wood", outline="ink")
    kit.rect(im, (282, 358, 24, 14), fill="paper", outline="ink")
    # 柜台面（前沿是前景）
    kit.rect(im, (16, 384, 328, 30), fill="wood", outline="ink")
    hline(im, 16, 344, 394, color="wood_sh")
    hline(im, 16, 344, 404, color="wood_sh")
    kit.rect(im, (36, 362, 54, 22), fill="wood_sh", outline="ink")
    kit.points(im, [(44, 370), (56, 374), (68, 368), (78, 374), (50, 378), (64, 380)],
               color="gold")
    kit.rect(im, (120, 374, 40, 10), fill="shirt_gn", outline="ink")
    kit.points(im, [(128, 378), (136, 378), (144, 378), (152, 378)], color="gold")
    kit.rect(im, (300, 360, 18, 24), fill="sky_sh", outline="ink")
    kit.rect(im, (298, 356, 22, 6), fill="metal", outline="ink")
    band(im, 442, H, "wood_sh")   # 柜台旁的一线地板
    kit.check_image(im, label="parts_market")
    save_scene(im, "parts_market")


# ======================================================================
# 背景 10：workbench 工作台
# ======================================================================

def workbench():
    im = kit.new_image(W, H, fill="paper_sh")
    # 洞洞板
    kit.rect(im, (86, 54, 190, 150), fill="paper", outline="ink")
    kit.screentone(im, None, color="metal_sh", step=12, box=(94, 62, 174, 134))
    # 挂着的工具
    kit.rect(im, (114, 90, 18, 10), fill="metal_sh", outline="ink")
    kit.rect(im, (120, 100, 6, 34), fill="wood", outline="ink")
    kit.rect(im, (150, 100, 5, 30), fill="shirt_rd", outline="ink")
    kit.polygon(im, [(150, 130), (155, 130), (152, 142)], fill="metal_sh", outline="ink")
    kit.line(im, [(190, 96), (184, 130)], color="metal_sh", width=2)
    kit.line(im, [(190, 96), (196, 130)], color="metal_sh", width=2)
    kit.ellipse(im, (187, 110, 6, 6), fill="metal_sh", outline="ink")
    # 右侧搁板和罐子
    kit.rect(im, (288, 100, 58, 6), fill="wood", outline="ink")
    kit.line(im, [(292, 106), (292, 118)], color="ink")
    kit.line(im, [(340, 106), (340, 118)], color="ink")
    kit.rect(im, (292, 74, 20, 26), fill="sky_sh", outline="ink")
    kit.rect(im, (290, 70, 24, 6), fill="metal", outline="ink")
    kit.rect(im, (318, 78, 20, 22), fill="sky_sh", outline="ink")
    kit.rect(im, (316, 74, 24, 6), fill="metal", outline="ink")
    kit.points(im, [(298, 90), (304, 94), (326, 92)], color="metal_sh")
    # 空墙：贴一张电路草图和一块电源插座板
    kit.rect(im, (110, 230, 70, 56), fill="white", outline="ink")
    for gx in (126, 142, 158):
        vline(im, gx, 230, 286, color="metal_sh")
    for gy in (246, 262, 278):
        hline(im, 110, 180, gy, color="metal_sh")
    kit.line(im, [(116, 274), (130, 258), (142, 264), (156, 244), (174, 240)], color="shirt_rd")
    kit.rect(im, (286, 232, 16, 20), fill="metal_sh", outline="ink")
    kit.points(im, [(291, 239), (297, 239), (291, 245), (297, 245)], color="night")
    # 工作灯（左上，先画光晕）
    kit.rect(im, (16, 26, 22, 16), fill="metal_sh", outline="ink")
    kit.line(im, [(30, 36), (84, 86)], color="ink", width=2)
    kit.line(im, [(84, 86), (134, 68)], color="ink", width=2)
    kit.ellipse(im, (78, 80, 12, 12), fill=None, outline="ink")
    glow(im, 142, 78, [(44, 30, "gold"), (24, 16, "paper")])
    kit.polygon(im, [(124, 54), (164, 62), (150, 94), (132, 86)], fill="metal", outline="ink")
    kit.ellipse(im, (136, 70, 14, 12), fill="gold", outline="ink")
    # 台钳
    kit.rect(im, (306, 322, 44, 18), fill="metal_sh", outline="ink")
    kit.rect(im, (312, 306, 30, 16), fill="metal", outline="ink")
    kit.line(im, [(342, 314), (356, 314)], color="ink", width=2)
    kit.ellipse(im, (354, 310, 8, 8), fill="metal_sh", outline="ink")
    # 桌面（桌沿是前景）
    kit.rect(im, (0, 340, W, 100), fill="wood", outline="ink")
    glow(im, 119, 372, [(61, 12, "dusk_or"), (36, 7, "gold")])
    hline(im, 0, W, 366, color="wood_sh")
    hline(im, 0, W, 396, color="wood_sh")
    hline(im, 0, W, 424, color="wood_sh")
    kit.ellipse(im, (250, 380, 12, 6), fill=None, outline="wood_sh")
    kit.check_image(im, label="workbench")
    save_scene(im, "workbench")


# ======================================================================
# 背景 11：desk_wall 书桌前的墙
# ======================================================================

def desk_wall():
    im = kit.new_image(W, H, fill="paper")
    # 书架
    kit.rect(im, (36, 84, 170, 160), fill="wood", outline="ink")
    kit.rect(im, (36, 140, 170, 6), fill="wood", outline="ink")
    kit.rect(im, (36, 196, 170, 6), fill="wood", outline="ink")
    books(im, 44, 140, [(11, 44, "shirt_rd"), (11, 40, "shirt_gn"), (11, 44, "shirt_bl"),
                        (11, 38, "gold"), (11, 42, "shirt_y"), (11, 40, "denim"),
                        (11, 44, "shirt_rd"), (11, 38, "shirt_gn"), (11, 42, "shirt_bl")])
    kit.polygon(im, [(146, 140), (157, 140), (150, 102)], fill="shirt_y", outline="ink")
    radio_box(im, 168, 112, 30, 28)
    books(im, 44, 196, [(11, 40, "shirt_gn"), (11, 44, "shirt_rd"), (11, 38, "shirt_bl"),
                        (11, 42, "gold"), (11, 40, "shirt_y"), (11, 44, "denim"),
                        (11, 38, "shirt_rd")])
    kit.ellipse(im, (170, 172, 16, 14), fill="gold", outline="ink")   # 奖杯
    kit.rect(im, (176, 186, 4, 6), fill="gold", outline="ink")
    kit.rect(im, (170, 192, 16, 4), fill="gold", outline="ink")
    kit.rect(im, (150, 216, 48, 28), fill="wood_sh", outline="ink")
    kit.rect(im, (162, 224, 24, 12), fill="paper", outline="ink")
    # 挂钟
    kit.ellipse(im, (138, 36, 26, 26), fill="white", outline="ink")
    kit.line(im, [(151, 49), (151, 41)], color="ink")
    kit.line(im, [(151, 49), (157, 49)], color="ink")
    # 窗户
    kit.rect(im, (244, 96, 90, 140), fill="wood", outline="ink")
    kit.rect(im, (252, 104, 74, 124), fill="sky")
    kit.rect(im, (252, 180, 74, 24), fill="sky_sh")
    kit.rect(im, (252, 204, 74, 24), fill="paper")
    cloud(im, 280, 132)
    vline(im, 289, 104, 228)
    hline(im, 252, 326, 166)
    kit.rect(im, (240, 236, 98, 8), fill="wood", outline="ink")
    # 窗台上的盆栽
    kit.polygon(im, [(276, 218), (294, 218), (291, 236), (279, 236)], fill="shirt_rd", outline="ink")
    kit.ellipse(im, (272, 190, 16, 24), fill="shirt_gn", outline="ink")
    kit.ellipse(im, (286, 186, 18, 26), fill="shirt_gn", outline="ink")
    kit.ellipse(im, (278, 200, 12, 18), fill="shirt_gn_sh")
    # 软木板告示牌
    kit.rect(im, (246, 264, 104, 78), fill="wood", outline="ink")
    kit.rect(im, (252, 270, 92, 66), fill="gold")
    kit.rect(im, (258, 278, 20, 16), fill="white", outline="ink")
    kit.polygon(im, [(292, 280), (310, 282), (308, 298), (290, 296)], fill="paper", outline="ink")
    kit.rect(im, (258, 306, 22, 14), fill="paper", outline="ink")
    kit.points(im, [(260, 280), (300, 282), (260, 308)], color="shirt_rd")
    # 书桌（桌沿是前景）
    kit.rect(im, (16, 356, 328, 74), fill="wood", outline="ink")
    hline(im, 16, 344, 380, color="wood_sh")
    hline(im, 16, 344, 404, color="wood_sh")
    # 台灯（没开）
    kit.ellipse(im, (46, 364, 28, 8), fill="metal_sh", outline="ink")
    kit.line(im, [(60, 362), (54, 320)], color="ink", width=2)
    kit.line(im, [(54, 320), (80, 306)], color="ink", width=2)
    kit.polygon(im, [(70, 296), (100, 300), (92, 322), (78, 318)], fill="metal", outline="ink")
    kit.check_image(im, label="desk_wall")
    save_scene(im, "desk_wall")


# ======================================================================
# 背景 12：bedroom_dawn 卧室·清晨
# ======================================================================

def bedroom_dawn():
    im = kit.new_image(W, H, fill="paper")
    # 窗户：朝阳（先铺一圈金色光晕）
    kit.rect(im, (110, 48, 144, 178), fill="gold")
    kit.rect(im, (118, 56, 128, 162), fill="paper")
    kit.rect(im, (124, 64, 120, 6), fill="wood", outline="ink")
    kit.rect(im, (128, 70, 108, 142), fill="wood", outline="ink")
    kit.rect(im, (136, 78, 92, 126), fill="paper")
    kit.rect(im, (136, 118, 92, 40), fill="gold")
    kit.rect(im, (136, 158, 92, 46), fill="dusk_or")
    kit.ellipse(im, (166, 162, 36, 36), fill="gold")
    vline(im, 182, 78, 204)
    hline(im, 136, 228, 140)
    kit.rect(im, (124, 212, 116, 8), fill="wood", outline="ink")
    kit.polygon(im, [(128, 70), (146, 70), (140, 150), (128, 180)], fill="shirt_rd", outline="ink")
    kit.polygon(im, [(236, 70), (218, 70), (224, 150), (236, 180)], fill="shirt_rd", outline="ink")
    # 床（左侧），晨光落在被子上
    kit.rect(im, (8, 226, 108, 34), fill="wood", outline="ink")
    kit.rounded_rect(im, (20, 252, 42, 26), radius=6, fill="white", outline="ink")
    kit.rect(im, (8, 272, 108, 172), fill="denim", outline="ink")
    kit.rect(im, (8, 272, 108, 12), fill="paper")
    hline(im, 8, 116, 284)
    kit.rect(im, (8, 272, 108, 6), fill="dusk_or")
    vline(im, 30, 284, 444, color="denim_sh")
    vline(im, 56, 284, 444, color="denim_sh")
    vline(im, 82, 284, 444, color="denim_sh")
    kit.rect(im, (8, 436, 108, 16), fill="wood", outline="ink")
    # 床头墙上的画
    kit.rect(im, (30, 110, 64, 80), fill="paper_sh", outline="ink")
    kit.ellipse(im, (42, 126, 20, 20), fill="gold", outline="ink")
    for dx, dy in [(-14, -8), (0, -14), (14, -8), (-16, 6), (16, 6)]:
        kit.line(im, [(52 + dx // 2, 136 + dy // 2), (52 + dx, 136 + dy)], color="dusk_or")
    kit.polygon(im, [(34, 182), (62, 154), (90, 182)], fill="shirt_gn", outline="ink")
    # 墙上搁板
    kit.rect(im, (270, 120, 72, 6), fill="wood", outline="ink")
    books(im, 276, 120, [(9, 30, "shirt_rd"), (9, 34, "shirt_bl"), (9, 30, "shirt_gn"),
                         (9, 32, "gold"), (9, 28, "denim")])
    kit.rect(im, (326, 106, 12, 14), fill="metal", outline="ink")
    kit.ellipse(im, (327, 102, 5, 5), fill="gold", outline="ink")
    kit.ellipse(im, (333, 102, 5, 5), fill="gold", outline="ink")
    # 书桌（右侧，桌沿是前景）
    kit.rect(im, (128, 352, 232, 82), fill="wood", outline="ink")
    hline(im, 128, 360, 380, color="wood_sh")
    hline(im, 128, 360, 406, color="wood_sh")
    kit.rect(im, (142, 338, 12, 14), fill="shirt_bl", outline="ink")   # 水杯
    kit.ellipse(im, (154, 341, 7, 7), fill=None, outline="ink")
    kit.ellipse(im, (316, 360, 26, 8), fill="metal_sh", outline="ink")
    kit.line(im, [(329, 358), (323, 320)], color="ink", width=2)
    kit.line(im, [(323, 320), (300, 308)], color="ink", width=2)
    kit.polygon(im, [(290, 296), (316, 300), (308, 322), (294, 318)], fill="metal", outline="ink")
    # 地面和踢脚线
    kit.rect(im, (0, 444, W, 8), fill="wood_sh")
    hline(im, 0, W, 444)
    band(im, 452, H, "wood_sh")
    hline(im, 0, W, 452)
    hline(im, 0, W, 466, color="wood")
    kit.check_image(im, label="bedroom_dawn")
    save_scene(im, "bedroom_dawn")


# ======================================================================
# 前景：桌面 / 柜台的前沿条带（其余为 key 透明色）
# ======================================================================

def fg_band(im, x0, x1, ytop, edge, face):
    """前沿条带：1px 墨线 + 顶边亮条 + 正面。"""
    kit.rect(im, (x0, ytop, x1 - x0, H - ytop), fill=face)
    kit.rect(im, (x0, ytop + 1, x1 - x0, 5), fill=edge)
    hline(im, x0, x1, ytop)


def kitchen_day_fg():
    im = kit.new_image(W, H, fill="key")
    fg_band(im, 8, 352, 430, "white", "paper")
    for sx in range(40, 320, 40):          # 桌布条纹延续到垂面
        kit.rect(im, (sx, 431, 8, 49), fill="shirt_y")
    kit.rect(im, (8, 474, 344, 6), fill="paper_sh")
    kit.rect(im, (34, 431, 10, 6), fill="wood", outline="ink")   # 木勺头
    kit.rect(im, (44, 432, 36, 3), fill="wood", outline="ink")   # 木勺柄
    kit.rect(im, (310, 419, 16, 12), fill="sky_sh", outline="ink")  # 糖罐
    kit.rect(im, (308, 415, 20, 5), fill="metal", outline="ink")
    kit.check_image(im, label="kitchen_day_fg")
    save_scene(im, "kitchen_day_fg", foreground=True)


def bedroom_night_fg():
    im = kit.new_image(W, H, fill="key")
    fg_band(im, 8, 352, 426, "wood", "wood_sh")
    vline(im, 120, 433, H)
    vline(im, 240, 433, H)
    kit.ellipse(im, (112, 448, 8, 8), fill="gold", outline="ink")
    kit.ellipse(im, (232, 448, 8, 8), fill="gold", outline="ink")
    kit.rect(im, (58, 418, 20, 10), fill="paper", outline="ink")    # 纸片
    kit.rect(im, (206, 422, 26, 3), fill="shirt_y", outline="ink")  # 铅笔
    kit.polygon(im, [(232, 422), (238, 423), (232, 425)], fill="metal_sh", outline="ink")
    kit.check_image(im, label="bedroom_night_fg")
    save_scene(im, "bedroom_night_fg", foreground=True)


def surplus_shop_fg():
    im = kit.new_image(W, H, fill="key")
    fg_band(im, 8, 352, 418, "wood", "wood_sh")
    for sx in (88, 168, 248, 328):
        vline(im, sx, 424, H)
    kit.rect(im, (8, 470, 344, 10), fill="metal_sh")
    hline(im, 8, 352, 470)
    kit.ellipse(im, (44, 408, 22, 14), fill="gold", outline="ink")   # 服务铃
    kit.rect(im, (42, 420, 26, 3), fill="metal_sh", outline="ink")
    kit.ellipse(im, (140, 412, 10, 6), fill="gold", outline="ink")   # 硬币
    kit.ellipse(im, (156, 414, 10, 6), fill="gold", outline="ink")
    kit.ellipse(im, (148, 409, 10, 6), fill="gold", outline="ink")
    kit.check_image(im, label="surplus_shop_fg")
    save_scene(im, "surplus_shop_fg", foreground=True)


def yard_sale_fg():
    im = kit.new_image(W, H, fill="key")
    fg_band(im, 12, 348, 438, "metal", "paper_sh")
    kit.rect(im, (12, 472, 336, 8), fill="metal_sh")
    hline(im, 12, 348, 472)
    kit.rect(im, (60, 428, 26, 12), fill="wood", outline="ink")      # 旧木盒
    kit.points(im, [(66, 433), (74, 431), (80, 434)], color="metal_sh")
    kit.rect(im, (250, 430, 30, 9), fill="paper", outline="ink")     # 叠着的旧杂志
    hline(im, 252, 278, 434)
    kit.check_image(im, label="yard_sale_fg")
    save_scene(im, "yard_sale_fg", foreground=True)


def parts_market_fg():
    im = kit.new_image(W, H, fill="key")
    fg_band(im, 8, 352, 414, "wood", "wood_sh")
    for sx in (76, 152, 228, 304):
        vline(im, sx, 421, H)
    kit.rect(im, (8, 468, 344, 12), fill="metal_sh")
    hline(im, 8, 352, 468)
    kit.rect(im, (36, 402, 44, 14), fill="wood_sh", outline="ink")   # 敞口芯片盒
    kit.points(im, [(44, 408), (56, 406), (68, 409), (50, 412), (62, 412)],
               color="gold")
    kit.points(im, [(198, 417), (210, 418), (222, 417)], color="gold")
    kit.check_image(im, label="parts_market_fg")
    save_scene(im, "parts_market_fg", foreground=True)


def workbench_fg():
    im = kit.new_image(W, H, fill="key")
    fg_band(im, 0, 360, 440, "wood", "wood_sh")
    hline(im, 0, W, 456, color="wood")
    hline(im, 0, W, 468, color="wood")
    kit.rect(im, (24, 436, 70, 5), fill="metal", outline="ink")      # 钢尺
    kit.points(im, [(32, 438), (44, 438), (56, 438), (68, 438), (80, 438)], color="ink")
    kit.ellipse(im, (316, 436, 12, 5), fill="metal", outline="ink")  # 一颗螺丝
    hline(im, 318, 326, 438)
    kit.check_image(im, label="workbench_fg")
    save_scene(im, "workbench_fg", foreground=True)


def desk_wall_fg():
    im = kit.new_image(W, H, fill="key")
    fg_band(im, 16, 344, 430, "wood", "wood_sh")
    hline(im, 16, 344, 452, color="wood")
    hline(im, 16, 344, 464, color="wood")
    vline(im, 130, 437, H)
    vline(im, 230, 437, H)
    kit.rect(im, (240, 426, 24, 3), fill="shirt_y", outline="ink")   # 铅笔
    kit.polygon(im, [(264, 426), (270, 427), (264, 429)], fill="metal_sh", outline="ink")
    kit.rect(im, (180, 425, 12, 5), fill="skin", outline="ink")      # 橡皮
    kit.check_image(im, label="desk_wall_fg")
    save_scene(im, "desk_wall_fg", foreground=True)


def bedroom_dawn_fg():
    im = kit.new_image(W, H, fill="key")
    fg_band(im, 128, 360, 434, "wood", "wood_sh")
    kit.rect(im, (128, 441, 56, 39), fill="wood")                    # 晨光照亮的左段
    vline(im, 184, 441, H)
    vline(im, 290, 441, H)
    kit.ellipse(im, (300, 430, 18, 7), fill="sky_sh", outline="ink") # 小碟
    kit.check_image(im, label="bedroom_dawn_fg")
    save_scene(im, "bedroom_dawn_fg", foreground=True)


# ----------------------------------------------------------------------

def main() -> None:
    newsstand_dusk()
    kitchen_day()
    club_room()
    bedroom_night()
    mailbox_day()
    surplus_shop()
    yard_sale()
    campus_lab()
    parts_market()
    workbench()
    desk_wall()
    bedroom_dawn()
    kitchen_day_fg()
    bedroom_night_fg()
    surplus_shop_fg()
    yard_sale_fg()
    parts_market_fg()
    workbench_fg()
    desk_wall_fg()
    bedroom_dawn_fg()
    print("完成：12 张背景 + 8 张前景，已写入 style/scenes/")


if __name__ == "__main__":
    main()
