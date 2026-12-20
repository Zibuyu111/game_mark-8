"""按 story/story.json 渲染全部页图。

用法::

    zcode-python -B -X utf8 tools/render_pages.py              # 画全部
    zcode-python -B -X utf8 tools/render_pages.py p07 p08      # 只画这几页
    zcode-python -B -X utf8 tools/render_pages.py --list       # 只列出页、格数和节点

可选 --story、--out（默认 pages/）。
story/staging-overrides.json 可以按页、按格覆盖演出数据（和格里的 stage 同构，null 表示不动）：

    {"p07": {"p07b": {"zoom": 2, "cast": [null, {"x": 210}], "bubbles": ["tr"]}}}

每一格的画法见 docs/staging.md。渲染脚本只读 scene、shot、cast、props、stage、texts，不读 picture。
一格里出了问题（不认识的词、气泡放不下、文字超长），这一格用占位图顶上并在最后列出来，退出码 1。
"""
from __future__ import annotations

import argparse
import json
import math
import os
import sys
import traceback
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

import pixelkit as pk  # noqa: E402
from mk8common import Report, ToolError, find_root, read_json, rel, resolve_path  # noqa: E402
from pixelkit import KitError, LayoutError, PaletteError, TextOverflow  # noqa: E402

SHOT_ZOOM = {"wide": 1, "medium": 2, "close": 3, "up": 2, "insert": 3}
SHOT_SCALE = {"wide": 1, "medium": 2, "close": 3, "up": 2, "insert": 1}
FIGURE = 66            # 站姿小图的高度（像素）
HEAD = 68              # 脚底到头顶
TABLE_HIDDEN = 0.38    # 坐在桌后的人被桌沿挡住的部分（占身高的比例）
TAIL = 16              # 气泡尾巴伸出气泡的长度。不管说话的人离得多远，尾巴都这么长，只指个方向
AT_X = {"left": 0.25, "center": 0.5, "right": 0.75}


class _R:
    """格子的矩形：(x, y, w, h)，左上角是原点。"""
    def __init__(self, x: int, y: int, w: int, h: int) -> None:
        self.x, self.y, self.w, self.h = int(x), int(y), int(w), int(h)
        self.x1, self.y1 = self.x + self.w, self.y + self.h

    def __iter__(self):
        yield from (self.x, self.y, self.w, self.h)   # pixelkit 的 where 接受 (x, y, w, h)


def _rect4(box) -> tuple[int, int, int, int]:
    """pixelkit 返回的矩形有的是 (x, y, w, h) 元组，有的带 x、y、w、h 属性，统一成 (x, y, w, h)。"""
    if hasattr(box, "x"):
        return int(box.x), int(box.y), int(box.w), int(box.h)
    x, y, w, h = box
    return int(x), int(y), int(w), int(h)


def _short_tail(body: tuple[int, int, int, int], tx: float, ty: float, clip) -> tuple[float, float]:
    """气泡尾巴的尖端（格内坐标）：从气泡中心朝说话的人看过去，伸出气泡边 TAIL 像素。

    人就在气泡边上时指到他跟前为止；尖端夹在格里，头顶被格的上边切掉的人也能指。
    """
    bx, by, bw, bh = body
    cx, cy = bx + bw / 2, by + bh / 2
    tx = min(max(tx, 1.0), clip.w - 2.0)
    ty = min(max(ty, 1.0), clip.h - 2.0)
    dx, dy = tx - cx, ty - cy
    dist = math.hypot(dx, dy)
    if dist < 1:
        return tx, ty
    t = min((bw / 2) / abs(dx) if dx else float("inf"), (bh / 2) / abs(dy) if dy else float("inf"))
    reach = max(3.0, min(TAIL, dist - t * dist))
    return cx + dx / dist * (t * dist + reach), cy + dy / dist * (t * dist + reach)


def _stage_of(panel: dict, override: object) -> dict:
    stage = dict(panel.get("stage") or {})
    if isinstance(override, dict):
        for key, value in override.items():
            if value is not None:
                stage[key] = value
    return stage


def _at_index(items: object, k: int) -> dict:
    if isinstance(items, list) and k < len(items) and isinstance(items[k], dict):
        return items[k]
    return {}


