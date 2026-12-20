"""生成 style/props/ 下的 24 件道具贴图。

用法::

    zcode-python -B -X utf8 style/src/props.py

每件道具一张 P 模式 PNG，颜色只用 style/style.json 的调色板，背景是 key 色
（保存时记成透明）。道具的底边贴着画布底（渲染脚本按底边中点摆放）。
尺寸按 docs/staging.md 第 1 节的表。

另外在系统临时目录写一张拼好的预览图 mark8_props_preview.png，方便用 Read 看效果，
不进工程目录。
"""
from __future__ import annotations

import sys
import pathlib
import tempfile

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "tools"))

import pixelkit as pk  # noqa: E402
from PIL import Image  # noqa: E402
from surface import bevel, stroke, timber

ROOT = pathlib.Path(__file__).resolve().parents[2]
OUT = ROOT / "style" / "props"


def fit_size(kit: pk.Kit, s: str, font: str, max_w: int, lo: int, hi: int) -> int:
    """挑一个能把 s 放进 max_w 宽里的最大字号。"""
    for size in range(hi, lo - 1, -1):
        if kit.measure(s, font=font, size=size) <= max_w:
            return size
    return lo


# ---------- 1. 手册和杂志 ----------

def booklet(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """40×56：米黄封面薄册子，封面上有点阵的 MARK-8。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (36, 8, 4, 44), fill="white", outline="ink")   # 右侧露出的纸页
    kit.rect(im, (3, 1, 36, 54), fill="paper", outline="ink")   # 封面
    kit.rect(im, (3, 1, 4, 54), fill="paper_sh")                # 书脊
    kit.line(im, [(7, 1), (7, 54)], color="ink")
    size = fit_size(kit, "MARK-8", "code", 27, lo=5, hi=9)
    kit.text(im, 22, 13, "MARK-8", font="code", color="ink", size=size, anchor="tm")
    kit.line(im, [(11, 23), (34, 23)], color="gold")
    # 封面图案：一小块前面板
    kit.rect(im, (11, 28, 22, 14), fill="night_sh", outline="ink")
    for i in range(4):
        kit.rect(im, (13 + i * 5, 31, 2, 4), fill="led_red")
    kit.rect(im, (13, 38, 18, 2), fill="metal")
    kit.line(im, [(10, 46), (35, 46)], color="paper_sh")
    kit.line(im, [(10, 49), (32, 49)], color="paper_sh")
    return im


def magazine(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """52×70：杂志封面，RADIO-ELECTRONICS 报头、MARK-8 大字、色块照片。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (2, 1, 49, 68), fill="white", outline="ink")
    kit.line(im, [(5, 1), (5, 68)], color="paper_sh")
    size = fit_size(kit, "ELECTRONICS", "code", 43, lo=5, hi=7)
    kit.text(im, 27, 3, "RADIO-", font="code", color="ink", size=size, anchor="tm")
    kit.text(im, 27, 10, "ELECTRONICS", font="code", color="ink", size=size, anchor="tm")
    kit.line(im, [(7, 18), (47, 18)], color="ink")
    size2 = fit_size(kit, "MARK-8", "sfx", 43, lo=9, hi=16)
    kit.text(im, 27, 20, "MARK-8", font="sfx", color="shirt_rd", size=size2, anchor="tm")
    # 封面照片：色块拼的机器特写
    kit.rect(im, (8, 35, 37, 20), fill="dusk_or", outline="ink")
    kit.rect(im, (11, 38, 31, 14), fill="night_sh", outline="ink")
    for i in range(5):
        kit.rect(im, (14 + i * 6, 41, 2, 3), fill="led_red")
    kit.rect(im, (14, 47, 25, 2), fill="metal")
    # 图注条
    kit.rect(im, (8, 57, 37, 7), fill="paper", outline="ink")
    kit.line(im, [(11, 60), (42, 60)], color="paper_sh")
    kit.line(im, [(11, 61), (36, 61)], color="paper_sh")
    return im


# ---------- 2. 芯片 ----------

