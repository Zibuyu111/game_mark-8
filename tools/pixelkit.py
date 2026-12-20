"""pixelkit —— 《Mark-8：从一本手册到 HELLO WORLD》的画图库。

用法和例子见 tools/pixelkit.md。三条约定：

- 页面和素材图都是 P 模式，颜色只来自 style.json 的 palette。给颜色一律写调色板里的颜色名
  （或 #RRGGBB），不要写 (r, g, b) 的任意值；不在调色板里的颜色会直接报错。
- 文字一律是点阵：画在 P 模式的图上，不抗锯齿。不要自己用 ImageDraw 画字，用 kit.text。
- 矩形一律写成 (x, y, w, h)，左上角是原点，和 style.json 里版式的写法一致。

    import sys, pathlib
    sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[3] / "tools"))
    import pixelkit as pk

    kit = pk.load()                       # 读 style/style.json
    page = kit.new_page("row3", "p03")    # 版式 row3，页 id p03
    kit.save(page, "pages/act1/p03.png")
"""
from __future__ import annotations

import math
import os
import random
import re
import sys
from pathlib import Path
from typing import Callable, Iterable, Sequence

import numpy as np
from PIL import Image, ImageDraw, ImageFont

if __package__ in (None, ""):  # 被当作顶层模块导入时，也要能找到同目录的 mk8common
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import ToolError, find_root, read_json, resolve_path, style_catalog  # noqa: E402

__all__ = [
    "Kit", "Page", "Palette", "KitError", "PaletteError", "TextOverflow", "LayoutError",
    "load", "wrap_text", "count_chars",
]

Rect = tuple[int, int, int, int]  # (x, y, w, h)
Color = "str | int | tuple[int, int, int]"

_ID_RE = re.compile(r"^[a-z0-9_]+$")
_HEX_RE = re.compile(r"^#?([0-9A-Fa-f]{6})$")


class KitError(Exception):
    """用错了工具：参数不对、引用的东西不存在。信息里会说清怎么改。"""


class PaletteError(KitError):
    """颜色不在调色板里。"""


class TextOverflow(KitError):
    """文字超出上限：字数超了，或者气泡放不下。文字不能删改，只能调整摆法或告诉编剧。"""


class LayoutError(KitError):
    """东西放不进指定的格，或者伸到了格的外面。"""


def _hex_to_rgb(value: object) -> tuple[int, int, int]:
    match = _HEX_RE.match(str(value).strip()) if value is not None else None
    if not match:
        raise KitError(f"调色板里的 hex 要写成 #RRGGBB，现在是 {value!r}")
    h = match.group(1)
    return int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)


def _luminance(rgb: tuple[int, int, int]) -> float:
    r, g, b = rgb
    return 0.299 * r + 0.587 * g + 0.114 * b


def _ellipse_loop(box: Rect, inset: int = 0) -> list[tuple[int, int]]:
    """椭圆轮廓上连成一圈的所有像素。box 是 (x, y, w, h)，inset 是往里缩几像素。

    Pillow 自己画的椭圆轮廓在上下左右四个极点处会缺一两个像素，这里补一圈连着的。
    做法是横着扫一遍顶弧和底弧，再竖着扫一遍左弧和右弧，两部分并起来正好闭合。
    """
    x, y, w, h = box
    a = (w - 1) / 2 - inset
    b = (h - 1) / 2 - inset
    if a < 0 or b < 0:
        return []
    cx, cy = x + (w - 1) / 2, y + (h - 1) / 2
    points: set[tuple[int, int]] = set()
    for px in range(math.ceil(cx - a), math.floor(cx + a) + 1):
        t = (px - cx) / a if a else 0.0
        dy = b * math.sqrt(max(0.0, 1.0 - t * t))
        points.add((px, int(round(cy - dy))))
        points.add((px, int(round(cy + dy))))
    for py in range(math.ceil(cy - b), math.floor(cy + b) + 1):
        t = (py - cy) / b if b else 0.0
        dx = a * math.sqrt(max(0.0, 1.0 - t * t))
        points.add((int(round(cx - dx)), py))
        points.add((int(round(cx + dx)), py))
    return sorted(points)


def _draw_ellipse(draw: ImageDraw.ImageDraw, box: Rect, fill: int | None, outline: int | None, width: int = 1) -> None:
    """画椭圆，轮廓在四个极点处不缺像素。"""
    x, y, w, h = box
    draw.ellipse([x, y, x + w - 1, y + h - 1], fill=fill, outline=outline, width=width)
    if outline is not None:
        for inset in range(max(1, width)):
            loop = _ellipse_loop(box, inset)
            if loop:
                draw.point(loop, fill=outline)


# 角色的默认色。先按名字找（越靠前越优先），找不到再按明暗挑：墨色取最深的，纸和气泡取最浅的。
_ROLE_HINTS: dict[str, tuple[str, ...]] = {
    "ink": ("ink", "black", "line", "outline", "text", "charcoal", "dark", "night", "墨", "黑", "线", "描边"),
    "paper": ("paper", "bg", "background", "cream", "beige", "米黄", "纸", "底", "背景"),
    "bubble": ("white", "bubble", "paper", "cream", "light", "白", "气泡", "纸"),
    "highlight": ("white", "light", "highlight", "亮", "白"),
    "shade": ("gray", "grey", "shade", "tone", "shadow", "halftone", "mid", "灰", "影", "网"),
}


class Palette:
    """style.json 的 palette。index() 把颜色名换成序号，不在调色板里就报错。"""

    def __init__(self, entries: object) -> None:
        if not isinstance(entries, list) or not entries:
            raise KitError("style.json 的 palette 必须是非空数组")
        self.rgb_by_index: dict[int, tuple[int, int, int]] = {}
        self.name_by_index: dict[int, str] = {}
        for position, entry in enumerate(entries):
            if not isinstance(entry, dict):
                raise KitError(f"palette 的第 {position + 1} 项不是对象")
            index = entry.get("index", position)
            if not isinstance(index, int) or isinstance(index, bool):
                raise KitError(f"palette 的第 {position + 1} 项 index 不是整数：{index!r}")
            if index in self.rgb_by_index:
                raise KitError(f"palette 里 index {index} 重复")
            self.rgb_by_index[index] = _hex_to_rgb(entry.get("hex"))
            self.name_by_index[index] = str(entry.get("name", ""))
        count = len(self.rgb_by_index)
        if sorted(self.rgb_by_index) != list(range(count)):
            raise KitError("palette 的 index 必须从 0 连续编号")
        self.count = count
        self.by_name: dict[str, int] = {}
        self.by_rgb: dict[tuple[int, int, int], int] = {}
        for index in range(count):
            self.by_name.setdefault(self.name_by_index[index].lower(), index)
            self.by_rgb.setdefault(self.rgb_by_index[index], index)
        self.flat: list[int] = []
        for index in range(count):
            self.flat.extend(self.rgb_by_index[index])

    def index(self, color: Color) -> int:
        """颜色名、#RRGGBB、(r, g, b) 或已经是序号的整数 → 调色板序号。"""
        if isinstance(color, bool):
            raise PaletteError("颜色不要写 True/False")
        if isinstance(color, int):
            if color not in self.rgb_by_index:
                raise PaletteError(f"调色板里没有序号 {color}（只有 0 到 {self.count - 1}）")
            return color
        if isinstance(color, str):
            key = color.strip()
            if key.lower() in self.by_name:
                return self.by_name[key.lower()]
            match = _HEX_RE.match(key)
            if match:
                h = match.group(1)
                rgb = (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))
                if rgb in self.by_rgb:
                    return self.by_rgb[rgb]
            raise PaletteError(f"调色板里没有颜色 {color!r}，可用的有：" + "、".join(self.name_by_index[i] for i in range(self.count)))
        if isinstance(color, (tuple, list)) and len(color) == 3:
            rgb = tuple(int(v) for v in color)
            if rgb in self.by_rgb:
                return self.by_rgb[rgb]
            raise PaletteError(f"调色板里没有颜色 rgb{rgb}")
        raise PaletteError(f"看不懂的颜色写法：{color!r}，请写调色板里的颜色名")

    def matches(self, image: Image.Image) -> bool:
        """image 的前几种颜色是否和这份调色板一致。"""
        palette = image.getpalette() if image.mode == "P" else None
        return palette is not None and palette[: len(self.flat)] == self.flat