def _mapping(rect, zoom: int, scene: dict, feet_y: int | None, scale: int, has_fg: bool, shift: tuple[int, int]) -> tuple[int, int]:
    """背景怎么摆：返回 (u, v)，即背景图上落在格中心的那个点（逻辑像素）。

    有前景（桌子、柜台）的场景，桌沿放在人物脚底往上 TABLE_HIDDEN 个身高的地方，桌后的
    人物就只露出上半身。没有前景的场景，地平线放在人物的脚底。zoom 大于 1 时以格中心为锚点放大。
    """
    ay = rect.y + rect.h / 2
    if has_fg:
        edge = feet_y - TABLE_HIDDEN * FIGURE * scale if feet_y is not None else ay + 0.2 * rect.h
        v = float(scene.get("fgTop", 360)) - (edge - ay - shift[1]) / zoom
    else:
        ground = feet_y if feet_y is not None else ay + 0.3 * rect.h
        v = float(scene.get("ground", 448)) - (ground - ay - shift[1]) / zoom
    u = 180.0 - shift[0] / zoom
    return int(round(u)), int(round(v))


def _draw_cast(kit: pk.Kit, page: pk.Page, item: tuple, rect) -> None:
    _, _, member, x, y, facing, flip, scale, _front = item
    kit.cast(page, member["who"], x, y, facing=facing, pose=member.get("pose"), face=member.get("face"),
             scale=scale, flip=flip, anchor="bc", where=rect)


def _hit(a: tuple, b: tuple) -> bool:
    """两个 (x0, y0, x1, y1) 矩形有没有压在一起。"""
    return a[0] < b[2] and b[0] < a[2] and a[1] < b[3] and b[1] < a[3]


def _clip_box(box: tuple, rect) -> tuple:
    """把矩形夹进格里。"""
    return (max(box[0], rect.x), max(box[1], rect.y), min(box[2], rect.x1), min(box[3], rect.y1))


_FIGURE_CACHE: dict = {}


def _figure_boxes(kit: pk.Kit, who: str, facing: str, pose: str, face: str) -> tuple[tuple, tuple]:
    """角色小图在 72×112 的格里实际占了哪一块（去掉四周的透明边）：(身体, 头)。

    头只看身体最上面 26 行里画了东西的那一段，伸手指人的姿势就不会把胳膊也算进头的宽度。
    """
    entry = kit.characters[who]
    grid = entry["sheetGrid"]
    row0, col0 = grid["blocks"][facing]
    col, row = col0 + entry["faces"].index(face), row0 + entry["poses"].index(pose)
    key = (who, col, row)
    if key not in _FIGURE_CACHE:
        cw, ch = int(grid["cellW"]), int(grid["cellH"])
        cell = kit.load_image(kit.asset_path(who)).crop((col * cw, row * ch, (col + 1) * cw, (row + 1) * ch))
        xs, ys = [], []
        px = cell.load()
        key_i = kit.color("key")
        for yy in range(ch):
            for xx in range(cw):
                if px[xx, yy] != key_i:
                    xs.append(xx)
                    ys.append(yy)
        if not xs:
            _FIGURE_CACHE[key] = ((0, 0, cw, ch), (0, 0, cw, 26))
        else:
            top = min(ys)
            hx = [x for x, y in zip(xs, ys) if y < top + 26]
            _FIGURE_CACHE[key] = ((min(xs), top, max(xs) + 1, max(ys) + 1), (min(hx), top, max(hx) + 1, top + 26))
    return _FIGURE_CACHE[key]


def _figure_rects(kit: pk.Kit, item: tuple, rect) -> tuple[tuple, tuple]:
    """一个角色在格里的身体矩形和头部矩形，格内坐标 (x0, y0, x1, y1)。"""
    _, _, member, x, y, facing, flip, scale, _front = item
    pose = member.get("pose") or "stand"
    face = member.get("face") or "neutral"
    grid = kit.characters[member["who"]]["sheetGrid"]
    cw, ch = int(grid["cellW"]), int(grid["cellH"])
    out = []
    for (bx0, by0, bx1, by1) in _figure_boxes(kit, member["who"], facing, pose, face):
        left = cw - bx1 if flip else bx0
        box = (x - cw * scale / 2 + left * scale, y - ch * scale + by0 * scale,
               x - cw * scale / 2 + (left + bx1 - bx0) * scale, y - ch * scale + by1 * scale)
        clipped = _clip_box(box, rect)
        out.append((clipped[0] - rect.x, clipped[1] - rect.y, clipped[2] - rect.x, clipped[3] - rect.y))
    return out[0], out[1]