def chip8008(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """44×24：白瓷 18 脚 DIP，金盖，两侧各 9 根金属引脚。"""
    im = kit.new_image(w, h, fill="key")
    for i in range(9):
        x = 4 + i * 4
        kit.rect(im, (x, 3, 2, 4), fill="metal", outline="ink")
        kit.rect(im, (x, 17, 2, 7), fill="metal", outline="ink")
    kit.rect(im, (3, 6, 38, 12), fill="white", outline="ink")
    kit.line(im, [(4, 7), (40, 7)], color="paper_sh")
    kit.rect(im, (9, 9, 26, 6), fill="gold", outline="ink")
    # 盖上的刻字用小点、短线示意
    kit.rect(im, (12, 10, 11, 1), fill="white")
    kit.rect(im, (12, 13, 7, 1), fill="white")
    kit.points(im, [(25, 10), (26, 10), (27, 10), (25, 13), (27, 13),
                    (30, 10), (30, 11), (30, 13), (32, 10), (32, 13)], color="white")
    kit.ellipse(im, (4, 9, 3, 3), fill="metal_sh", outline="ink")   # 1 脚标记
    return im


def chip1101(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """40×20：深色 16 脚 DIP（1101 内存芯片）。"""
    im = kit.new_image(w, h, fill="key")
    for i in range(8):
        x = 4 + i * 4
        kit.rect(im, (x, 2, 2, 4), fill="metal", outline="ink")
        kit.rect(im, (x, 14, 2, 6), fill="metal", outline="ink")
    kit.rect(im, (3, 5, 34, 10), fill="night", outline="ink")
    kit.line(im, [(4, 6), (36, 6)], color="metal_sh")
    kit.rect(im, (9, 9, 9, 1), fill="metal_sh")
    kit.points(im, [(21, 9), (22, 9), (25, 9), (21, 12), (23, 12), (27, 9), (27, 12)], color="metal_sh")
    kit.ellipse(im, (4, 8, 3, 3), fill="metal_sh", outline="ink")
    return im


# ---------- 3. 电路板 ----------

def _dip(kit: pk.Kit, im: Image.Image, x: int, y: int, pins: int, body_w: int, body_h: int = 8) -> None:
    """在电路板上画一块小 DIP 芯片。"""
    kit.rect(im, (x, y, body_w, body_h), fill="night", outline="ink")
    step = max(3, (body_w - 4) // (pins - 1))
    for i in range(pins):
        px = x + 2 + i * step
        kit.rect(im, (px, y - 2, 1, 2), fill="metal")
        kit.rect(im, (px, y + body_h, 1, 2), fill="metal")
    kit.points(im, [(x + 1, y + 1), (x + 2, y + 1), (x + 1, y + 2), (x + 2, y + 2)], color="metal_sh")


def pcb(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """130×80：绿色电路板，金线、芯片、电容、底部金手指。"""
    im = kit.new_image(w, h, fill="key")
    kit.rounded_rect(im, (2, 2, 126, 74), radius=2, fill="shirt_gn", outline="ink")
    # 走线（金色细线）
    for pts in (
        [(25, 18), (25, 30), (40, 30)],
        [(52, 20), (60, 20), (60, 34), (78, 34)],
        [(90, 26), (90, 40), (72, 40)],
        [(34, 52), (34, 44), (58, 44)],
        [(64, 44), (64, 56), (96, 56), (96, 46)],
        [(20, 34), (14, 34), (14, 50)],
        [(104, 30), (112, 30), (112, 52)],
    ):
        kit.line(im, pts, color="gold")
        kit.points(im, [pts[0], pts[-1]], color="gold")
    # 焊盘
    for px, py in ((25, 18), (40, 30), (52, 20), (78, 34), (90, 26), (72, 40), (58, 44),
                   (96, 46), (14, 50), (112, 52), (20, 34)):
        kit.ellipse(im, (px - 1, py - 1, 3, 3), fill="gold", outline="ink")
    # 芯片
    _dip(kit, im, 14, 12, 7, 26)
    _dip(kit, im, 56, 10, 4, 18)
    _dip(kit, im, 84, 14, 7, 24)
    _dip(kit, im, 34, 56, 4, 16)
    # 电阻（米色带色环）
    for rx, ry in ((48, 38), (62, 62), (100, 62)):
        kit.rect(im, (rx, ry, 10, 4), fill="paper_sh", outline="ink")
        kit.line(im, [(rx + 3, ry), (rx + 3, ry + 3)], color="shirt_rd")
        kit.line(im, [(rx + 6, ry), (rx + 6, ry + 3)], color="shirt_gn_sh")
        kit.line(im, [(rx - 2, ry + 1), (rx, ry + 1)], color="metal")
        kit.line(im, [(rx + 10, ry + 1), (rx + 12, ry + 1)], color="metal")
    # 电容（金属小圆柱）
    for cx, cy in ((20, 58), (108, 40)):
        kit.ellipse(im, (cx, cy, 8, 8), fill="metal", outline="ink")
        kit.line(im, [(cx + 1, cy + 6), (cx + 6, cy + 6)], color="metal_sh")
        kit.points(im, [(cx + 2, cy + 2), (cx + 2, cy + 3), (cx + 3, cy + 2)], color="white")
    # 底边金手指
    for i in range(14):
        kit.rect(im, (10 + i * 8, 70, 5, 9), fill="gold", outline="ink")
    # 角上的安装孔
    for hx, hy in ((5, 5), (118, 5), (5, 60), (118, 60)):
        kit.ellipse(im, (hx, hy, 5, 5), fill="white", outline="ink")
    return im


def pcb_stack(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """120×44：一摞电路板。"""
    im = kit.new_image(w, h, fill="key")
    ys = (12, 21, 30, 37)
    for i, y in enumerate(ys):
        inset = 10 - i * 2
        kit.rect(im, (10 + inset // 2, y, 110 - inset, 7), fill="shirt_gn", outline="ink")
        kit.line(im, [(12 + inset // 2, y + 1), (108 - inset // 2, y + 1)], color="shirt_gn_sh")
        kit.rect(im, (12 + inset // 2, y + 2, 5, 3), fill="gold", outline="ink")   # 金手指
    # 最上面那块板子上摆几个元件
    _dip(kit, im, 26, 6, 4, 16, body_h=5)
    kit.ellipse(im, (50, 5, 7, 7), fill="metal", outline="ink")
    kit.rect(im, (64, 6, 9, 4), fill="paper_sh", outline="ink")
    kit.line(im, [(66, 6), (66, 9)], color="shirt_rd")
    return im


# ---------- 4. 电传打字机和前面板 ----------

def teletype(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """170×130：ASR-33 样子的电传：米色机身、键盘、前面的纸、左边纸带机。"""
    im = kit.new_image(w, h, fill="key")
    # 底座柜
    kit.rect(im, (12, 96, 146, 28), fill="paper", outline="ink")
    kit.rect(im, (16, 100, 138, 20), fill="paper_sh", outline="ink")
    kit.line(im, [(85, 100), (85, 119)], color="ink")           # 柜门缝
    for i in range(4):                                          # 通风格栅
        kit.line(im, [(24 + i * 10, 106), (34 + i * 10, 106)], color="metal_sh", width=2)
    # 机脚
    kit.rect(im, (18, 123, 14, 6), fill="metal_sh", outline="ink")
    kit.rect(im, (138, 123, 14, 6), fill="metal_sh", outline="ink")
    # 打印纸（在机身后先画，机身盖住纸的下沿）
    kit.rect(im, (98, 6, 34, 32), fill="white", outline="ink")
    for i in range(4):
        kit.line(im, [(103, 12 + i * 6), (127, 12 + i * 6)], color="paper_sh")
    # 压纸卷筒（金属横杆）和两个旋钮
    kit.rect(im, (90, 34, 50, 6), fill="metal", outline="ink")
    kit.ellipse(im, (84, 33, 9, 8), fill="metal", outline="ink")
    kit.ellipse(im, (137, 33, 9, 8), fill="metal", outline="ink")
    # 机身
    kit.rect(im, (12, 36, 146, 60), fill="paper", outline="ink")
    kit.rect(im, (12, 36, 146, 8), fill="paper_sh")             # 顶面
    kit.line(im, [(13, 43), (157, 43)], color="ink")
    # 纸带穿孔/阅读单元（机身左上）
    kit.rect(im, (16, 46, 36, 20), fill="metal", outline="ink")
    kit.line(im, [(16, 54), (51, 54)], color="metal_sh")
    kit.ellipse(im, (44, 49, 6, 6), fill="led_grn", outline="ink")
    kit.rect(im, (2, 50, 15, 8), fill="white", outline="ink")   # 穿出的纸带
    for i in range(3):
        kit.rect(im, (4 + i * 4, 53, 2, 2), fill="key")
        kit.rect(im, (5 + i * 4, 51, 1, 1), fill="key")
    # 键盘凹槽
    kit.rect(im, (20, 66, 122, 26), fill="night_sh", outline="ink")
    for row, (ky, kx0, count) in enumerate(((68, 25, 12), (76, 29, 11), (84, 33, 10))):
        for i in range(count):
            kit.rect(im, (kx0 + i * 9, ky, 6, 6), fill="paper", outline="ink")
    kit.rect(im, (56, 84, 52, 6), fill="paper", outline="ink")  # 空格条
    return im


def front_panel(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """170×64：深色前面板，一排拨动开关，两组红色指示灯，底边金手指。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (2, 2, 166, 61), fill="night_sh", outline="ink")
    kit.line(im, [(3, 3), (166, 3)], color="night")
    # 一排拨动开关（扳把左右交错）
    for i in range(8):
        x = 12 + i * 20
        kit.rect(im, (x, 14, 12, 9), fill="metal", outline="ink")
        kit.line(im, [(x + 2, 17), (x + 9, 17)], color="metal_sh")
        lean = 2 if i % 2 == 0 else 8
        kit.line(im, [(x + 5, 15), (x + lean, 6)], color="ink", width=2)
        kit.line(im, [(x + 5, 15), (x + lean, 7)], color="metal", width=1)
    kit.line(im, [(8, 26), (162, 26)], color="metal_sh")
    # 两组指示灯
    for i in range(8):
        x = 14 + i * 11
        kit.rect(im, (x, 36, 7, 7), fill="led_red", outline="ink")
        kit.points(im, [(x + 1, 37)], color="white")
        kit.line(im, [(x, 32), (x + 5, 32)], color="paper_sh")
    for i in range(4):
        x = 118 + i * 12
        kit.rect(im, (x, 36, 7, 7), fill="led_red", outline="ink")
        kit.points(im, [(x + 1, 37)], color="white")
        kit.line(im, [(x, 32), (x + 5, 32)], color="paper_sh")
    # 分组细线
    kit.line(im, [(108, 34), (108, 52)], color="metal_sh")
    kit.line(im, [(10, 52), (160, 52)], color="metal_sh")
    # 底边金手指
    for i in range(14):
        kit.rect(im, (10 + i * 11, 56, 7, 7), fill="gold", outline="ink")
    return im


# ---------- 5. 焊接工具 ----------

def soldering_iron(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """48×24：躺着电烙铁，木柄、金属杆、尖头、电源线。"""
    im = kit.new_image(w, h, fill="key")
    kit.line(im, [(8, 18), (3, 18), (1, 21), (1, 23), (5, 23)], color="ink")   # 电源线
    kit.polygon(im, [(47, 15), (41, 12), (41, 18)], fill="metal", outline="ink")
    kit.rect(im, (28, 12, 13, 7), fill="metal", outline="ink")
    kit.line(im, [(29, 13), (40, 13)], color="white")
    kit.rect(im, (25, 11, 4, 9), fill="metal_sh", outline="ink")
    kit.rounded_rect(im, (7, 11, 19, 13), radius=4, fill="shirt_rd", outline="ink")
    kit.line(im, [(10, 13), (22, 13)], color="shirt_rd_sh")
    kit.line(im, [(11, 17), (23, 17)], color="shirt_rd_sh")
    kit.line(im, [(11, 21), (23, 21)], color="shirt_rd_sh")
    return im


def solder_spool(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """30×30：焊锡卷。"""
    im = kit.new_image(w, h, fill="key")
    kit.ellipse(im, (2, 4, 26, 26), fill="metal", outline="ink")
    kit.ellipse(im, (5, 7, 20, 20), outline="metal_sh")
    kit.ellipse(im, (8, 10, 14, 14), outline="metal_sh")
    kit.ellipse(im, (11, 13, 8, 8), fill="night_sh", outline="ink")
    kit.line(im, [(22, 22), (26, 26), (26, 29)], color="metal")   # 拉出的一截
    return im


def pliers(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """40×20：尖嘴钳。"""
    im = kit.new_image(w, h, fill="key")
    # 手柄（上下两根，红色胶把）
    kit.polygon(im, [(1, 6), (16, 6), (21, 9), (14, 10), (1, 10)], fill="shirt_rd", outline="ink")
    kit.polygon(im, [(1, 14), (16, 14), (21, 11), (14, 16), (1, 16)], fill="shirt_rd", outline="ink")
    kit.line(im, [(3, 8), (13, 8)], color="shirt_rd_sh")
    kit.line(im, [(3, 14), (13, 14)], color="shirt_rd_sh")
    # 关节
    kit.ellipse(im, (18, 7, 7, 7), fill="metal", outline="ink")
    kit.points(im, [(21, 10), (22, 10)], color="metal_sh")
    # 尖嘴（上下颚，右端收尖）
    kit.polygon(im, [(23, 8), (35, 5), (38, 6), (24, 10)], fill="metal", outline="ink")
    kit.polygon(im, [(23, 12), (35, 16), (38, 14), (24, 10)], fill="metal", outline="ink")
    kit.line(im, [(30, 6), (36, 6)], color="white")
    kit.line(im, [(30, 15), (36, 15)], color="metal_sh")
    return im


def multimeter(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """56×64：指针万用表。"""
    im = kit.new_image(w, h, fill="key")
    kit.rounded_rect(im, (4, 2, 48, 56), radius=4, fill="night", outline="ink")
    kit.rect(im, (8, 6, 40, 24), fill="white", outline="ink")     # 表头
    kit.line(im, [(12, 13), (44, 13)], color="ink")
    kit.rect(im, (33, 12, 11, 2), fill="led_red")                 # 红色区
    for i in range(7):
        kit.line(im, [(13 + i * 5, 13), (13 + i * 5, 16)], color="ink")
    kit.line(im, [(28, 27), (16, 11)], color="shirt_rd")          # 指针
    kit.ellipse(im, (25, 24, 6, 6), fill="metal", outline="ink")
    kit.ellipse(im, (21, 36, 14, 14), fill="metal", outline="ink")   # 量程旋钮
    kit.line(im, [(28, 43), (28, 35)], color="ink", width=2)
    for jx in (11, 26, 41):
        kit.ellipse(im, (jx, 50, 6, 6), fill="metal_sh", outline="ink")
    kit.rect(im, (8, 58, 10, 6), fill="night_sh", outline="ink")  # 机脚
    kit.rect(im, (38, 58, 10, 6), fill="night_sh", outline="ink")
    return im


# ---------- 6. 零件容器 ----------

def parts_box(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """90×60：分格零件盒，格子里有小零件。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (2, 2, 86, 57), fill="paper", outline="ink")
    kit.rect(im, (2, 2, 86, 5), fill="paper_sh")
    kit.line(im, [(3, 6), (86, 6)], color="ink")
    for x in (23, 44, 65):                                        # 竖隔条
        kit.rect(im, (x, 6, 3, 53), fill="paper_sh", outline="ink")
    kit.rect(im, (2, 30, 86, 3), fill="paper_sh", outline="ink")  # 横隔条
    cells = [(4, 8), (27, 8), (48, 8), (69, 8), (4, 35), (27, 35), (48, 35), (69, 35)]
    goods = ("res", "chip", "screw", "ring", "res", "ring", "screw", "chip")
    for (cx, cy), kind in zip(cells, goods):
        if kind == "res":
            kit.rect(im, (cx + 5, cy + 8, 12, 3), fill="skin_sh", outline="ink")
            kit.points(im, [(cx + 8, cy + 9), (cx + 8, cy + 10), (cx + 13, cy + 9), (cx + 13, cy + 10)], color="hair_brn")
        elif kind == "chip":
            kit.rect(im, (cx + 4, cy + 7, 14, 5), fill="night", outline="ink")
            for i in range(4):
                kit.rect(im, (cx + 6 + i * 3, cy + 5, 1, 2), fill="metal")
                kit.rect(im, (cx + 6 + i * 3, cy + 12, 1, 2), fill="metal")
        elif kind == "screw":
            kit.rect(im, (cx + 8, cy + 6, 2, 12), fill="metal", outline="ink")
            kit.rect(im, (cx + 6, cy + 5, 6, 3), fill="metal_sh", outline="ink")
        else:
            kit.ellipse(im, (cx + 8, cy + 8, 6, 6), fill="metal", outline="ink")
            kit.ellipse(im, (cx + 12, cy + 12, 6, 6), fill="metal_sh", outline="ink")
    return im


def parts_bin(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """56×44：散件纸箱，零件从箱口冒出来。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (8, 10, 40, 14), fill="paper_sh", outline="ink")       # 箱后壁
    # 箱口冒出的零件
    kit.rect(im, (14, 12, 12, 4), fill="night", outline="ink")          # 芯片
    for i in range(3):
        kit.rect(im, (16 + i * 4, 10, 1, 2), fill="metal")
        kit.rect(im, (16 + i * 4, 16, 1, 2), fill="metal")
    kit.ellipse(im, (30, 12, 8, 6), fill="dusk_or", outline="ink")      # 电解电容
    kit.line(im, [(32, 18), (32, 21), (34, 21)], color="metal")
    kit.rect(im, (40, 13, 7, 3), fill="skin_sh", outline="ink")         # 电阻
    kit.line(im, [(38, 14), (40, 14)], color="metal")
    kit.line(im, [(47, 14), (49, 14)], color="metal")
    kit.ellipse(im, (10, 14, 6, 6), fill="shirt_bl", outline="ink")     # 一小卷线
    kit.ellipse(im, (12, 16, 2, 2), fill="night_sh")
    # 箱前壁
    kit.rect(im, (4, 20, 48, 23), fill="paper_sh", outline="ink")
    kit.rect(im, (25, 20, 6, 23), fill="paper", outline="ink")          # 封箱胶带
    kit.rect(im, (8, 26, 14, 10), fill="white", outline="ink")          # 标签
    kit.line(im, [(10, 29), (20, 29)], color="metal_sh")
    kit.line(im, [(10, 32), (17, 32)], color="metal_sh")
    return im


# ---------- 7. 纸制品 ----------

def paper_tape(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """100×26：穿孔纸带，孔是透明的。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (0, 12, 100, 13), fill="white", outline="ink")
    pattern = (1, 3, 2, 0, 1, 2, 3, 1, 0, 2, 1, 3)
    for i, n in enumerate(pattern):
        x = 7 + i * 8
        kit.rect(im, (x, 18, 2, 2), fill="key")                        # 中导孔
        for k in range(n):
            kit.rect(im, (x, 14 + k * 2, 2, 2), fill="key")            # 数据孔
    kit.line(im, [(1, 13), (99, 13)], color="paper_sh")
    return im


def pencil(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """44×10：黄杆铅笔。"""
    im = kit.new_image(w, h, fill="key")
    kit.polygon(im, [(1, 9), (4, 4), (8, 4), (8, 9)], fill="paper", outline="ink")   # 笔尖木
    kit.polygon(im, [(1, 9), (4, 8), (4, 9)], fill="ink")                             # 铅芯
    kit.rect(im, (8, 4, 27, 6), fill="shirt_y", outline="ink")
    kit.line(im, [(9, 6), (34, 6)], color="shirt_y_sh")
    kit.rect(im, (35, 4, 4, 6), fill="metal", outline="ink")                          # 金属箍
    kit.line(im, [(36, 4), (36, 9)], color="metal_sh")
    kit.rounded_rect(im, (39, 4, 5, 6), radius=2, fill="skin_sh", outline="ink")      # 橡皮
    return im


def graph_paper(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """70×56：方格纸，上有铅笔画的电路草图。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (1, 2, 68, 53), fill="white", outline="ink")
    for x in range(8, 62, 5):
        kit.line(im, [(x, 4), (x, 53)], color="paper_sh")
    for y in range(7, 53, 5):
        kit.line(im, [(3, y), (67, y)], color="paper_sh")
    kit.polygon(im, [(56, 2), (68, 14), (68, 2)], fill="paper_sh", outline="ink")     # 折角
    # 铅笔草图
    kit.line(im, [(10, 28), (18, 28)], color="metal_sh")
    kit.line(im, [(18, 28), (20, 25), (23, 31), (26, 25), (29, 31), (31, 28)], color="metal_sh")
    kit.line(im, [(31, 28), (38, 28)], color="metal_sh")
    kit.line(im, [(38, 25), (38, 31)], color="metal_sh")
    kit.line(im, [(41, 25), (41, 31)], color="metal_sh")
    kit.line(im, [(41, 28), (48, 28)], color="metal_sh")
    kit.rect(im, (48, 24, 12, 8), fill="metal_sh", outline="metal_sh")
    kit.points(im, [(44, 28), (45, 28)], color="shirt_rd")
    return im


def envelope(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """52×34：牛皮纸信封。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (1, 2, 50, 31), fill="paper_sh", outline="ink")
    kit.polygon(im, [(1, 2), (50, 2), (26, 17)], fill="paper", outline="ink")
    kit.rect(im, (37, 4, 10, 9), fill="white", outline="ink")         # 邮票
    kit.line(im, [(39, 6), (45, 6)], color="shirt_rd")
    kit.line(im, [(39, 8), (45, 8)], color="shirt_rd")
    kit.line(im, [(39, 10), (43, 10)], color="shirt_rd")
    kit.ellipse(im, (30, 4, 9, 9), outline="metal_sh")                # 邮戳
    kit.line(im, [(6, 23), (24, 23)], color="metal_sh")
    kit.line(im, [(6, 26), (20, 26)], color="metal_sh")
    kit.line(im, [(6, 29), (22, 29)], color="metal_sh")
    return im


# ---------- 8. 生活物件 ----------

def money_jar(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """36×48：玻璃存钱罐，里面是硬币。"""
    im = kit.new_image(w, h, fill="key")
    kit.rounded_rect(im, (5, 12, 26, 36), radius=3, fill="sky", outline="ink")
    kit.line(im, [(9, 17), (9, 42)], color="white")                   # 玻璃反光
    # 罐里的硬币
    kit.ellipse(im, (8, 24, 10, 4), fill="gold", outline="ink")
    kit.ellipse(im, (18, 27, 10, 4), fill="gold", outline="ink")
    kit.rect(im, (8, 27, 8, 5), fill="gold", outline="ink")
    kit.rect(im, (17, 30, 8, 5), fill="gold", outline="ink")
    kit.rect(im, (10, 34, 8, 5), fill="gold", outline="ink")
    kit.rect(im, (19, 36, 8, 5), fill="gold", outline="ink")
    kit.rect(im, (12, 40, 8, 5), fill="gold", outline="ink")
    kit.rounded_rect(im, (3, 4, 30, 10), radius=3, fill="metal", outline="ink")   # 盖子
    kit.rect(im, (12, 7, 12, 2), fill="ink")                          # 投币口
    kit.line(im, [(8, 5), (8, 12)], color="metal_sh")
    kit.line(im, [(27, 5), (27, 12)], color="metal_sh")
    return im


def radio_old(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """80×56：七十年代木壳电子管收音机。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (26, 2, 26, 5), fill="wood_sh", outline="ink")       # 提手
    kit.rounded_rect(im, (2, 6, 76, 46), radius=3, fill="wood", outline="ink")
    kit.rect(im, (8, 14, 30, 30), fill="paper_sh", outline="ink")     # 喇叭罩
    for x in range(12, 36, 4):
        kit.line(im, [(x, 16), (x, 42)], color="wood_sh")
    kit.rect(im, (44, 14, 26, 14), fill="white", outline="ink")       # 度盘
    for x in range(47, 68, 4):
        kit.line(im, [(x, 24), (x, 26)], color="ink")
    kit.rect(im, (56, 16, 2, 10), fill="led_red")                     # 指针
    kit.ellipse(im, (45, 34, 10, 10), fill="metal", outline="ink")    # 旋钮
    kit.line(im, [(50, 39), (50, 35)], color="ink")
    kit.ellipse(im, (60, 34, 10, 10), fill="metal", outline="ink")
    kit.line(im, [(65, 39), (65, 35)], color="ink")
    kit.rect(im, (6, 52, 10, 4), fill="wood_sh", outline="ink")       # 机脚
    kit.rect(im, (64, 52, 10, 4), fill="wood_sh", outline="ink")
    return im


def telephone(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """48×56：转盘电话。"""
    im = kit.new_image(w, h, fill="key")
    kit.ellipse(im, (1, 1, 9, 12), fill="paper", outline="ink")       # 听筒两头
    kit.ellipse(im, (38, 1, 9, 12), fill="paper", outline="ink")
    kit.rounded_rect(im, (8, 3, 32, 8), radius=3, fill="paper", outline="ink")
    kit.rect(im, (12, 11, 5, 5), fill="paper", outline="ink")         # 叉簧
    kit.rect(im, (31, 11, 5, 5), fill="paper", outline="ink")
    kit.polygon(im, [(10, 15), (38, 15), (44, 49), (4, 49)], fill="paper", outline="ink")
    kit.ellipse(im, (16, 21, 16, 16), fill="white", outline="ink")    # 拨盘
    for k in range(8):
        import math
        ang = k * math.pi / 4
        hx = 24 + 5.5 * math.cos(ang) - 1
        hy = 29 + 5.5 * math.sin(ang) - 1
        kit.rect(im, (int(round(hx)), int(round(hy)), 2, 2), fill="night")
    kit.ellipse(im, (22, 27, 5, 5), fill="metal", outline="ink")
    kit.line(im, [(8, 49), (4, 51), (6, 54), (2, 55)], color="ink")   # 电话线
    kit.rect(im, (6, 49, 36, 6), fill="paper_sh", outline="ink")      # 底座
    return im


def reel_drive(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """100×130：开盘磁带机机柜，前面两个卷盘。"""
    im = kit.new_image(w, h, fill="key")
    kit.rounded_rect(im, (8, 8, 84, 108), radius=3, fill="metal", outline="ink")
    for y in (12, 14, 16):
        kit.line(im, [(14, y), (86, y)], color="metal_sh")
    kit.rounded_rect(im, (14, 22, 72, 56), radius=2, fill="night", outline="ink")
    # 两个卷盘
    kit.ellipse(im, (17, 28, 32, 32), fill="metal_sh", outline="ink")
    kit.ellipse(im, (22, 33, 22, 22), fill="night_sh", outline="metal_sh")
    kit.ellipse(im, (28, 39, 10, 10), fill="metal", outline="ink")
    kit.line(im, [(33, 40), (33, 47)], color="ink")
    kit.line(im, [(29, 44), (37, 44)], color="ink")
    kit.ellipse(im, (51, 28, 32, 32), fill="metal_sh", outline="ink")
    kit.ellipse(im, (56, 33, 22, 22), fill="night_sh", outline="metal_sh")
    kit.ellipse(im, (62, 39, 10, 10), fill="metal", outline="ink")
    kit.line(im, [(67, 40), (67, 47)], color="ink")
    kit.line(im, [(63, 44), (71, 44)], color="ink")
    kit.line(im, [(49, 52), (51, 52)], color="metal_sh")              # 走带路径
    kit.rect(im, (44, 58, 12, 14), fill="night_sh", outline="metal_sh")
    kit.rect(im, (46, 62, 8, 3), fill="gold")                         # 磁头
    # 控制按钮和指示灯
    for i in range(5):
        kit.rect(im, (16 + i * 12, 90, 8, 8), fill="metal", outline="ink")
        kit.points(im, [(19 + i * 12, 93)], color="metal_sh")
    kit.ellipse(im, (78, 90, 9, 7), fill="led_red", outline="ink")
    kit.ellipse(im, (78, 100, 9, 7), fill="led_grn", outline="ink")
    # 底座和机脚
    kit.rect(im, (8, 114, 84, 10), fill="metal_sh", outline="ink")
    kit.rect(im, (12, 123, 12, 6), fill="night_sh", outline="ink")
    kit.rect(im, (76, 123, 12, 6), fill="night_sh", outline="ink")
    return im


def toolbox(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """90×48：铁皮工具箱，红漆、提手、卡扣。"""
    im = kit.new_image(w, h, fill="key")
    kit.rounded_rect(im, (28, 1, 34, 6), radius=2, fill="wood_sh", outline="ink")   # 提把
    kit.rect(im, (32, 5, 4, 5), fill="metal", outline="ink")
    kit.rect(im, (54, 5, 4, 5), fill="metal", outline="ink")
    kit.rounded_rect(im, (8, 9, 74, 9), radius=2, fill="shirt_rd_sh", outline="ink")  # 盖
    kit.rounded_rect(im, (4, 17, 82, 24), radius=2, fill="shirt_rd", outline="ink")
    kit.rect(im, (16, 14, 7, 6), fill="metal", outline="ink")         # 卡扣
    kit.rect(im, (67, 14, 7, 6), fill="metal", outline="ink")
    kit.line(im, [(6, 29), (84, 29)], color="shirt_rd_sh")
    kit.rect(im, (4, 34, 82, 5), fill="shirt_rd_sh")
    kit.rect(im, (4, 39, 82, 8), fill="metal_sh", outline="ink")      # 底架
    return im


def chair(kit: pk.Kit, w: int, h: int) -> Image.Image:
    """44×76：木椅（侧前视图）。"""
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (7, 3, 5, 46), fill="wood", outline="ink")           # 后腿向上延长成背柱
    kit.rect(im, (32, 3, 5, 46), fill="wood", outline="ink")
    kit.rect(im, (7, 3, 30, 6), fill="wood", outline="ink")           # 顶横档
    kit.rect(im, (8, 15, 28, 6), fill="wood", outline="ink")          # 背板两条
    kit.rect(im, (8, 27, 28, 6), fill="wood", outline="ink")
    kit.rect(im, (11, 56, 4, 18), fill="wood_sh", outline="ink")      # 远侧两条腿
    kit.rect(im, (29, 56, 4, 18), fill="wood_sh", outline="ink")
    kit.rect(im, (3, 48, 38, 8), fill="wood", outline="ink")          # 座面
    kit.rect(im, (7, 56, 5, 20), fill="wood", outline="ink")          # 近侧两条腿
    kit.rect(im, (32, 56, 5, 20), fill="wood", outline="ink")
    kit.rect(im, (12, 66, 20, 3), fill="wood_sh", outline="ink")      # 撑档
    return im


PROPS: list[tuple[str, int, int, object]] = [
    ("booklet", 40, 56, booklet),
    ("magazine", 52, 70, magazine),
    ("chip8008", 44, 24, chip8008),
    ("chip1101", 40, 20, chip1101),
    ("pcb", 130, 80, pcb),
    ("pcb_stack", 120, 44, pcb_stack),
    ("teletype", 170, 130, teletype),
    ("front_panel", 170, 64, front_panel),
    ("soldering_iron", 48, 24, soldering_iron),
    ("solder_spool", 30, 30, solder_spool),
    ("pliers", 40, 20, pliers),
    ("multimeter", 56, 64, multimeter),
    ("parts_box", 90, 60, parts_box),
    ("parts_bin", 56, 44, parts_bin),
    ("paper_tape", 100, 26, paper_tape),
    ("pencil", 44, 10, pencil),
    ("graph_paper", 70, 56, graph_paper),
    ("envelope", 52, 34, envelope),
    ("money_jar", 36, 48, money_jar),
    ("radio_old", 80, 56, radio_old),
    ("telephone", 48, 56, telephone),
    ("reel_drive", 100, 130, reel_drive),
    ("toolbox", 90, 48, toolbox),
    ("chair", 44, 76, chair),
]


DETAILS = {
    "booklet": [("paper", "paper_sh", [(9, 9), (9, 44)]), ("paper", "white", [(11, 7), (35, 7)])],
    "magazine": [("white", "paper_sh", [(48, 21), (48, 65)]), ("dusk_or", "gold", [(10, 36), (44, 36)])],
    "chip8008": [("gold", "shirt_y_sh", [(11, 14), (33, 14)]), ("white", "paper_sh", [(8, 16), (39, 16)])],
    "chip1101": [("night", "night_sh", [(7, 13), (35, 13)]), ("night", "denim", [(7, 7), (33, 7)])],
    "pcb": [("shirt_gn", "shirt_gn_sh", [(8, 65), (121, 65)]),
            ("shirt_gn", "paper_sh", [(75, 19), (75, 27), (81, 27)]),
            ("shirt_gn", "paper_sh", [(37, 37), (37, 41), (45, 41)])],
    "pcb_stack": [("shirt_gn", "gold", [(33, y), (97, y)]) for y in (15, 24, 33, 40)],
    "teletype": [("paper", "paper_sh", [(55, 49), (153, 49), (153, 90)]),
                 ("paper", "wood", [(139, 54), (153, 54)]), ("paper", "wood", [(139, 56), (148, 56)]),
                 ("paper_sh", "metal_sh", [(111, 113), (134, 113)]), ("metal", "white", [(19, 49), (37, 49)])],
    "front_panel": [("night_sh", "night", [(6, 6), (6, 53), (163, 53)]),
                    ("night_sh", "metal_sh", [(14, 47), (97, 47)]),
                    ("night_sh", "metal_sh", [(119, 47), (159, 47)])],
    "soldering_iron": [("shirt_rd", "dusk_or", [(11, 14), (22, 14)]), ("metal", "metal_sh", [(30, 17), (41, 17)])],
    "solder_spool": [("metal", "white", [(6, 11), (9, 8), (14, 7)]),
                     ("metal", "white", [(9, 15), (12, 12), (16, 11)])],
    "pliers": [("metal", "white", [(20, 9), (22, 8)]), ("shirt_rd", "dusk_or", [(4, 15), (12, 15)])],
    "multimeter": [("white", "paper_sh", [(10, 19), (20, 19)]),
                   ("night", "denim", [(10, 33), (45, 33)]), ("metal", "white", [(24, 41), (27, 38)])],
    "parts_box": [("paper", "paper_sh", [(6, y), (83, y)]) for y in (20, 24, 47, 51)],
    "parts_bin": [("paper_sh", "wood", [(33, 34), (48, 34)]), ("paper_sh", "wood", [(35, 37), (46, 37)])],
    "paper_tape": [("white", "paper_sh", [(1, 22), (98, 22)])],
    "pencil": [("shirt_y", "gold", [(10, 5), (32, 5)]), ("skin_sh", "skin", [(40, 6), (42, 6)])],
    "graph_paper": [("white", "metal", [(12, 41), (23, 41), (26, 39), (36, 39)]),
                    ("white", "metal", [(40, 41), (56, 41)])],
    "envelope": [("paper_sh", "wood", [(4, 31), (19, 20)]), ("paper_sh", "wood", [(48, 31), (33, 20)])],
    "money_jar": [("sky", "white", [(11, 18), (11, 28)]), ("sky", "sky_sh", [(27, 15), (27, 41)]),
                  ("gold", "white", [(10, 29), (26, 29)])],
    "radio_old": [("paper_sh", "metal", [(9, y), (36, y)]) for y in (19, 25, 31, 37)],
    "telephone": [("paper", "paper_sh", [(12, 42), (16, 38), (33, 38), (38, 42)]),
                  ("paper", "white", [(11, 5), (36, 5)])],
    "reel_drive": [("metal_sh", "white", [(20, 36), (24, 31), (33, 29)]),
                   ("metal_sh", "white", [(54, 36), (58, 31), (67, 29)]),
                   ("metal", "metal_sh", [(16, 82), (78, 82)]), ("metal", "paper", [(16, 84), (50, 84)])],
    "toolbox": [("shirt_rd", "dusk_or", [(9, 21), (39, 21), (43, 20), (79, 20)]),
                ("shirt_rd", "shirt_rd_sh", [(55, 25), (61, 25), (64, 24)])],
    "chair": [("wood", "wood_sh", [(11, y), (23, y), (26, y - 1), (32, y - 1)]) for y in (7, 19, 31, 52)],
}


def finish_prop(kit: pk.Kit, im: Image.Image, prop_id: str) -> None:
    bevel(kit, im, (
        ("paper", "white", "paper_sh"),
        ("white", "white", "paper_sh"),
        ("metal", "white", "metal_sh"),
        ("wood", "gold", "wood_sh"),
        ("gold", "paper", "shirt_y_sh"),
        ("shirt_rd", "dusk_or", "shirt_rd_sh"),
        ("shirt_gn", "led_grn", "shirt_gn_sh"),
    ))
    for material, color, path in DETAILS[prop_id]:
        stroke(kit, im, material, color, path)
    if prop_id == "radio_old":
        timber(kit, im, (4, 7, 72, 46), "wood", "wood_sh")


def settle_bottom(kit: pk.Kit, im: Image.Image) -> Image.Image:
    """把整张图往下平移，让最下面一行非透明像素贴到画布底边。"""
    key = kit.color("key")
    px = im.load()
    lowest = -1
    for y in range(im.height - 1, -1, -1):
        if any(px[x, y] != key for x in range(im.width)):
            lowest = y
            break
    if lowest < 0 or lowest == im.height - 1:
        return im
    out = kit.new_image(im.width, im.height, fill="key")
    out.paste(im, (0, im.height - 1 - lowest))
    return out


def make_preview(images: list[tuple[str, Image.Image]], path: pathlib.Path) -> None:
    """把道具拼到深色底、放大 2 倍的预览图上，供 Read 检查。"""
    cols = 4
    cell_w = max(im.width for _, im in images) * 2 + 24
    cell_h = max(im.height for _, im in images) * 2 + 28
    rows = (len(images) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * cell_w, rows * cell_h), (44, 40, 36))
    from PIL import ImageDraw
    draw = ImageDraw.Draw(sheet)
    for i, (name, im) in enumerate(images):
        cx, cy = (i % cols) * cell_w, (i // cols) * cell_h
        big = im.resize((im.width * 2, im.height * 2), Image.Resampling.NEAREST)
        rgba = big.convert("RGBA")
        pixels = rgba.load()
        for yy in range(rgba.height):
            for xx in range(rgba.width):
                if pixels[xx, yy][:3] == (255, 0, 255):   # key 色当透明
                    pixels[xx, yy] = (0, 0, 0, 0)
        sheet.paste(rgba, (cx + 12, cy + 20), rgba)
        draw.text((cx + 10, cy + 4), name, fill=(240, 230, 200))
    sheet.save(path)


def main() -> int:
    kit = pk.load()
    OUT.mkdir(parents=True, exist_ok=True)
    images = []
    for prop_id, w, h, fn in PROPS:
        im = fn(kit, w, h)
        finish_prop(kit, im, prop_id)
        im = settle_bottom(kit, im)
        target = kit.save_image(im, OUT / f"{prop_id}.png", transparent="key")
        images.append((prop_id, im))
        print(f"{prop_id:<15} {im.width}x{im.height}  -> {target.name}")
    preview = pathlib.Path(tempfile.gettempdir()) / "mark8_props_preview.png"
    make_preview(images, preview)
    print(f"预览图：{preview}")
    print(f"结论：生成 {len(images)} 件道具")
    return 0


if __name__ == "__main__":
    sys.exit(main())