class _Box:
    """内部用的矩形：x, y 是左上角，x1, y1 是右下角再往外一格（不含）。"""

    __slots__ = ("x", "y", "w", "h")

    def __init__(self, x: int, y: int, w: int, h: int) -> None:
        self.x, self.y, self.w, self.h = int(x), int(y), int(w), int(h)

    @property
    def x1(self) -> int:
        return self.x + self.w

    @property
    def y1(self) -> int:
        return self.y + self.h

    @property
    def empty(self) -> bool:
        return self.w <= 0 or self.h <= 0

    def intersect(self, other: "_Box") -> "_Box":
        x0, y0 = max(self.x, other.x), max(self.y, other.y)
        x1, y1 = min(self.x1, other.x1), min(self.y1, other.y1)
        return _Box(x0, y0, max(0, x1 - x0), max(0, y1 - y0))

    def center(self) -> tuple[float, float]:
        return self.x + self.w / 2, self.y + self.h / 2

    def contains(self, px: float, py: float) -> bool:
        return self.x <= px < self.x1 and self.y <= py < self.y1

    def tuple(self) -> Rect:
        return self.x, self.y, self.w, self.h

    def __repr__(self) -> str:  # 报错信息里用
        return f"({self.x}, {self.y}, {self.w}, {self.h})"


class Page:
    """一页漫画。im 是 P 模式的图，画完交给 kit.save。"""

    def __init__(self, kit: "Kit", im: Image.Image, page_id: str | None, layout: str | None) -> None:
        self.kit = kit
        self.im = im
        self.id = page_id
        self.layout = layout

    @property
    def size(self) -> tuple[int, int]:
        return self.im.size

    @property
    def panels(self) -> list[str]:
        """这一页各格的 id：p03a、p03b……"""
        if not self.id:
            return []
        return [self.id + chr(ord("a") + i) for i in range(len(self.rects))]

    @property
    def rects(self) -> list[Rect]:
        if not self.layout:
            raise KitError("这一页没有指定版式，不能用格 id 定位")
        return self.kit.panel_rects(self.layout)

    def rect(self, panel_id: str) -> Rect:
        """某一格的 (x, y, w, h)。panel_id 写错了会报错并列出正确的 id。"""
        ids = self.panels
        if panel_id not in ids:
            raise KitError(f"页 {self.id} 没有格 {panel_id}，这一页的格是：" + "、".join(ids))
        return self.rects[ids.index(panel_id)]


# ---------- 折行 ----------

_NO_LINE_START = set("，。、；：！？）》」』”’…—·%,.;:!?)]}>")
_NO_LINE_END = set("（《「『“‘([{<")
_HALF_WORD_EXTRA = set("-+./:'\"")


def _is_half_word_char(ch: str) -> bool:
    return ch.isascii() and (ch.isalnum() or ch in _HALF_WORD_EXTRA)


def _units(text: str) -> list[str]:
    """切成不可再分的单位：半角单词整体算一个，全角一个字算一个。"""
    units: list[str] = []
    i, n = 0, len(text)
    while i < n:
        if _is_half_word_char(text[i]):
            j = i + 1
            while j < n and _is_half_word_char(text[j]):
                j += 1
            units.append(text[i:j])
            i = j
        else:
            units.append(text[i])
            i += 1
    return units


def _clusters(text: str) -> list[str]:
    """再加上避头尾：括号、引号这类不拆开。"""
    out: list[str] = []
    pending = ""
    for unit in _units(text):
        if unit and all(ch in _NO_LINE_END for ch in unit):
            pending += unit
            continue
        if unit and all(ch in _NO_LINE_START for ch in unit) and out and not pending:
            out[-1] += unit
            continue
        out.append(pending + unit)
        pending = ""
    if pending:
        if out:
            out[-1] += pending
        else:
            out.append(pending)
    return out


def _fit_chars(text: str, width_of: Callable[[str], float], max_px: float) -> int:
    lo, hi = 1, len(text)
    while lo < hi:
        mid = (lo + hi + 1) // 2
        if width_of(text[:mid]) <= max_px:
            lo = mid
        else:
            hi = mid - 1
    return lo


def wrap_text(text: str, width_of: Callable[[str], float], max_px: float) -> list[str]:
    """按像素宽度折行。显式的换行符保留；半角单词不拆；遵守避头尾。"""
    lines: list[str] = []
    for paragraph in text.split("\n"):
        if not paragraph:
            lines.append("")
            continue
        current = ""
        for cluster in _clusters(paragraph):
            if cluster == " ":
                if current:
                    current += " "
                continue
            trial = current + cluster
            if current.strip() and width_of(trial.rstrip()) > max_px:
                lines.append(current.rstrip())
                current = cluster.lstrip()
            else:
                current = trial
            while len(current) > 1 and width_of(current.rstrip()) > max_px:
                k = _fit_chars(current, width_of, max_px)
                lines.append(current[:k])
                current = current[k:].lstrip()
        lines.append(current.rstrip())
    return lines


def count_chars(text: str) -> int:
    """字数：不计空白。检查脚本和这里用同一个算法。"""
    return sum(1 for ch in text if not ch.isspace())