def _anchored(W: int, H: int, bw: int, bh: int, at: str, margin: int) -> tuple[int, int]:
    """格子八个位置代号（tl、tc、tr、ml、mr、bl、bc、br）换成左上角坐标。"""
    x = margin if at[1] == "l" else W - bw - margin if at[1] == "r" else (W - bw) / 2
    y = margin if at[0] == "t" else H - bh - margin if at[0] == "b" else (H - bh) / 2
    return int(round(x)), int(round(y))


def _bubble_spots(W: int, H: int, bw: int, bh: int, fig: tuple | None, margin: int) -> list[tuple[int, int]]:
    """气泡可以摆的左上角位置，从最想用的往下排：先贴着说话的人，再是格子的八个位置。"""
    spots: list[tuple[int, int]] = []

    def add(x: float, y: float) -> None:
        px = min(max(int(round(x)), margin), W - bw - margin)
        py = min(max(int(round(y)), margin), H - bh - margin)
        if (px, py) not in spots:
            spots.append((px, py))

    if fig:
        body, head = fig
        add((head[0] + head[2]) / 2 - bw / 2, head[1] - bh - 3)              # 头顶上方
        inward = 1 if (head[0] + head[2]) / 2 < W / 2 else -1
        for side in (inward, -inward):                                         # 头的旁边，先靠格子中间那一侧
            add(head[2] + 4 if side > 0 else head[0] - bw - 4, head[1] - 4)
        add((body[0] + body[2]) / 2 - bw / 2, body[3] + 4)                     # 脚下
    for at in ("tl", "tr", "bl", "br", "tc", "bc", "ml", "mr"):
        add(*_anchored(W, H, bw, bh, at, margin))
    return spots


def render_panel(kit: pk.Kit, page: pk.Page, rect, panel: dict, stage: dict, problems: list, where: str,
                 warnings: list | None = None) -> None:
    shot = panel.get("shot") or "wide"
    scene_id = panel.get("scene")
    scene = kit.scenes.get(scene_id)
    if scene is None:
        raise KitError(f"场景 {scene_id!r} 不在 style.json 里")

    zoom = stage.get("zoom")
    zoom = int(zoom) if isinstance(zoom, int) and zoom >= 1 else SHOT_ZOOM.get(shot, 1)

    fg_top = scene.get("fgTop")
    has_fg = isinstance(fg_top, int) and 0 < fg_top < kit.height
    # ---------- 人物：先算位置 ----------
    cast = [m for m in (panel.get("cast") or []) if isinstance(m, dict)]
    stage_cast = stage.get("cast") if isinstance(stage.get("cast"), list) else []
    placed = []
    for k, member in enumerate(cast):
        st = _at_index(stage_cast, k)
        who = member.get("who")
        if who not in kit.characters:
            raise KitError(f"角色 {who!r} 不在 style.json 里")
        scale = st.get("scale")
        scale = int(scale) if isinstance(scale, int) and scale >= 1 else SHOT_SCALE.get(shot, 1)
        if shot == "wide" and rect.h >= 150 and "scale" not in st:
            scale = 2                                   # 不满一格高的“全景”里，人放大到 2 倍才看得清
        x = st.get("x")
        if not isinstance(x, int):
            x = int(round(rect.x + rect.w * AT_X.get(st.get("at", "center"), 0.5)))
        y = st.get("y")
        front = bool(st.get("front", False))        # front：站在桌子、柜台前面的人，画在前景之后
        if has_fg and not front:
            feet = rect.y + 0.12 * rect.h + FIGURE * scale
            feet = min(feet, rect.y1 - 6)
            default_y = int(round(feet))
        else:
            default_y = int(rect.y1 - 10)
        # 剧本里写 448（地面）或 470（桌后）是“按默认摆”的意思；其余值要落在这一格附近才算数
        if (not isinstance(y, int) or y == int(scene.get("ground", 448)) or y >= 460
                or y < rect.y - 4 or y > rect.y1 + 60):
            y = default_y
        facing = st.get("facing", "front")
        if facing not in kit.characters[who].get("facing", ["front", "side", "back"]):
            facing = "front"
        placed.append((y, k, member, x, y, facing, bool(st.get("flip", False)), scale, front))
    placed.sort(key=lambda t: (t[0], t[1]))
    behind = [t for t in placed if not t[8]]

    # ---------- 背景 ----------
    first = behind[0] if behind else None
    if has_fg and zoom > 2:
        zoom = 2
    shift = stage.get("shift") if isinstance(stage.get("shift"), list) and len(stage.get("shift")) == 2 else (0, 0)
    shift = (int(shift[0]), int(shift[1]))
    u, v = _mapping(rect, zoom, scene, first[4] if first else None, first[7] if first else 1, has_fg, shift)
    offset = stage.get("offset")
    ox, oy = (0, 0)
    if isinstance(offset, list) and len(offset) == 2:
        ox, oy = int(offset[0]), int(offset[1])
    src_w, src_h = kit.width * zoom, kit.height * zoom
    cx, cy = rect.x + rect.w / 2, rect.y + rect.h / 2
    kit.scene(page, scene_id, where=rect, zoom=zoom, fit="center",
              offset=(int(round(src_w / 2 - u * zoom + ox)), int(round(src_h / 2 - v * zoom + oy))))
    top_left = (int(round(cx - u * zoom + ox)), int(round(cy - v * zoom + oy)))
    edge_y = (first[4] - TABLE_HIDDEN * FIGURE * first[7]) if (has_fg and first) else (cy + 0.2 * rect.h + oy)

    # ---------- 道具 ----------
    props = [p for p in (panel.get("props") or []) if isinstance(p, str)]
    stage_props = stage.get("props") if isinstance(stage.get("props"), list) else []
    prop_boxes: list[tuple] = []       # 道具在格里的矩形 (x0, y0, x1, y1)，格内坐标；气泡尽量别盖住它们
    for k, prop_id in enumerate(props):
        if prop_id not in kit.props:
            raise KitError(f"道具 {prop_id!r} 不在 style.json 里")
        st = _at_index(stage_props, k)
        scale = st.get("scale")
        default_scale = 3 if shot == "insert" else 1
        scale = int(scale) if isinstance(scale, int) and scale >= 1 else default_scale
        x, y = st.get("x"), st.get("y")
        if not isinstance(x, int):
            x = int(round(rect.x + rect.w / 2))
        if not isinstance(y, int):
            y = int(round(edge_y + 6)) if (has_fg and shot != "insert") else int(rect.y1 - 12 if shot == "insert" else rect.y1 - 16)
        if "x" not in st and len(props) > 1 and shot != "insert":
            slot = props.index(prop_id) - (len(props) - 1) / 2      # 几件道具沿桌面均匀排开
            x = int(round(rect.x + rect.w * (0.5 + slot * 0.5 / max(1, len(props) - 1))))
        if shot == "insert" and "y" not in st:
            kit.prop(page, prop_id, int(round(cx)), int(round(cy)), scale=scale, flip=bool(st.get("flip", False)), anchor="cc", where=rect)
            px, py, anchor = int(round(cx)), int(round(cy)), "cc"
        else:
            kit.prop(page, prop_id, x, y, scale=scale, flip=bool(st.get("flip", False)), anchor="bc", where=rect)
            px, py, anchor = x, y, "bc"
        pw, ph = kit.load_image(prop_id).size
        top = py - ph * scale if anchor == "bc" else py - ph * scale / 2
        label = st.get("label")             # 道具上贴字（电传打出来的字）：labelAt 是文字左上角在道具图上的位置
        if isinstance(label, str) and label:
            at = st.get("labelAt")
            lx, ly = (int(at[0]), int(at[1])) if isinstance(at, list) and len(at) == 2 else (0, 0)
            x0 = int(round(px - pw * scale / 2 + lx * scale))      # 道具都是横向居中摆放的
            y0 = int(round(top + ly * scale))
            lw = int(st.get("labelW") or 0) * scale
            for i, line in enumerate(label.split("\n")):
                dx = (lw - kit.measure(line, font="code", size=12 * scale)) // 2 if lw else 0
                kit.text(page, x0 + dx, y0 + i * 12 * scale, line, font="code", color="ink", size=12 * scale)
        clipped = _clip_box((px - pw * scale / 2, top, px + pw * scale / 2, top + ph * scale), rect)
        prop_boxes.append((clipped[0] - rect.x, clipped[1] - rect.y, clipped[2] - rect.x, clipped[3] - rect.y))

    # ---------- 人物 ----------
    figures: dict = {}                 # who -> (身体矩形, 头部矩形)
    for item in placed:
        figures.setdefault(item[2]["who"], _figure_rects(kit, item, rect))
    for item in behind:
        _draw_cast(kit, page, item, rect)

    # ---------- 前景：桌沿、柜台 ----------
    if has_fg:
        # 前景就是背景图从桌面的远端往下的那一段：盖在人物上，人物就在桌子后面了
        fg = kit.load_image(scene_id).crop((0, int(fg_top), kit.width, kit.height))
        kit.blit(page, fg, top_left[0], top_left[1] + int(fg_top) * zoom, scale=zoom, where=rect)
    for item in placed:
        if item[8]:
            _draw_cast(kit, page, item, rect)

    # ---------- 文字 ----------
    texts = [t for t in (panel.get("texts") or []) if isinstance(t, dict) and t.get("text")]
    bubbles = stage.get("bubbles") if isinstance(stage.get("bubbles"), list) else []
    W, H = rect.w, rect.h
    occupied: list[tuple] = []        # 格内已经被文字占住的矩形 (x0, y0, x1, y1)
    margin = 4

    def cost(box: tuple, whom: object) -> float:
        """文字框摆在这里有多不好：压住别的文字最糟，其次是别的角色、说话的人的头、道具，最后是离说话的人远。"""
        total = 0.0
        total += sum(1000 for o in occupied if _hit(box, o))
        for other, (body, head) in figures.items():
            if _hit(box, head):
                total += 300 if other == whom else 600
            elif _hit(box, body):
                total += 40 if other == whom else 400
        total += sum(20 for pb in prop_boxes if _hit(box, pb))
        fig = figures.get(whom)
        if fig is not None:
            head = fig[1]
            total += math.hypot((box[0] + box[2]) / 2 - (head[0] + head[2]) / 2,
                                (box[1] + box[3]) / 2 - head[1]) / 8
        return total

    def local(body) -> tuple:
        """pixelkit 返回的矩形（页面坐标）换成格内坐标的 (x0, y0, x1, y1)。"""
        bx, by, bw, bh = _rect4(body)
        return (bx - rect.x, by - rect.y, bx + bw - rect.x, by + bh - rect.y)

    n_dialogue = 0
    for t in texts:
        kind, s_text = t.get("kind", "caption"), str(t["text"])
        if kind == "caption":
            # 旁白默认在左上角；压着人的脸、道具时，依次看右上、左下、右下哪个更干净
            scratch = kit.new_image(W, H, fill="key")
            _, _, bw, bh = _rect4(kit.caption(scratch, (0, 0, W, H), s_text, at="tl"))
            best = None
            for at in ("tl", "tr", "bl", "br"):
                px, py = _anchored(W, H, bw, bh, at, 3)
                score = cost((px, py, px + bw, py + bh), None)
                if best is None or score < best[1]:
                    best = (at, score)
            occupied.append(local(kit.caption(page, rect, s_text, at=best[0])))
        elif kind == "sfx":
            x, y = t.get("x"), t.get("y")
            if not isinstance(x, int) or not isinstance(y, int):
                x, y = int(round(cx)), int(round(rect.y + rect.h * 0.3))
            half = kit.measure(s_text, font="sfx") // 2 + 6     # 音效字按正中摆放，夹进格子里
            x = min(max(x, rect.x + half), rect.x1 - half)
            y = min(max(y, rect.y + 12), rect.y1 - 12)
            kit.sfx(page, rect, s_text, int(x), int(y))
            occupied.append((x - rect.x - half, y - rect.y - 11, x - rect.x + half, y - rect.y + 11))
        else:
            who = t.get("who")
            fig = figures.get(who)
            n_dialogue += 1
            scratch = kit.new_image(W, H, fill="key")
            _, _, bw, bh = _rect4(kit.bubble(scratch, (0, 0, W, H), s_text, tail=None, at="tl"))
            explicit = bubbles[n_dialogue - 1] if n_dialogue - 1 < len(bubbles) else None
            chosen, best = None, None
            for px, py in _bubble_spots(W, H, bw, bh, fig, margin):
                score = cost((px, py, px + bw, py + bh), who)
                if isinstance(explicit, str) and (px, py) == _anchored(W, H, bw, bh, explicit, margin):
                    score -= 2000                            # 演出数据里点名的位置优先
                if best is None or score < best:
                    chosen, best = (px, py), score
            if os.environ.get("MK8_DEBUG"):
                print(f"[bubble] {where} {s_text!r} size {bw}x{bh} -> {chosen} cost {best:.0f}")
                print("    occupied", [tuple(round(v) for v in o) for o in occupied])
                print("    figures", {k: v for k, v in figures.items()})
                print("    props", [tuple(round(v) for v in o) for o in prop_boxes])
                print("    spots", [(sp, round(cost((sp[0], sp[1], sp[0] + bw, sp[1] + bh), who))) for sp in _bubble_spots(W, H, bw, bh, fig, margin)])
            tip = None
            if fig:
                head = fig[1]
                tip = _short_tail((chosen[0], chosen[1], bw, bh), (head[0] + head[2]) / 2, head[1] + 4, rect)
            layer = kit.new_image(W, H, fill="key")
            body = kit.bubble(layer, (0, 0, W, H), s_text, tail=tip, at=chosen)
            kit.blit(page, layer, rect.x, rect.y, where=rect, transparent="key")
            occupied.append((chosen[0] - 2, chosen[1] - 2, chosen[0] + bw + 2, chosen[1] + bh + 2))
            if best >= 1000 and warnings is not None:
                warnings.append(f"{where}：对白 {s_text!r} 压住了别的文字")