class Kit:
    """画图库的主对象：拿着 style.json 里的调色板、字体、版式和素材表。"""

    def __init__(self, style: dict, root: Path, style_path: Path) -> None:
        if not isinstance(style, dict):
            raise KitError("style.json 的顶层必须是对象")
        version = style.get("schemaVersion")
        if version != 1 or isinstance(version, bool):
            raise KitError(f"style.json 的 schemaVersion 是 {version!r}，pixelkit 只认识 1")
        self.style = style
        self.root = Path(root)
        self.style_path = Path(style_path)
        canvas = style.get("canvas")
        if not isinstance(canvas, dict):
            raise KitError("style.json 缺 canvas")
        self.width = int(canvas.get("width", 0))
        self.height = int(canvas.get("height", 0))
        scale = canvas.get("exportScale", 1)
        if not isinstance(scale, int) or isinstance(scale, bool) or scale < 1:
            raise KitError("canvas.exportScale 必须是正整数")
        self.export_scale = scale
        self.palette = Palette(style.get("palette"))
        self.fonts = style.get("fonts") if isinstance(style.get("fonts"), dict) else {}
        limits = style.get("limits")
        self.limits: dict = dict(limits) if isinstance(limits, dict) else {}
        catalog = style_catalog(style, self.root)
        self.layouts: dict[str, list[Rect]] = catalog["layouts"]
        self.layout_names = catalog["layout_names"]
        self.shots = catalog["shots"]
        self.characters = catalog["characters"]
        self.scenes = catalog["scenes"]
        self.props = catalog["props"]
        self._font_cache: dict[tuple, ImageFont.FreeTypeFont] = {}
        self._image_cache: dict[str, Image.Image] = {}
        self._roles: dict[str, int] = {}

    # ---------- 加载 ----------

    @staticmethod
    def load(path: str | os.PathLike[str] | None = None) -> "Kit":
        """读 style.json。不写路径就读 style/style.json。"""
        target = resolve_path(path or "style/style.json")
        if not target.is_file():
            raise KitError(f"找不到画风文件 {target}")
        style = read_json(target)
        root = Path(os.environ["MARK8_ROOT"]).resolve() if os.environ.get("MARK8_ROOT") else find_root(target)
        return Kit(style, root, target)

    # ---------- 调色板 ----------

    def color(self, color: Color) -> int:
        """颜色名或 #RRGGBB → 调色板序号。不在调色板里就报 PaletteError。"""
        return self.palette.index(color)

    def rgb(self, color: Color) -> tuple[int, int, int]:
        return self.palette.rgb_by_index[self.color(color)]

    def role(self, name: str) -> int:
        """按用途取默认色：ink（线条和字）、paper（底色）、bubble（气泡底）、highlight、shade（网点）。

        先按颜色名找（ink、black、paper、white、gray……），找不到就按明暗挑：墨色最深，纸和气泡最浅。
        """
        if name in self._roles:
            return self._roles[name]
        pal = self.palette
        hints = _ROLE_HINTS.get(name)
        chosen: int | None = None
        if hints:
            for hint in hints:
                for index in range(pal.count):
                    entry_name = pal.name_by_index[index].lower()
                    if entry_name == hint or (hint.isascii() and len(hint) > 2 and hint in entry_name):
                        chosen = index
                        break
                if chosen is not None:
                    break
        if chosen is None:
            order = sorted(range(pal.count), key=lambda i: _luminance(pal.rgb_by_index[i]))
            if name == "ink":
                chosen = order[0]
            elif name in ("paper", "bubble", "highlight"):
                chosen = order[-1]
            elif name == "shade":
                chosen = order[len(order) // 2] if pal.count > 2 else order[-1]
            else:
                raise KitError(f"没有叫 {name!r} 的默认色，可用：ink、paper、bubble、highlight、shade")
        self._roles[name] = chosen
        return chosen

    # ---------- 页面 ----------

    def new_page(self, layout: str | None = None, page_id: str | None = None, fill: Color | None = None) -> Page:
        """新建一页：P 模式，画布大小，装好调色板，底色默认是纸色。"""
        im = self.new_image(self.width, self.height, fill)
        if layout is not None and layout not in self.layouts:
            raise KitError(f"style.json 里没有版式 {layout!r}，可用：" + "、".join(self.layouts))
        return Page(self, im, page_id, layout)

    def new_image(self, width: int, height: int, fill: Color | None = None) -> Image.Image:
        """新建任意大小的 P 模式图（界面贴图用），装好调色板。"""
        if width <= 0 or height <= 0:
            raise KitError(f"图的尺寸要大于 0，现在是 {width}×{height}")
        im = Image.new("P", (int(width), int(height)))
        im.putpalette(self.palette.flat)
        index = self.color(self.role("paper") if fill is None else fill)
        ImageDraw.Draw(im).rectangle([0, 0, im.width - 1, im.height - 1], fill=index)
        return im

    def panel_rects(self, layout: str) -> list[Rect]:
        """某种版式下各格的 (x, y, w, h)，顺序和 style.json 里一致。"""
        if layout not in self.layouts:
            raise KitError(f"style.json 里没有版式 {layout!r}，可用：" + "、".join(self.layouts))
        return list(self.layouts[layout])

    # ---------- 内部：图、矩形、画笔 ----------

    def _image(self, page: Page | Image.Image) -> Image.Image:
        im = page.im if isinstance(page, Page) else page
        if im.mode != "P":
            raise KitError(f"只能在 P 模式的图上画（这张是 {im.mode} 模式）。文字画在别的模式上会带抗锯齿，检查脚本会拒收。")
        if not self.palette.matches(im):
            raise PaletteError("这张图的调色板和 style.json 不一致，请用 kit.new_page 或 kit.new_image 新建")
        return im

    def _box(self, page: Page | Image.Image, where: object) -> _Box:
        """where 可以是：None（整张图）、格 id、(x, y, w, h)。"""
        im = page.im if isinstance(page, Page) else page
        if where is None:
            return _Box(0, 0, im.width, im.height)
        if isinstance(where, str):
            if not isinstance(page, Page):
                raise KitError("用格 id 指定位置时，第一个参数要是由 kit.new_page 建的页")
            return _Box(*page.rect(where))
        try:
            x, y, w, h = (int(v) for v in where)
        except (TypeError, ValueError):
            raise KitError(f"矩形要写成 (x, y, w, h)，现在是 {where!r}") from None
        return _Box(x, y, w, h)

    def _draw(self, im: Image.Image) -> ImageDraw.ImageDraw:
        draw = ImageDraw.Draw(im)
        draw.fontmode = "1"  # 点阵：不抗锯齿，像素值只会是要画的颜色序号
        return draw

    def _ink(self, color: Color | None, default: str) -> int:
        return self.color(self.role(default) if color is None else color)

    @staticmethod
    def _pixels(points: Iterable[Sequence[float]]) -> list[tuple[int, int]]:
        return [(int(round(p[0])), int(round(p[1]))) for p in points]

    # ---------- 基本图形 ----------

    def fill(self, page: Page | Image.Image, where: object, color: Color = "paper") -> None:
        """把一块矩形填成一种颜色。where 见 _box 的说明。"""
        im = self._image(page)
        box = self._box(page, where)
        if box.empty:
            return
        self._draw(im).rectangle([box.x, box.y, box.x1 - 1, box.y1 - 1], fill=self.color(color))

    def rect(self, page: Page | Image.Image, box: Rect, fill: Color | None = None,
             outline: Color | None = None, width: int = 1) -> None:
        """画矩形。box 是 (x, y, w, h)。"""
        im = self._image(page)
        x, y, w, h = (int(v) for v in box)
        if w <= 0 or h <= 0:
            raise KitError(f"矩形的宽高要大于 0，现在是 {box!r}")
        self._draw(im).rectangle(
            [x, y, x + w - 1, y + h - 1],
            fill=None if fill is None else self.color(fill),
            outline=None if outline is None else self.color(outline),
            width=max(1, int(width)),
        )

    def rounded_rect(self, page: Page | Image.Image, box: Rect, radius: int,
                     fill: Color | None = None, outline: Color | None = None, width: int = 1) -> None:
        """画圆角矩形。"""
        im = self._image(page)
        x, y, w, h = (int(v) for v in box)
        if w <= 0 or h <= 0:
            raise KitError(f"矩形的宽高要大于 0，现在是 {box!r}")
        self._draw(im).rounded_rectangle(
            [x, y, x + w - 1, y + h - 1],
            radius=max(0, int(radius)),
            fill=None if fill is None else self.color(fill),
            outline=None if outline is None else self.color(outline),
            width=max(1, int(width)),
        )

    def ellipse(self, page: Page | Image.Image, box: Rect, fill: Color | None = None,
                outline: Color | None = None, width: int = 1) -> None:
        """画椭圆，填满 box。"""
        im = self._image(page)
        x, y, w, h = (int(v) for v in box)
        if w <= 0 or h <= 0:
            raise KitError(f"矩形的宽高要大于 0，现在是 {box!r}")
        _draw_ellipse(
            self._draw(im), (x, y, w, h),
            None if fill is None else self.color(fill),
            None if outline is None else self.color(outline),
            max(1, int(width)),
        )

    def line(self, page: Page | Image.Image, points: Sequence[Sequence[int]], color: Color = "ink",
             width: int = 1) -> None:
        """画折线。points 是 [(x, y), ...]。"""
        im = self._image(page)
        pts = self._pixels(points)
        if len(pts) < 2:
            raise KitError("画线至少要两个点")
        self._draw(im).line(pts, fill=self.color(color), width=max(1, int(width)), joint="curve")

    def polygon(self, page: Page | Image.Image, points: Sequence[Sequence[int]], fill: Color | None = None,
                outline: Color | None = None, width: int = 1) -> None:
        """画多边形。"""
        im = self._image(page)
        pts = self._pixels(points)
        if len(pts) < 3:
            raise KitError("多边形至少要三个点")
        self._draw(im).polygon(
            pts,
            fill=None if fill is None else self.color(fill),
            outline=None if outline is None else self.color(outline),
            width=max(1, int(width)) if outline is not None else 1,
        )

    def points(self, page: Page | Image.Image, points: Sequence[Sequence[int]], color: Color = "ink") -> None:
        """点一堆像素点。"""
        im = self._image(page)
        self._draw(im).point(self._pixels(points), fill=self.color(color))

    # ---------- 素材 ----------

    def asset_path(self, asset_id: str) -> Path:
        """按 id 找素材文件：场景、道具、角色设定图，或者直接写路径。找不到就报错。"""
        if asset_id in self.scenes:
            relative = self.scenes[asset_id].get("image")
        elif asset_id in self.props:
            relative = self.props[asset_id].get("image")
        elif asset_id in self.characters:
            relative = self.characters[asset_id].get("sheet")
        else:
            if not isinstance(asset_id, str):
                raise KitError(f"素材 id 要是字符串，现在是 {asset_id!r}")
            relative = asset_id
        if not isinstance(relative, str) or not relative:
            raise KitError(f"style.json 里素材 {asset_id!r} 没有写图片路径")
        path = Path(relative)
        if not path.is_absolute():
            path = self.root / path
        if not path.is_file():
            known = "、".join(sorted(self.scenes)) or "（没有）"
            raise KitError(f"找不到素材文件 {path}（id {asset_id!r}）。已登记的场景：{known}")
        return path

    def load_image(self, asset: str | os.PathLike[str]) -> Image.Image:
        """读素材图，返回 P 模式图的新副本。asset 写素材 id 或文件路径。"""
        path = self.asset_path(asset) if isinstance(asset, str) else Path(asset)
        if not path.is_file():
            raise KitError(f"找不到素材文件 {path}")
        key = str(path)
        cached = self._image_cache.get(key)
        if cached is None:
            try:
                with Image.open(path) as source:
                    source.load()
                    cached = source.copy()
            except OSError as exc:
                raise KitError(f"读不了素材图 {path}：{exc}") from None
            self._image_cache[key] = cached
        if cached.mode != "P":
            raise KitError(
                f"素材图 {path} 是 {cached.mode} 模式，要 P 模式（只用调色板的颜色）。"
                "用 kit.save_image 保存，或在 style/src 的脚本里用 kit.new_image 新建。")
        if not self.palette.matches(cached):
            raise PaletteError(f"素材图 {path} 的调色板和 style.json 不一致，请用同一份 style.json 重新生成")
        return cached.copy()

    def _transparent_index(self, image: Image.Image, transparent: Color | None, label: str) -> int | None:
        if transparent is None:
            value = image.info.get("transparency")
            if isinstance(value, int):
                return value
            if value is None:
                return None
            raise KitError(f"{label} 的透明设置不是单个序号，pixelkit 处理不了")
        return self.color(transparent)

    def blit(self, page: Page | Image.Image, img: Image.Image, x: int, y: int, *, scale: int = 1,
             flip: bool = False, anchor: str = "tl", where: object = None, box: Sequence[int] | None = None,
             transparent: Color | None = None) -> None:
        """把素材图贴到页面上。

        img      P 模式的素材图（kit.load_image 的结果）。
        x, y     贴图的位置，含义由 anchor 决定。
        anchor   两个字母：竖向 t/c/b（上/中/下），横向 l/c/r（左/中/右）。"bc" 表示底边中点落在 (x, y)。
        scale    整数倍放大（最近邻，不糊）。
        flip     水平翻转。
        where    限制在这块区域里（格 id 或矩形），伸出去的部分裁掉，不会盖到别的格。
        box      只取素材图里的这块 (x0, y0, x1, y1)。
        transparent  把这种颜色当透明。不写就看素材图自带的透明序号（kit.save_image 的 transparent）。
        """
        im = self._image(page)
        if img.mode != "P":
            raise KitError(f"素材图是 {img.mode} 模式，要 P 模式")
        if not self.palette.matches(img):
            raise PaletteError("素材图的调色板和 style.json 不一致")
        scale = int(scale)
        if scale < 1:
            raise KitError("scale 要是大于等于 1 的整数")
        transparent_index = self._transparent_index(img, transparent, "素材图")
        src = img
        if box is not None:
            try:
                x0, y0, x1, y1 = (int(v) for v in box)
            except (TypeError, ValueError):
                raise KitError(f"box 要写成 (x0, y0, x1, y1)，现在是 {box!r}") from None
            if x1 <= x0 or y1 <= y0:
                raise KitError(f"box 的右下要在左下…之外，也就是 x1 > x0、y1 > y0，现在是 {box!r}")
            src = src.crop((x0, y0, x1, y1))
        if flip:
            src = src.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        if scale != 1:
            src = src.resize((src.width * scale, src.height * scale), Image.Resampling.NEAREST)
        if len(anchor) != 2 or anchor[0] not in "tcbm" or anchor[1] not in "lcrm":
            raise KitError(f"anchor 要写成竖向 t/c/b 加横向 l/c/r，比如 \"bc\"，现在是 {anchor!r}")
        dx = int(round(x - src.width * {"l": 0, "c": 0.5, "m": 0.5, "r": 1}[anchor[1]]))
        dy = int(round(y - src.height * {"t": 0, "c": 0.5, "m": 0.5, "b": 1}[anchor[0]]))
        clip = self._box(page, where)
        self._paste(im, src, dx, dy, clip, transparent_index)

    def _paste(self, im: Image.Image, src: Image.Image, dx: int, dy: int, clip: _Box,
               transparent_index: int | None) -> None:
        """把 src 贴到 im 的 (dx, dy)，只留画布和 clip 之内的部分。全部按序号搬，不混色。"""
        x0, y0 = max(dx, clip.x, 0), max(dy, clip.y, 0)
        x1, y1 = min(dx + src.width, clip.x1, im.width), min(dy + src.height, clip.y1, im.height)
        if x0 >= x1 or y0 >= y1:
            return
        part = src.crop((x0 - dx, y0 - dy, x0 - dx + (x1 - x0), y0 - dy + (y1 - y0)))
        if transparent_index is None:
            im.paste(part, (x0, y0))
            return
        mask = np.where(np.asarray(part) == transparent_index, 0, 255).astype(np.uint8)
        im.paste(part, (x0, y0), Image.fromarray(mask, "L"))

    def _stamp(self, im: Image.Image, clip: _Box, color_index: int, paint: Callable[[ImageDraw.ImageDraw], None]) -> None:
        """先在一张和 clip 一样大的小图上画，再整块贴回去。伸到格外的线自动被裁掉。"""
        if clip.empty:
            return
        spare = 0 if color_index != 0 else 1
        if spare >= self.palette.count:
            raise KitError("调色板只有一种颜色，画不了线")
        layer = Image.new("P", (clip.w, clip.h), spare)
        layer.putpalette(self.palette.flat)
        paint(self._draw(layer))
        self._paste(im, layer, clip.x, clip.y, clip, spare)

    def scene(self, page: Page | Image.Image, scene_id: str, where: object = None, *, zoom: int = 1,
              offset: Sequence[int] = (0, 0), flip: bool = False, fit: str = "canvas") -> None:
        """把场景背景铺进一格。

        场景图是 480×640 的整页背景。fit="canvas"（默认）时，格是这整页背景上开的一扇窗：
        格在页面上的位置，就是它在背景图上取景的位置。fit="center" 时把背景图对齐到格的中心。
        offset 是取景之后整体的平移 (dx, dy)，zoom 是整数倍放大，flip 水平翻转。
        """
        im = self._image(page)
        clip = self._box(page, where)
        src = self.load_image(scene_id)
        if int(zoom) < 1:
            raise KitError("zoom 要是大于等于 1 的整数")
        if flip:
            src = src.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        if zoom != 1:
            src = src.resize((src.width * int(zoom), src.height * int(zoom)), Image.Resampling.NEAREST)
        cx, cy = clip.center()
        if fit == "canvas":
            dx, dy = 0, 0
        elif fit == "center":
            dx, dy = cx - src.width / 2, cy - src.height / 2
        else:
            raise KitError('fit 只能是 "canvas" 或 "center"')
        self._paste(im, src, int(round(dx + offset[0])), int(round(dy + offset[1])), clip, None)

    def prop(self, page: Page | Image.Image, prop_id: str, x: int, y: int, *, scale: int = 1,
             flip: bool = False, anchor: str = "tl", where: object = None, box: Sequence[int] | None = None,
             transparent: Color | None = None) -> None:
        """贴一件道具。x, y、anchor、where 的用法和 blit 一样。"""
        img = self.load_image(prop_id)
        self.blit(page, img, x, y, scale=scale, flip=flip, anchor=anchor, where=where, box=box,
                  transparent=transparent)

    def sheet_cell(self, page: Page | Image.Image, sheet: str, col: int, row: int, cell_w: int, cell_h: int,
                   x: int, y: int, *, scale: int = 1, flip: bool = False, anchor: str = "tl",
                   where: object = None, transparent: Color | None = None) -> None:
        """从一张网格设定图里取第 col 列、第 row 行（都从 0 数）的小图贴上去。"""
        img = self.load_image(sheet)
        if col < 0 or row < 0 or cell_w <= 0 or cell_h <= 0:
            raise KitError("col、row 要大于等于 0，格子尺寸要大于 0")
        if (col + 1) * cell_w > img.width or (row + 1) * cell_h > img.height:
            raise KitError(
                f"设定图 {img.width}×{img.height} 里没有第 {col} 列第 {row} 行的 {cell_w}×{cell_h} 格子")
        self.blit(page, img, x, y, scale=scale, flip=flip, anchor=anchor, where=where,
                  box=(col * cell_w, row * cell_h, (col + 1) * cell_w, (row + 1) * cell_h),
                  transparent=transparent)

    def cast(self, page: Page | Image.Image, who: str, x: int, y: int, *, facing: str = "front",
             pose: str | None = None, face: str | None = None, scale: int = 1, flip: bool = False,
             anchor: str = "bc", where: object = None, transparent: Color | None = None) -> None:
        """贴一个角色。

        who     style.json 里 characters 的 id。
        facing  朝向：front、side、back。side 的小图默认朝右，要朝左就 flip=True。
        pose    姿势，不写用 poses 的第一个；face 表情，不写用 faces 的第一个。
        anchor  默认 "bc"：脚底中点落在 (x, y)。

        设定图的排法约定：每个朝向一个区块，区块里一行一种姿势（顺序同 poses），一列一种表情
        （顺序同 faces）。区块的位置写在 style.json 这个角色条目的 sheetGrid 里：
        {"cellW": 72, "cellH": 112, "blocks": {"front": [0, 0], "side": [0, 8], "back": [0, 16]}}，
        blocks 里的两个数是 [行, 列]。不写 blocks 时，朝向从左到右依次排开。
        """
        entry = self.characters.get(who)
        if entry is None:
            raise KitError(f"style.json 里没有角色 {who!r}，可用：" + "、".join(sorted(self.characters)) or "（没有）")
        poses = [str(p) for p in entry.get("poses") or []]
        faces = [str(f) for f in entry.get("faces") or []]
        facings = [str(f) for f in entry.get("facing") or ["front", "side", "back"]]
        pose = pose if pose is not None else (poses[0] if poses else None)
        face = face if face is not None else (faces[0] if faces else None)
        if pose not in poses:
            raise KitError(f"角色 {who} 没有姿势 {pose!r}，可用：" + "、".join(poses))
        if face not in faces:
            raise KitError(f"角色 {who} 没有表情 {face!r}，可用：" + "、".join(faces))
        if facing not in facings:
            raise KitError(f"角色 {who} 没有朝向 {facing!r}，可用：" + "、".join(facings))
        grid = entry.get("sheetGrid") if isinstance(entry.get("sheetGrid"), dict) else None
        cell_w = int(grid.get("cellW", 0)) if grid else 0
        cell_h = int(grid.get("cellH", 0)) if grid else 0
        if cell_w <= 0 or cell_h <= 0:
            raise KitError(
                f"style.json 里角色 {who!r} 的条目没有可用的 sheetGrid（要有 cellW、cellH）。"
                "补上它，或者用 kit.sheet_cell 自己指定行列。")
        blocks = grid.get("blocks") if isinstance(grid.get("blocks"), dict) else {}
        if facing in blocks:
            row0, col0 = (int(v) for v in blocks[facing])
        else:
            row0, col0 = 0, facings.index(facing) * len(faces)
        col, row = col0 + faces.index(face), row0 + poses.index(pose)
        sheet = self.asset_path(who)
        self.sheet_cell(page, str(sheet), col, row, cell_w, cell_h, x, y, scale=scale, flip=flip,
                        anchor=anchor, where=where, transparent=transparent)

    # ---------- 文字 ----------

    def font(self, kind: str = "dialogue", size: int | None = None) -> ImageFont.FreeTypeFont:
        """取字体。kind 是 style.json 的 fonts 里的名字：dialogue、caption、sfx、code。"""
        spec = self.fonts.get(kind)
        if not isinstance(spec, dict):
            raise KitError(f"style.json 的 fonts 里没有 {kind!r}，可用：" + "、".join(sorted(self.fonts)) or "（没有）")
        path = Path(str(spec.get("file", "")))
        if not path.is_absolute():
            path = self.root / path
        if not path.is_file():
            raise KitError(f"字体文件不存在：{path}（style.json 的 fonts.{kind}.file）")
        px = int(size if size is not None else spec.get("size", 12))
        index = int(spec.get("index", 0) or 0)
        key = (str(path), px, index)
        font = self._font_cache.get(key)
        if font is None:
            try:
                font = ImageFont.truetype(str(path), px, index=index)
            except OSError as exc:
                raise KitError(f"字体 {path} 读不了（index {index}，{px} 像素）：{exc}") from None
            self._font_cache[key] = font
        return font

    def measure(self, text: str, font: str = "dialogue", size: int | None = None) -> int:
        """一行文字的像素宽度（向上取整）。"""
        return int(math.ceil(self.font(font, size).getlength(text)))

    def wrap(self, text: str, font: str = "dialogue", max_px: float | None = None,
             max_chars: int | None = None, size: int | None = None) -> list[str]:
        """自动折行。

        max_px     每行最宽多少像素。
        max_chars  每行最多几个字：一个汉字算一个，半角字符算半个。
        两个都给时取更严的那个。显式写的换行符会保留。
        """
        if max_px is None and max_chars is None:
            raise KitError("wrap 至少要给 max_px 或 max_chars")
        face = self.font(font, size)
        full = face.getlength("国") or 1
        limit = float(max_px) if max_px is not None else float("inf")
        if max_chars is not None:
            limit = min(limit, max_chars * full)
        return wrap_text(text, face.getlength, limit)

    def _block(self, lines: Sequence[str], font: str, size: int | None, line_h: int | None) -> tuple[int, int, int]:
        """一段文字占的宽、高和行高。"""
        face = self.font(font, size)
        ascent, descent = face.getmetrics()
        lh = int(line_h) if line_h else ascent + descent + 1
        width = max((self.measure(line, font, size) for line in lines), default=0)
        height = (len(lines) - 1) * lh + ascent + descent if lines else 0
        return width, height, lh

    @staticmethod
    def _anchor_xy(x: int, y: int, width: int, height: int, anchor: str) -> tuple[int, int]:
        if len(anchor) != 2 or anchor[0] not in "tcbm" or anchor[1] not in "lcrm":
            raise KitError(f"anchor 要写成竖向 t/c/b 加横向 l/c/r，比如 \"cm\"、\"bc\"，现在是 {anchor!r}")
        return (
            int(round(x - width * {"l": 0, "c": 0.5, "m": 0.5, "r": 1}[anchor[1]])),
            int(round(y - height * {"t": 0, "c": 0.5, "m": 0.5, "b": 1}[anchor[0]])),
        )

    def text(self, page: Page | Image.Image, x: int, y: int, s: str, font: str = "dialogue",
             color: Color | None = None, *, size: int | None = None, anchor: str = "tl", align: str = "left",
             line_h: int | None = None, outline: Color | None = None, outline_width: int = 1) -> Rect:
        """画点阵文字，返回文字占的矩形 (x0, y0, x1, y1)。

        s        文字，可以带换行符。不会自动折行，要折行先调 kit.wrap。
        font     dialogue、caption、sfx、code，或 style.json 的 fonts 里的别的名字。
        color    字色，默认墨色。outline 是描边色（音效字用）。
        anchor   文字块相对 (x, y) 的对齐：竖向 t/c/b 在前，横向 l/c/r 在后，默认 "tl"（左上角），"cm" 是正中。
        align    多行时的横向对齐：left、center、right。
        size     不写就用 style.json 里这种字体的字号。
        """
        im = self._image(page)
        lines = s.split("\n")
        width, height, lh = self._block(lines, font, size, line_h)
        x0, y0 = self._anchor_xy(int(round(x)), int(round(y)), width, height, anchor)
        face = self.font(font, size)
        ink = self._ink(color, "ink")
        draw = self._draw(im)
        if outline is not None:
            edge = self.color(outline)
            ow = max(1, int(outline_width))
            for dx in range(-ow, ow + 1):
                for dy in range(-ow, ow + 1):
                    if dx or dy:
                        self._text_lines(draw, face, lines, x0 + dx, y0 + dy, width, lh, align, edge)
        self._text_lines(draw, face, lines, x0, y0, width, lh, align, ink)
        return x0, y0, x0 + width, y0 + height

    def _text_lines(self, draw: ImageDraw.ImageDraw, face: ImageFont.FreeTypeFont, lines: Sequence[str],
                    x0: int, y0: int, width: int, lh: int, align: str, ink: int) -> None:
        for i, line in enumerate(lines):
            line_width = int(math.ceil(face.getlength(line)))
            if align == "center":
                lx = x0 + (width - line_width) // 2
            elif align == "right":
                lx = x0 + width - line_width
            else:
                lx = x0
            if line:
                draw.text((lx, y0 + i * lh), line, font=face, fill=ink)

    # ---------- 气泡、旁白框、音效字 ----------

    def _limit(self, key: str, fallback: int | None) -> int | None:
        value = self.limits.get(key)
        if isinstance(value, int) and not isinstance(value, bool) and value > 0:
            return value
        return fallback

    def _check_limit(self, kind: str, text: str, limit: int | None) -> None:
        if limit is not None and count_chars(text) > limit:
            raise TextOverflow(f"{kind}有 {count_chars(text)} 字，超过上限 {limit} 字：{text!r}")

    def _place(self, clip: _Box, width: int, height: int, at: object, margin: int,
               tip: tuple[float, float] | None) -> tuple[int, int]:
        """按 at 把一块 width×height 的东西摆进格的角上。返回左上角。"""
        if isinstance(at, (tuple, list)) and len(at) == 2:
            return int(round(at[0])), int(round(at[1]))
        if at is None or at == "auto":
            cx, cy = clip.center()
            horizontal = "r"
            vertical = "t"
            if tip is not None:
                horizontal = "r" if tip[0] < cx else "l"  # 尾巴在左半边，气泡靠右
                vertical = "t" if tip[1] >= cy else "b"  # 尾巴在下半边，气泡靠上
            at = vertical + horizontal
        if not isinstance(at, str) or len(at) != 2 or at[0] not in "tcbm" or at[1] not in "lcrm":
            raise KitError(f"at 要写成 t/c/b 加 l/c/r（比如 \"tr\"），或者写 (x, y)，现在是 {at!r}")
        x = clip.x + margin if at[1] == "l" else clip.x1 - width - margin if at[1] == "r" else clip.x + (clip.w - width) // 2
        y = clip.y + margin if at[0] == "t" else clip.y1 - height - margin if at[0] == "b" else clip.y + (clip.h - height) // 2
        return int(x), int(y)

    def _fit_check(self, clip: _Box, width: int, height: int, margin: int, what: str) -> None:
        if width > clip.w - 2 * margin or height > clip.h - 2 * margin:
            raise LayoutError(f"{what}是 {width}×{height}，放不进 {clip.w}×{clip.h} 的格里（留边 {margin}）")

    def _tail_hint(self, clip: _Box, tail: object) -> tuple[float, float] | None:
        """尾巴尖端的坐标；写的是方向简写时，按方向估一个点，用来决定气泡摆在哪一角。"""
        if tail is None:
            return None
        if isinstance(tail, (tuple, list)) and len(tail) == 2:
            return float(tail[0]), float(tail[1])
        if not isinstance(tail, str) or not tail or any(ch not in "ltrb" for ch in tail):
            raise KitError(f"tail 要写尖端坐标 (x, y)，或者方向 \"l\"、\"r\"、\"t\"、\"b\"、\"bl\"、\"tr\" 这类简写，现在是 {tail!r}")
        cx, cy = clip.center()
        has = set(tail)
        x = cx + (clip.w * 0.3 if "r" in has else -clip.w * 0.3 if "l" in has else 0)
        y = cy + (clip.h * 0.3 if "b" in has else -clip.h * 0.3 if "t" in has else 0)
        return x, y

    def _tail_tip(self, box: _Box, tail: object, length: int) -> tuple[float, float]:
        """尾巴尖端的坐标。方向简写按气泡自己的位置换算：从哪条边伸出去 length 像素。"""
        if isinstance(tail, (tuple, list)) and len(tail) == 2:
            return float(tail[0]), float(tail[1])
        cx, cy = box.center()
        has = set(tail)
        if "b" in has:
            return cx + (box.w * 0.3 if "r" in has else -box.w * 0.3 if "l" in has else 0), box.y1 + length
        if "t" in has:
            return cx + (box.w * 0.3 if "r" in has else -box.w * 0.3 if "l" in has else 0), box.y - length
        if "l" in has:
            return box.x - length, cy
        return box.x1 + length, cy

    @staticmethod
    def _tail_side(box: _Box, tip: tuple[float, float]) -> str:
        """尖端在气泡的哪一侧：l、r、t、b。"""
        cx, cy = box.center()
        dx, dy = tip[0] - cx, tip[1] - cy
        if dx == 0 and dy == 0:
            raise LayoutError("气泡尾巴的尖端不能和气泡中心重合")
        if abs(dx) * box.h > abs(dy) * box.w:
            return "r" if dx > 0 else "l"
        return "b" if dy > 0 else "t"

    def _tail_base(self, box: _Box, shape: str, radius: int, base_half: float,
                   tip: tuple[float, float]) -> tuple[tuple[int, int], tuple[int, int]]:
        """尾巴根的两个端点：落在气泡边上，朝着尖端的那一侧。base_half 是根的半宽。"""
        cx, cy = box.center()
        if shape == "ellipse":
            dx, dy = tip[0] - cx, tip[1] - cy
            rx, ry = max(1.0, box.w / 2), max(1.0, box.h / 2)
            phi = math.atan2(dy * rx, dx * ry)
            span = min(base_half, min(rx, ry) * 0.7) / ((rx + ry) / 2)
            return (
                (int(round(cx + rx * math.cos(phi - span))), int(round(cy + ry * math.sin(phi - span)))),
                (int(round(cx + rx * math.cos(phi + span))), int(round(cy + ry * math.sin(phi + span)))),
            )
        side = self._tail_side(box, tip)
        horizontal = side in "tb"
        room = ((box.w if horizontal else box.h) - 2 * max(0, radius)) / 2  # 这条边上直的部分的半长
        base_half = min(base_half, max(2.0, room - 1))  # 根不能比这条边还宽
        lo = (box.x if horizontal else box.y) + max(0, radius) + base_half
        hi = (box.x1 if horizontal else box.y1) - max(0, radius) - base_half
        target = tip[0] if horizontal else tip[1]
        along = target if lo <= target <= hi else (lo + hi) / 2  # 尖端对着的地方出了这条边，就摆在正中
        a, b = int(round(along - base_half)), int(round(along + base_half))
        if side == "b":
            return (a, box.y1 - 1), (b, box.y1 - 1)
        if side == "t":
            return (a, box.y), (b, box.y)
        if side == "l":
            return (box.x, a), (box.x, b)
        return (box.x1 - 1, a), (box.x1 - 1, b)

    def _draw_tail(self, draw: ImageDraw.ImageDraw, body: _Box, shape: str, radius: int, base_half: float,
                   tip: tuple[float, float], fill_i: int, edge_i: int, ow: int) -> None:
        """画带尾巴的气泡主体：先画尾巴，再画主体，最后把尾巴根那段轮廓抹掉，让两者连通。"""
        cx, cy = body.center()
        reach = math.hypot(tip[0] - cx, tip[1] - cy)
        base_half = max(float(base_half), min(18.0, reach / 8.0))  # 尾巴越长，根越宽，不然成了针
        p1, p2 = self._tail_base(body, shape, radius, base_half, tip)
        # 尖端不用一个点，用垂直于尾巴方向、相距 2 像素的两个点：尾巴头是钝的，不会细成一根线
        mx, my = (p1[0] + p2[0]) / 2, (p1[1] + p2[1]) / 2
        vx, vy = tip[0] - mx, tip[1] - my
        length = math.hypot(vx, vy) or 1.0
        nx, ny = -vy / length, vx / length
        head = self._pixels([(tip[0] + nx, tip[1] + ny), (tip[0] - nx, tip[1] - ny)])
        draw.polygon([p1, head[0], head[1], p2], fill=fill_i, outline=edge_i, width=ow)
        if shape == "ellipse":
            _draw_ellipse(draw, body.tuple(), fill_i, edge_i, ow)
            rx, ry = max(1.0, body.w / 2), max(1.0, body.h / 2)
            phi1 = math.atan2((p1[1] - cy) / ry, (p1[0] - cx) / rx)
            phi2 = math.atan2((p2[1] - cy) / ry, (p2[0] - cx) / rx)
            delta = (phi2 - phi1 + math.pi) % (2 * math.pi) - math.pi  # 从 p1 到 p2 的短弧；两个角可能分别落在 ±π 两侧
            if abs(delta) > 1e-6:
                # 两端各让出约 2.5 像素，保住尾巴边线和主体轮廓的交点。
                # 角度一律从 phi1 起算：尾巴朝左伸出时 p1、p2 分在 +π 和 -π 两边，直接在两者间插值会绕到对面去
                margin_angle = min(0.4, 2.5 / max(1.0, abs(delta) * (rx + ry) / 2)) * abs(delta)
                a0 = phi1 + math.copysign(margin_angle, delta)
                a1 = phi1 + delta - math.copysign(margin_angle, delta)
                arc = [
                    (int(round(cx + rx * math.cos(a))), int(round(cy + ry * math.sin(a))))
                    for a in (a0 + (a1 - a0) * k / 8 for k in range(9))
                ]
                draw.line(arc, fill=fill_i, width=ow + 2, joint="curve")
            return
        if shape == "rect" or radius <= 0:
            draw.rectangle([body.x, body.y, body.x1 - 1, body.y1 - 1], fill=fill_i, outline=edge_i, width=ow)
        else:
            draw.rounded_rectangle([body.x, body.y, body.x1 - 1, body.y1 - 1], radius=radius, fill=fill_i,
                                   outline=edge_i, width=ow)
        (x1, y1), (x2, y2) = p1, p2
        if y1 == y2:  # 尾巴从上边或下边伸出：轮廓带在这条边的内侧
            step = 1 if x2 >= x1 else -1
            for k in range(ow):
                edge_y = y1 - k if y1 == body.y1 - 1 else y1 + k
                draw.line([(x1 + step * ow, edge_y), (x2 - step * ow, edge_y)], fill=fill_i, width=1)
        else:  # 从左边或右边伸出
            step = 1 if y2 >= y1 else -1
            for k in range(ow):
                edge_x = x1 - k if x1 == body.x1 - 1 else x1 + k
                draw.line([(edge_x, y1 + step * ow), (edge_x, y2 - step * ow)], fill=fill_i, width=1)

    def bubble(self, page: Page | Image.Image, where: object, s: str, *, tail: object = None,
               at: object = "auto", shape: str = "round", font: str = "dialogue", fill: Color | None = None,
               outline: Color | None = None, outline_width: int = 1, color: Color | None = None,
               pad: Sequence[int] = (6, 4), margin: int = 4, max_chars: int | None = None,
               max_lines: int | None = None, size: int | None = None, line_h: int | None = None,
               radius: int = 7, base_half: int = 5, tail_length: int = 14) -> Rect:
        """画对白气泡，返回气泡主体的 (x, y, w, h)。

        where      气泡所在的格：格 id 或 (x, y, w, h)。气泡和尾巴都不会伸出这一格。
        s          台词，一个字都不能改。字数、行数超限或放不下会报 TextOverflow、LayoutError。
        tail       尾巴尖端的坐标 (x, y)，指向说话的人；也可以写方向简写 "bl"、"r"、"t"。None 是没有尾巴。
        at         气泡摆在格的哪一角："tl"、"tr"、"bl"、"br"、"tc"、"bc"，或者左上角坐标 (x, y)。
                   默认 "auto"：尾巴在哪半边，气泡就摆在相反的那半边。
        shape      "round"（圆角矩形，默认）、"rect"（直角）、"ellipse"（椭圆）。
        max_chars  每行最多几个字，默认取 style.json 的 limits.bubbleCharsPerLine。
        max_lines  最多几行，默认取 limits.dialogueLines。

        文字按 limits 自动折行、居中。后画的东西会盖住先画的，所以先画人物，再画气泡。
        """
        im = self._image(page)
        if shape not in ("round", "rect", "ellipse"):
            raise KitError('shape 只能是 "round"、"rect"、"ellipse"')
        clip = self._box(page, where)
        chars = self._limit("bubbleCharsPerLine", max_chars if max_chars is not None else 16)
        lines_max = self._limit("dialogueLines", max_lines if max_lines is not None else 3)
        self._check_limit("对白", s, self._limit("dialogueCharsPerBubble", None))
        room = max(1, clip.w - 2 * margin - 2 * pad[0])
        lines = self.wrap(s, font, max_px=room * 0.75 if shape == "ellipse" else room, max_chars=chars, size=size)
        if len(lines) > lines_max:
            raise TextOverflow(f"对白折成 {len(lines)} 行，超过上限 {lines_max} 行：{s!r}")
        width, height, lh = self._block(lines, font, size, line_h)
        if shape == "ellipse":
            # 椭圆两头窄：上下多留白，宽度按"装得下这块方方正正的文字"来算
            body_h = height + 2 * max(pad[1], 10)
            squeeze = 0.88 - (height / body_h) ** 2
            body_w = int(math.ceil(width / math.sqrt(max(0.05, squeeze))))
        else:
            body_w, body_h = width + 2 * pad[0], height + 2 * pad[1]
        self._fit_check(clip, body_w, body_h, margin, "气泡")
        fill_i = self._ink(fill, "bubble")
        edge_i = self._ink(outline, "ink")
        ink_i = self._ink(color, "ink")
        bx, by = self._place(clip, body_w, body_h, at, margin, self._tail_hint(clip, tail))
        body = _Box(bx, by, body_w, body_h)
        if bx < clip.x or by < clip.y or body.x1 > clip.x1 or body.y1 > clip.y1:
            raise LayoutError(
                f"气泡 {body_w}×{body_h} 摆在 ({bx}, {by})，伸出了格 {clip}。"
                "at 写成 \"tl\"、\"tr\"、\"bl\"、\"br\" 会让它自动贴着格角摆。")
        draw = self._draw(im)
        ow = max(1, int(outline_width))
        if tail is None:
            if shape == "ellipse":
                _draw_ellipse(draw, body.tuple(), fill_i, edge_i, ow)
            elif shape == "rect" or radius <= 0:
                draw.rectangle([bx, by, body.x1 - 1, body.y1 - 1], fill=fill_i, outline=edge_i, width=ow)
            else:
                draw.rounded_rectangle([bx, by, body.x1 - 1, body.y1 - 1], radius=radius, fill=fill_i,
                                       outline=edge_i, width=ow)
        else:
            tip = self._tail_tip(body, tail, tail_length)
            if shape == "ellipse":
                inside = ((tip[0] - (bx + body_w / 2)) / (body_w / 2)) ** 2 + ((tip[1] - (by + body_h / 2)) / (body_h / 2)) ** 2 <= 1.0
            else:
                inside = bx < tip[0] < body.x1 and by < tip[1] < body.y1
            if inside:
                raise LayoutError(f"气泡尾巴的尖端 ({tip[0]:.0f}, {tip[1]:.0f}) 落在气泡里面了：把气泡挪开，或者把尖端移远一点")
            if not clip.contains(tip[0], tip[1]):
                raise LayoutError(f"气泡尾巴的尖端 ({tip[0]:.0f}, {tip[1]:.0f}) 伸到了格 {clip} 的外面")
            self._draw_tail(draw, body, shape, radius, float(base_half), tip, fill_i, edge_i, ow)
        tx, ty = bx + (body_w - width) // 2, by + (body_h - height) // 2
        self.text(page, tx, ty, "\n".join(lines), font, ink_i, size=size, line_h=lh, align="center")
        return body.tuple()

    def caption(self, page: Page | Image.Image, where: object, s: str, *, at: str = "tl", font: str = "caption",
                fill: Color | None = None, outline: Color | None = None, color: Color | None = None,
                pad: Sequence[int] = (5, 3), margin: int = 3, max_width: int | None = None,
                size: int | None = None, line_h: int | None = None) -> Rect:
        """画旁白框：直角的方框，默认摆在格的左上角。返回框的 (x, y, w, h)。

        文字超过 limits.captionChars 个字，或者框放不进这一格，都会报错。
        """
        im = self._image(page)
        clip = self._box(page, where)
        self._check_limit("旁白", s, self._limit("captionChars", None))
        width_limit = min(clip.w - 2 * margin, max_width if max_width else clip.w)
        lines = self.wrap(s, font, max_px=width_limit - 2 * pad[0], size=size)
        width, height, lh = self._block(lines, font, size, line_h)
        box_w, box_h = width + 2 * pad[0], height + 2 * pad[1]
        self._fit_check(clip, box_w, box_h, margin, "旁白框")
        fill_i = self._ink(fill, "paper")
        x, y = self._place(clip, box_w, box_h, at, margin, None)
        self.rect(page, (x, y, box_w, box_h), fill=fill_i, outline=self._ink(outline, "ink"), width=1)
        self.text(page, x + pad[0], y + pad[1], "\n".join(lines), font, self._ink(color, "ink"), size=size, line_h=lh)
        return x, y, box_w, box_h

    def sfx(self, page: Page | Image.Image, where: object, s: str, x: int, y: int, *, anchor: str = "cm",
            font: str = "sfx", size: int | None = None, color: Color | None = None, outline: Color | None = None,
            outline_width: int = 1, angle: float = 0) -> Rect:
        """画音效字：黑体加描边。返回文字占的矩形 (x0, y0, x1, y1)。

        where    所在的格（格 id 或矩形），文字不能伸出这一格。
        x, y     文字块的位置，anchor 默认 "cm"（正中落在 (x, y) 上）。
        angle    顺时针转多少度。0 度直接画；转了就先画在小图上再用最近邻转过去，仍然是点阵。
        文字超过 limits.sfxChars 个字会报 TextOverflow。
        """
        im = self._image(page)
        clip = self._box(page, where)
        self._check_limit("音效字", s, self._limit("sfxChars", None))
        ink_i = self._ink(color, "highlight")
        edge_i = self._ink(outline, "ink")
        lines = s.split("\n")
        width, height, _ = self._block(lines, font, size, None)
        spare = 0
        if angle:
            # 转动会多出一圈透明边，所以先量一下转完的大小
            spare = next(i for i in range(self.palette.count) if i not in (ink_i, edge_i))
            pad = max(1, int(outline_width)) + 2
            probe = Image.new("L", (width + 2 * pad, height + 2 * pad), 0)
            turned_size = probe.rotate(-float(angle), resample=Image.Resampling.NEAREST, expand=True).size
        else:
            turned_size = (width, height)
        x0, y0 = self._anchor_xy(int(round(x)), int(round(y)), turned_size[0], turned_size[1], anchor)
        if x0 < clip.x or y0 < clip.y or x0 + turned_size[0] > clip.x1 or y0 + turned_size[1] > clip.y1:
            raise LayoutError(f"音效字 {s!r} 超出了格 {clip}，往格里面挪一点")
        if not angle:
            self.text(page, x0, y0, s, font, ink_i, size=size, align="center", outline=edge_i,
                      outline_width=outline_width)
            return x0, y0, x0 + width, y0 + height
        layer = Image.new("P", (width + 2 * pad, height + 2 * pad), spare)
        layer.putpalette(self.palette.flat)
        self.text(layer, pad, pad, s, font, ink_i, size=size, align="center", outline=edge_i, outline_width=outline_width)
        turned = layer.rotate(-float(angle), resample=Image.Resampling.NEAREST, expand=True)
        self._paste(im, turned, x0, y0, clip, spare)
        return x0, y0, x0 + turned.width, y0 + turned.height

    # ---------- 格线、网点、速度线 ----------

    def borders(self, page: Page | Image.Image, where: object = None, *, width: int = 2,
                color: Color | None = None, outside: bool = True) -> None:
        """画格线：给格子描一圈边。

        where    画哪些格：None 是这一页的每一格，也可以写一个格 id 或矩形。
        outside  True 画在格子外面（不占格子里面的一点地方，默认），False 画在格子里面。
        """
        im = self._image(page)
        ink = self._ink(color, "ink")
        w = max(1, int(width))
        draw = self._draw(im)
        boxes = [_Box(*r) for r in page.rects] if where is None and isinstance(page, Page) and page.layout else [self._box(page, where)]
        for box in boxes:
            if box.empty:
                continue
            if outside:
                draw.rectangle([box.x - w, box.y - w, box.x1 - 1 + w, box.y1 - 1 + w], outline=ink, width=w)
            else:
                draw.rectangle([box.x, box.y, box.x1 - 1, box.y1 - 1], outline=ink, width=w)

    def gutter(self, page: Page | Image.Image, color: Color | None = None) -> None:
        """把格子之外的地方（页边、格与格之间）填成一种颜色，默认纸色。

        场景、道具、人物贴上去时已经被裁在各自的格里；用 page.im 自己画出去的部分，
        画完这一笔就干净了。要在画格线之前画。
        """
        im = self._image(page)
        if not isinstance(page, Page) or not page.layout:
            raise KitError("kit.gutter 要由 kit.new_page(版式, 页 id) 建的页")
        fill_i = self._ink(color, "paper")
        inside = Image.new("L", im.size, 0)
        mdraw = ImageDraw.Draw(inside)
        for x, y, w, h in page.rects:
            mdraw.rectangle([x, y, x + w - 1, y + h - 1], fill=255)
        outside = Image.new("P", im.size, fill_i)
        outside.putpalette(self.palette.flat)
        im.paste(outside, (0, 0), inside.point(lambda v: 255 - v))

    def screentone(self, page: Page | Image.Image, where: object, color: Color | None = None, *, step: int = 4,
                   dot: int = 1, stagger: bool = True, box: Rect | None = None,
                   mask: Image.Image | None = None) -> None:
        """铺网点：每隔 step 像素点一个 dot×dot 的小点。

        where    铺在哪一格（或矩形）。
        box      只铺这一格里的这块小矩形 (x, y, w, h)，页面坐标。
        mask     一张 L 模式的图，只在它不是黑的地方铺点；大小等于这一格或整页。
        stagger  True 时隔一行错开半格，是常见的网点排法。
        """
        im = self._image(page)
        clip = self._box(page, where)
        region = clip if box is None else clip.intersect(_Box(*box))
        if region.empty:
            return
        step = max(2, int(step))
        dot = max(1, int(dot))
        ink = self._ink(color, "shade")
        xs: list[np.ndarray] = []
        ys: list[np.ndarray] = []
        rows = np.arange(region.y, region.y1, step)
        for number, y in enumerate(rows):
            offset = step // 2 if stagger and number % 2 else 0
            row = np.arange(region.x + offset, region.x1, step)
            for dy in range(dot):
                if y + dy >= region.y1:
                    continue
                for dx in range(dot):
                    col = row[row + dx < region.x1] + dx
                    xs.append(col)
                    ys.append(np.full(col.shape, y + dy, dtype=np.int64))
        if not xs:
            return
        px = np.concatenate(xs)
        py = np.concatenate(ys)
        if mask is not None:
            if mask.size == im.size:
                mask = mask.crop(region.tuple())
            elif mask.size != (region.w, region.h):
                raise KitError(f"mask 的大小要等于这一格 {region.w}×{region.h} 或整页 {im.width}×{im.height}，现在是 {mask.size}")
            keep = np.asarray(mask.convert("L"))[py - region.y, px - region.x] > 0
            px, py = px[keep], py[keep]
        if px.size:
            self._draw(im).point(list(zip(px.tolist(), py.tolist())), fill=ink)

    def speedlines(self, page: Page | Image.Image, where: object, center: Sequence[float] | None = None, *,
                   color: Color | None = None, count: int = 48, inner: float = 24, width: int = 1,
                   seed: int = 0, reach: tuple[float, float] = (0.6, 1.0), min_len: float = 6) -> None:
        """集中线：从格的四周射向中心，靠中心的 inner 像素之内留空。

        center   焦点，默认格的中心。seed 换一个数就换一种排法。
        reach    线尾到格边的距离比例范围，(0.6, 1.0) 表示停在离格边 0 到 40% 的地方。
        """
        im = self._image(page)
        clip = self._box(page, where)
        if clip.empty:
            return
        ink = self._ink(color, "ink")
        cx, cy = clip.center() if center is None else (float(center[0]), float(center[1]))
        rng = random.Random(int(seed))
        count = max(1, int(count))
        lines: list[tuple] = []

        def paint(draw: ImageDraw.ImageDraw) -> None:
            for a, b in lines:
                draw.line([a, b], fill=ink, width=max(1, int(width)))

        for i in range(count):
            angle = 2 * math.pi * (i + rng.random() * 0.9) / count
            ca, sa = math.cos(angle), math.sin(angle)
            tx = min(((clip.x1 - cx) / ca) if ca > 0 else ((clip.x - cx) / ca) if ca < 0 else math.inf, math.inf)
            ty = min(((clip.y1 - cy) / sa) if sa > 0 else ((clip.y - cy) / sa) if sa < 0 else math.inf, math.inf)
            far = min(tx, ty)
            if far <= 0:
                continue
            start = max(float(inner), far * rng.uniform(0.0, 0.3))
            end = far * rng.uniform(*reach)
            if end - start < min_len:
                continue
            lines.append(((cx + ca * start, cy + sa * start), (cx + ca * end, cy + sa * end)))
        lines = [(self._pixels([a])[0], self._pixels([b])[0]) for a, b in lines]
        lines = [((a[0] - clip.x, a[1] - clip.y), (b[0] - clip.x, b[1] - clip.y)) for a, b in lines]
        self._stamp(im, clip, ink, paint)

    def streaks(self, page: Page | Image.Image, where: object, *, direction: str = "h", color: Color | None = None,
                count: int = 12, seed: int = 0, thickness: int = 1, min_len: float = 0.3) -> None:
        """速度线：一格里水平的短横线（direction="v" 是竖线）。先画它，再画人物。"""
        im = self._image(page)
        clip = self._box(page, where)
        if clip.empty:
            return
        if direction not in ("h", "v"):
            raise KitError('direction 只能是 "h" 或 "v"')
        ink = self._ink(color, "ink")
        rng = random.Random(int(seed))
        segments: list[tuple] = []

        def paint(draw: ImageDraw.ImageDraw) -> None:
            for a, b in segments:
                draw.line([a, b], fill=ink, width=max(1, int(thickness)))

        for _ in range(max(0, int(count))):
            length = int(clip.w * rng.uniform(min_len, 1.0)) if direction == "h" else int(clip.h * rng.uniform(min_len, 1.0))
            if direction == "h":
                y = int(rng.uniform(0, clip.h))
                x = int(rng.uniform(0, max(0, clip.w - length)))
                segments.append(((x, y), (x + length, y)))
            else:
                x = int(rng.uniform(0, clip.w))
                y = int(rng.uniform(0, max(0, clip.h - length)))
                segments.append(((x, y), (x, y + length)))
        self._stamp(im, clip, ink, paint)

    # ---------- 保存与导出 ----------

    def check_image(self, im: Image.Image, *, label: str = "图") -> None:
        """保存前自检：P 模式、调色板没被改、没有用到调色板以外的序号。"""
        if im.mode != "P":
            raise KitError(f"{label}是 {im.mode} 模式，必须是 P 模式")
        if not self.palette.matches(im):
            raise PaletteError(f"{label}的调色板和 style.json 不一致（是不是往调色板里加了颜色？）")
        used = np.unique(np.asarray(im))
        stray = [int(v) for v in used if int(v) >= self.palette.count]
        if stray:
            raise PaletteError(f"{label}用到了调色板以外的序号 {stray}，调色板只有 {self.palette.count} 色")

    def save(self, page: Page | Image.Image, path: str | os.PathLike[str]) -> Path:
        """保存页图（P 模式 PNG）。保存前自检：大小等于画布，颜色都来自调色板。有问题就报错，不写出坏图。"""
        im = page.im if isinstance(page, Page) else page
        self.check_image(im, label="页图")
        if im.size != (self.width, self.height):
            raise KitError(f"页图是 {im.width}×{im.height}，画布是 {self.width}×{self.height}")
        return self.save_image(im, path)

    def save_image(self, im: Image.Image, path: str | os.PathLike[str], transparent: Color | None = None) -> Path:
        """保存任意大小的 P 模式 PNG（素材图、界面贴图）。

        transparent  把这种颜色记成透明色。之后 kit.blit、kit.cast、kit.prop 贴它时会自动跳过这种颜色。
        """
        if im.mode != "P":
            raise KitError(f"图是 {im.mode} 模式，只能保存 P 模式")
        target = resolve_path(path)
        target.parent.mkdir(parents=True, exist_ok=True)
        out = im if transparent is None else im.copy()
        if transparent is not None:
            out.info["transparency"] = self.color(transparent)
        out.save(target, format="PNG")
        return target

    def export_texture(self, im: Image.Image) -> Image.Image:
        """按 canvas.exportScale 用最近邻放大，转成 RGB（给 Unity 用）。不改动原图。"""
        if im.mode != "P":
            raise KitError(f"图是 {im.mode} 模式，只能是 P 模式")
        scale = self.export_scale
        if scale != 1:
            im = im.resize((im.width * scale, im.height * scale), Image.Resampling.NEAREST)
        else:
            im = im.copy()
        im.info.pop("transparency", None)
        return im.convert("RGB")


def load(path: str | os.PathLike[str] | None = None) -> Kit:
    """读 style.json，得到 Kit。不写路径就读 style/style.json。"""
    return Kit.load(path)