def placeholder(kit: pk.Kit, page: pk.Page, rect, message: str) -> None:
    kit.fill(page.im, (rect.x, rect.y, rect.w, rect.h), color="paper_sh")
    lines = kit.wrap(message, font="caption", max_px=rect.w - 16)[:5]
    y = rect.y + 8
    for line in ["[这一格没能画出来]"] + lines:
        kit.text(page, rect.x + 8, y, line, font="caption", color="ink")
        y += 14


def render_page(kit: pk.Kit, story: dict, page_id: str, act: str, out_dir: Path, overrides: dict, problems: list,
                warnings: list | None = None) -> int:
    spec = story["pages"][page_id]
    layout = spec.get("layout")
    page = kit.new_page(layout, page_id)
    panels = spec.get("panels") or []
    rects = page.rects
    if len(panels) != len(rects):
        problems.append(f"{page_id}：剧本里有 {len(panels)} 格，版式 {layout!r} 有 {len(rects)} 格")
    for i, panel in enumerate(panels[: len(rects)]):
        pid = page.panels[i]
        rect = _R(*page.rect(pid))
        page_over = overrides.get(page_id, {}) if isinstance(overrides.get(page_id), dict) else {}
        over = page_over.get(pid)
        if over is None:
            over = overrides.get("*", {}).get(pid) if isinstance(overrides.get("*"), dict) else None
        try:
            render_panel(kit, page, rect, panel, _stage_of(panel, over), problems, f"{page_id} 第 {i + 1} 格", warnings)
        except (KitError, PaletteError, LayoutError, TextOverflow, ToolError, KeyError, TypeError, ValueError) as exc:
            placeholder(kit, page, rect, f"{exc.__class__.__name__}: {exc}")
            problems.append(f"{pid}：{exc.__class__.__name__}: {exc}")
    kit.borders(page, width=2)
    target = out_dir / act / f"{page_id}.png"
    kit.save(page, target)
    return len(panels)


def ordered_pages(story: dict) -> list[tuple[str, str]]:
    out = []
    for act in story.get("acts", []):
        for pid in act.get("pages", []):
            if pid in story.get("pages", {}):
                out.append((pid, act["id"]))
    return out


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(description="按 story.json 渲染页图")
    parser.add_argument("pages", nargs="*", help="页 id；不写就全部")
    parser.add_argument("--story", default=None)
    parser.add_argument("--out", default=None)
    parser.add_argument("--list", action="store_true", help="只列出页和格数")
    args = parser.parse_args(argv)
    story_path = resolve_path(args.story or "story/story.json")
    story = read_json(story_path)
    kit = pk.load()
    out_dir = resolve_path(args.out) if args.out else find_root(story_path) / "pages"
    override_path = story_path.parent / "staging-overrides.json"
    overrides = read_json(override_path) if override_path.is_file() else {}
    order = ordered_pages(story)
    if args.list:
        for pid, act in order:
            spec = story["pages"][pid]
            print(f"{pid}  {act:<5} {spec.get('layout', ''):<6} {len(spec.get('panels') or [])} 格  → {spec.get('next')}")
        print(f"共 {len(order)} 页，{sum(len(story['pages'][p].get('panels') or []) for p, _ in order)} 格，"
              f"{len(story.get('nodes', {}))} 个节点")
        return 0
    wanted = set(args.pages)
    problems: list[str] = []
    warnings: list[str] = []
    count = panels = 0
    for pid, act in order:
        if wanted and pid not in wanted:
            continue
        panels += render_page(kit, story, pid, act, Path(out_dir), overrides, problems, warnings)
        count += 1
    print(f"渲染了 {count} 页、{panels} 格 → {rel(Path(out_dir))}")
    for line in warnings:
        print("  ! ", line)
    if problems:
        print(f"有 {len(problems)} 个问题：")
        for line in problems:
            print("  -", line)
        return 1
    print("没有问题")
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
