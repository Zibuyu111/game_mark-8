"""从 story/story.json 画分支图 out/branch-map.png（另外每一幕单独出一张 out/branch-map-actN.png）。

用法::

    zcode-python -B -X utf8 tools/branch_map.py

画法：四幕像漫画一样排成两行两列，幕内从上到下按阅读顺序排页，每一格是一页；
选项节点紧跟在它的入口页后面，答对或剧情选项通向的页留在中轴上，支线往右岔出去再汇回来；
岔子页画在节点左边，用虚线标出"看完回到入口页"。跨幕的去向写成标签（"→ 第二幕 p10"）。
读不了 story.json 就退出码 1。剧情没通过 tools/check_story.py 时也能画，只是图会怪。
"""
from __future__ import annotations

import argparse
import math
import sys
from collections import Counter
from dataclasses import dataclass, field
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from PIL import Image, ImageDraw, ImageFont  # noqa: E402

from mk8common import ToolError, find_root, locate, out_path, read_json, rel  # noqa: E402

COL_W, ROW_H = 120, 58
BOX_W, BOX_H = 94, 34
NODE_W, NODE_H = 124, 40
GAPX = 6
MARGIN = 22
LANE_GAP = 26
HEADER_H = 40

FALLBACK = {
    "paper": (242, 230, 201), "cream": (250, 243, 224), "ink": (42, 26, 18), "brown": (91, 50, 32),
    "orange": (217, 108, 42), "green": (47, 93, 58), "red": (200, 50, 43), "gray": (108, 100, 89),
    "gold": (224, 168, 60),
}
ACT_WORDS = ["第一幕", "第二幕", "第三幕", "第四幕"]


@dataclass
class Vertex:
    vid: str
    kind: str          # page | node
    style: str         # page | start | end | feedback | story | knowledge | code
    sub: str
    lane: int
    row: int
    col: int
    box: tuple[int, int, int, int] = (0, 0, 0, 0)

    @property
    def cx(self) -> float:
        return (self.box[0] + self.box[2]) / 2

    @property
    def cy(self) -> float:
        return (self.box[1] + self.box[3]) / 2


@dataclass
class Edge:
    src: str
    dst: str
    kind: str          # next | story | correct | code | wrong | return | chain
    label: str = ""


@dataclass
class Lane:
    index: int
    act_id: str
    name: str
    rows: list[dict] = field(default_factory=list)
    left_cols: int = 1
    right_cols: int = 1
    width: int = 0
    height: int = 0
    vertices: list[Vertex] = field(default_factory=list)
    edges: list[Edge] = field(default_factory=list)
    tags: dict[str, list[str]] = field(default_factory=dict)  # vid -> 外部去向/来路的标签
    incomings: dict[str, list[str]] = field(default_factory=dict)


class Story:
    def __init__(self, data: dict) -> None:
        self.data = data
        self.pages: dict[str, dict] = {k: v for k, v in (data.get("pages") or {}).items() if isinstance(v, dict)} \
            if isinstance(data.get("pages"), dict) else {}
        self.nodes: dict[str, dict] = {k: v for k, v in (data.get("nodes") or {}).items() if isinstance(v, dict)} \
            if isinstance(data.get("nodes"), dict) else {}
        self.acts: list[dict] = [a for a in data.get("acts") or [] if isinstance(a, dict)]

    def options(self, node: dict) -> list[dict]:
        options = node.get("options")
        return [o for o in options if isinstance(o, dict)] if isinstance(options, list) else []

    def feedback_chains(self, node: dict) -> list[tuple[str, list[str]]]:
        out = []
        for option in self.options(node):
            feedback = option.get("feedback")
            if isinstance(feedback, dict) and isinstance(feedback.get("pages"), list):
                pages = [p for p in feedback["pages"] if isinstance(p, str)]
                if pages:
                    out.append((str(option.get("id")), pages))
        return out


def layout(story: Story) -> tuple[list[Lane], int, int]:
    pages, nodes, acts = story.pages, story.nodes, story.acts
    lane_count = max(1, len(acts))
    act_index = {str(act.get("id")): i for i, act in enumerate(acts)}
    lane_of_page = {pid: act_index.get(str(page.get("act")), lane_count - 1) for pid, page in pages.items()}
    entry: dict[str, str] = {}
    for pid, page in pages.items():
        nxt = page.get("next")
        if nxt in nodes and nxt not in entry:
            entry[str(nxt)] = pid
    indeg: Counter = Counter()
    for page in pages.values():
        if isinstance(page.get("next"), str) and page["next"] in pages:
            indeg[page["next"]] += 1
    for node in nodes.values():
        if node.get("kind") == "code":
            if isinstance(node.get("leadsTo"), str) and node["leadsTo"] in pages:
                indeg[node["leadsTo"]] += 1
        for option in story.options(node):
            if isinstance(option.get("leadsTo"), str) and option["leadsTo"] in pages:
                indeg[option["leadsTo"]] += 1
    feedback_pages = {p for node in nodes.values() for _, chain in story.feedback_chains(node) for p in chain}
    node_lane = {nid: lane_of_page.get(entry[nid], act_index.get(str(node.get("act")), 0)) for nid, node in nodes.items()}

    lanes = [Lane(i, str(acts[i].get("id")) if i < len(acts) else f"act{i + 1}",
                  str(acts[i].get("name")) if i < len(acts) else "") for i in range(lane_count)]
    pos: dict[str, tuple[int, int, int]] = {}  # vid -> (lane, row, col)

    for lane in lanes:
        # 支线：节点的第二个及以后的去向，连同它往后单线连着的页，放到右边的列
        branch_col: dict[str, int] = {}
        for nid, node in nodes.items():
            if node_lane[nid] != lane.index:
                continue
            targets: list[str] = []
            if node.get("kind") == "code":
                continue
            for option in story.options(node):
                if option.get("kind") == "feedback" or (isinstance(option.get("feedback"), dict) and option.get("correct") is False):
                    continue
                if isinstance(option.get("leadsTo"), str):
                    targets.append(option["leadsTo"])
            for column, target in enumerate(targets):
                if column == 0:
                    continue
                current = target
                while (current in pages and current not in feedback_pages and indeg.get(current, 0) <= 1
                       and lane_of_page.get(current) == lane.index and current not in branch_col):
                    branch_col[current] = column
                    current = pages[current].get("next")
        lane.right_cols = max([1, *[c + 1 for c in branch_col.values()]])
        listed = [str(p) for p in (acts[lane.index].get("pages") if lane.index < len(acts) else []) if p in pages]
        listed += [pid for pid in pages if pid not in listed and lane_of_page[pid] == lane.index and pid not in feedback_pages]
        for pid in listed:
            if pid in feedback_pages:
                continue
            row = len(lane.rows)
            pos[pid] = (lane.index, row, branch_col.get(pid, 0))
            lane.rows.append({"page": pid})
            nxt = pages[pid].get("next")
            if nxt in nodes and node_lane[nxt] == lane.index and nxt not in pos:
                node = nodes[nxt]
                pos[nxt] = (lane.index, row + 1, 0)
                lane.rows.append({"node": nxt})
                column = -1
                for option_id, chain in story.feedback_chains(node):
                    for fb in chain:
                        pos[fb] = (lane.index, row + 1, column)
                        column -= 1
                lane.left_cols = max(lane.left_cols, -column)
        # 这一幕的节点如果入口页不在这一幕，补在最后，免得丢
        for nid, node in nodes.items():
            if node_lane[nid] == lane.index and nid not in pos:
                pos[nid] = (lane.index, len(lane.rows), 0)
                lane.rows.append({"node": nid})

    style_of_page = {}
    start = story.data.get("startPage")
    ending = (story.data.get("ending") or {}).get("page") if isinstance(story.data.get("ending"), dict) else None
    for pid in pages:
        style_of_page[pid] = "feedback" if pid in feedback_pages else "end" if pid == ending else "start" if pid == start else "page"
    kind_label = {"story": "剧情", "knowledge": "知识", "code": "编程"}

    for vid, (lane_index, row, col) in pos.items():
        lane = lanes[lane_index]
        if vid in pages:
            page = pages[vid]
            sub = ""
            if vid in feedback_pages:
                owners = [oid for nid, node in nodes.items() for oid, chain in story.feedback_chains(node) if vid == chain[0]]
                sub = f"← {owners[0]} × 答错" if owners else "← 答错"
            elif page.get("next") == "END":
                sub = "结局"
            elif vid == start:
                sub = "起点"
            lane.vertices.append(Vertex(vid, "page", style_of_page[vid], sub, lane_index, row, col))
        else:
            node = nodes[vid]
            lane.vertices.append(Vertex(vid, "node", str(node.get("kind")), kind_label.get(str(node.get("kind")), ""), lane_index, row, col))

    # ---- 边 ----
    by_vid = {v.vid: v for lane in lanes for v in lane.vertices}

    def link(lane: Lane, src: str, target: str, kind: str, label: str = "") -> None:
        """同一幕里画线，跨幕写标签。"""
        other = by_vid.get(target)
        if other is None:
            return
        if other.lane == lane.index:
            lane.edges.append(Edge(src, target, kind, label))
        else:
            where = f"{ACT_WORDS[other.lane]} " if other.lane < len(ACT_WORDS) else ""
            lane.tags.setdefault(src, []).append(f"{label + ' ' if label and label != '通关' else ''}→ {where}{target}")
            lanes[other.lane].incomings.setdefault(target, []).append(src)

    for lane in lanes:
        for vertex in lane.vertices:
            vid = vertex.vid
            if vertex.kind == "page":
                if vid in feedback_pages:
                    continue  # 岔子页的去向由下面的 chain、return 两条线表示
                target = pages[vid].get("next")
                if isinstance(target, str):
                    link(lane, vid, target, "next")
                continue
            node = nodes[vid]
            if node.get("kind") == "code":
                target = node.get("leadsTo")
                if isinstance(target, str):
                    link(lane, vid, target, "code", "通关")
            for option in story.options(node):
                if isinstance(option.get("feedback"), dict) and option.get("correct") is False:
                    continue
                target = option.get("leadsTo")
                if not isinstance(target, str):
                    continue
                label = f"{option.get('id')} √" if option.get("correct") is True else str(option.get("id"))
                link(lane, vid, target, "correct" if option.get("correct") is True else "story", label)
            for option_id, chain in story.feedback_chains(node):
                if by_vid.get(chain[0]) is not None and by_vid[chain[0]].lane == lane.index:
                    lane.edges.append(Edge(vid, chain[0], "wrong"))
                    for earlier, later in zip(chain, chain[1:]):
                        lane.edges.append(Edge(earlier, later, "chain"))
                    if entry.get(vid) in by_vid and by_vid[entry[vid]].lane == lane.index:
                        lane.edges.append(Edge(chain[-1], entry[vid], "return", "回到选项"))
    return lanes, len(pages), len(nodes)


# ---------- 画 ----------
class Painter:
    def __init__(self, style: dict | None, root: Path) -> None:
        self.colors = dict(FALLBACK)
        if isinstance(style, dict) and isinstance(style.get("palette"), list):
            for entry in style["palette"]:
                if isinstance(entry, dict) and isinstance(entry.get("hex"), str) and isinstance(entry.get("name"), str):
                    h = entry["hex"].lstrip("#")
                    if len(h) == 6:
                        self.colors.setdefault(entry["name"], tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)))
        font_file = "C:/Windows/Fonts/simhei.ttf"
        if isinstance(style, dict) and isinstance(style.get("fonts"), dict) and isinstance(style["fonts"].get("sfx"), dict):
            candidate = style["fonts"]["sfx"].get("file")
            if isinstance(candidate, str) and Path(candidate).is_file():
                font_file = candidate
        self.font_file = font_file if Path(font_file).is_file() else None
        self._fonts: dict[int, ImageFont.ImageFont] = {}

    def font(self, size: int) -> ImageFont.ImageFont:
        if size not in self._fonts:
            try:
                self._fonts[size] = ImageFont.truetype(self.font_file, size) if self.font_file else ImageFont.load_default()
            except OSError:
                self._fonts[size] = ImageFont.load_default()
        return self._fonts[size]

    def c(self, name: str) -> tuple[int, int, int]:
        return self.colors.get(name, FALLBACK["ink"])

    def textlength(self, text: str, font) -> float:
        return font.getlength(text)


def _dashed_line(draw: ImageDraw.ImageDraw, points: list[tuple[float, float]], fill, width: int = 1, dash: int = 5) -> None:
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        length = math.hypot(x1 - x0, y1 - y0)
        if length == 0:
            continue
        ux, uy = (x1 - x0) / length, (y1 - y0) / length
        start = 0.0
        while start < length:
            end = min(start + dash, length)
            draw.line([(x0 + ux * start, y0 + uy * start), (x0 + ux * end, y0 + uy * end)], fill=fill, width=width)
            start += dash * 2


def _arrow(draw: ImageDraw.ImageDraw, tip: tuple[float, float], direction: tuple[float, float], fill) -> None:
    tx, ty = tip
    dx, dy = direction
    px, py = -dy, dx
    draw.polygon([(tx, ty), (tx - dx * 7 + px * 3.5, ty - dy * 7 + py * 3.5), (tx - dx * 7 - px * 3.5, ty - dy * 7 - py * 3.5)], fill=fill)


def _label(draw: ImageDraw.ImageDraw, xy: tuple[float, float], text: str, font, fill, anchor: str = "mm", outline=None) -> None:
    if outline is not None:
        box = draw.textbbox(xy, text, font=font, anchor=anchor)
        draw.rectangle([box[0] - 1, box[1] - 1, box[2] + 1, box[3] + 1], fill=outline)
    draw.text(xy, text, font=font, fill=fill, anchor=anchor)


def place(lane: Lane, painter: Painter) -> None:
    """给这一幕的每个格子算出像素位置（幕内坐标，左上角是 (0, 0)）。"""
    lane.width = MARGIN + (lane.left_cols + lane.right_cols) * COL_W + MARGIN
    lane.height = HEADER_H + len(lane.rows) * ROW_H + MARGIN
    for v in lane.vertices:
        width, height = (NODE_W, NODE_H) if v.kind == "node" else (BOX_W, BOX_H)
        cx = MARGIN + (v.col + lane.left_cols) * COL_W + COL_W / 2
        top = HEADER_H + v.row * ROW_H + (ROW_H - height) // 2
        v.box = (int(round(cx - width / 2)), top, int(round(cx + width / 2)), top + height)


def draw_edges(draw: ImageDraw.ImageDraw, lane: Lane, ox: int, oy: int, painter: Painter) -> None:
    by_vid = {v.vid: v for v in lane.vertices}
    color_of = {"next": "ink", "chain": "ink", "story": "green", "correct": "green", "code": "green", "wrong": "red", "return": "gray"}
    small = painter.font(10)
    for edge in lane.edges:
        src, dst = by_vid.get(edge.src), by_vid.get(edge.dst)
        if src is None or dst is None:
            continue
        fill = painter.c(color_of[edge.kind])
        dashed = edge.kind in ("wrong", "return")
        path: list[tuple[float, float]] = []
        tip_dir = (0, 1)
        if edge.kind == "return":
            # 岔子页的上边 → 上一行下方的空隙 → 入口页的左侧
            entry = dst
            x_side = entry.box[0] - GAPX + ox
            y_gap = src.box[1] - 6 + oy
            path = [(src.cx + ox, src.box[1] + oy), (src.cx + ox, y_gap), (x_side, y_gap), (x_side, entry.cy + oy), (entry.box[0] + ox, entry.cy + oy)]
            tip_dir = (1, 0)
        elif src.row == dst.row:
            # 同一行：向左指的虚线（节点 → 岔子页，岔子页 → 岔子页）
            if dst.cx < src.cx:
                path = [(src.box[0] + ox, src.cy + oy), (dst.box[2] + ox, dst.cy + oy)]
                tip_dir = (-1, 0)
            else:
                path = [(src.box[2] + ox, src.cy + oy), (dst.box[0] + ox, dst.cy + oy)]
                tip_dir = (1, 0)
        elif src.col == dst.col:
            path = [(src.cx + ox, src.box[3] + oy), (dst.cx + ox, dst.box[1] + oy)]
            tip_dir = (0, 1)
        else:
            y_gap = src.box[3] + (ROW_H - (NODE_H if src.kind == "node" else BOX_H)) // 4 + oy
            if dst.col > src.col:
                x_side = dst.box[0] - GAPX + ox
                path = [(src.cx + ox, src.box[3] + oy), (src.cx + ox, y_gap), (x_side, y_gap), (x_side, dst.cy + oy), (dst.box[0] + ox, dst.cy + oy)]
                tip_dir = (1, 0)
            else:
                x_side = dst.box[2] + GAPX + ox
                path = [(src.cx + ox, src.box[3] + oy), (src.cx + ox, y_gap), (x_side, y_gap), (x_side, dst.cy + oy), (dst.box[2] + ox, dst.cy + oy)]
                tip_dir = (-1, 0)
        if len(path) >= 2:
            if dashed:
                _dashed_line(draw, path, fill)
            else:
                draw.line(path, fill=fill, width=1)
            _arrow(draw, (path[-1][0], path[-1][1]), tip_dir, fill)
        if edge.label:
            # 标签跟着线的形状走：拐弯的线写在横段旁边，直线写在线段中点旁边（直线只有两个点，没有 path[2]）
            if len(path) < 3 and src.col != dst.col:
                # 同一行的横线：标签写在横线上方
                _label(draw, ((path[0][0] + path[1][0]) / 2, path[0][1] - 7), edge.label, small, fill, outline=painter.c("paper"))
            elif edge.kind == "return":
                # 回入口页的虚线：标签写在横段上方，那一行空隙的下半截是岔子页
                _label(draw, ((src.cx + path[2][0] - ox) / 2 + ox, path[1][1] - 7), edge.label, small, fill, outline=painter.c("paper"))
            elif src.col == dst.col:
                # 中轴上的竖线：标签写在线的左边，右边留给岔出去的线
                _label(draw, (src.cx - 5 + ox, src.box[3] + 15 + oy), edge.label, small, fill, anchor="rm", outline=painter.c("paper"))
            else:
                # 拐弯的线：标签写在横段下方的空隙里（写在上面会被节点盖住）
                _label(draw, ((src.cx + path[2][0] - ox) / 2 + ox, path[1][1] + 9), edge.label, small, fill, outline=painter.c("paper"))


def draw_vertices(draw: ImageDraw.ImageDraw, lane: Lane, ox: int, oy: int, painter: Painter) -> None:
    big, small = painter.font(13), painter.font(10)
    for v in lane.vertices:
        x0, y0, x1, y1 = (v.box[0] + ox, v.box[1] + oy, v.box[2] + ox, v.box[3] + oy)
        if v.kind == "page":
            fill_name = {"feedback": "paper", "end": "gold", "start": "cream"}.get(v.style, "cream")
            line_name = {"feedback": "red", "end": "brown", "start": "green"}.get(v.style, "ink")
            draw.rounded_rectangle([x0, y0, x1, y1], radius=4, fill=painter.c(fill_name), outline=painter.c(line_name), width=1)
            if v.sub:
                draw.text((v.cx + ox, y0 + 1), v.vid, font=big, fill=painter.c("ink"), anchor="mt")
                draw.text((v.cx + ox, y1 - 1), v.sub, font=small, fill=painter.c("red") if v.style == "feedback" else painter.c("brown"), anchor="mb")
            else:
                draw.text((v.cx + ox, v.cy + oy), v.vid, font=big, fill=painter.c("ink"), anchor="mm")
        else:
            fill_name = {"story": "green", "knowledge": "orange", "code": "brown"}.get(v.style, "brown")
            draw.rounded_rectangle([x0, y0, x1, y1], radius=6, fill=painter.c(fill_name), outline=painter.c("ink"), width=1)
            text_color = painter.c("paper")
            if v.sub:
                draw.text((v.cx + ox, y0 + 2), v.vid, font=big, fill=text_color, anchor="mt")
                draw.text((v.cx + ox, y1 - 2), v.sub, font=small, fill=text_color, anchor="mb")
            else:
                draw.text((v.cx + ox, v.cy + oy), v.vid, font=big, fill=text_color, anchor="mm")
        for text in lane.tags.get(v.vid, []):
            draw.text((v.cx + ox, y1 + 2), text, font=small, fill=painter.c("green"), anchor="mt")
        for text in lane.incomings.get(v.vid, []):
            draw.text((v.cx + ox, y0 - 2), "← " + text, font=small, fill=painter.c("gray"), anchor="mb")


def draw_lane(canvas: Image.Image, lane: Lane, ox: int, oy: int, painter: Painter, title: str | None = None) -> None:
    draw = ImageDraw.Draw(canvas)
    draw.rectangle([ox, oy, ox + lane.width - 1, oy + lane.height - 1], fill=painter.c("paper"), outline=painter.c("sand") if "sand" in painter.colors else painter.c("brown"))
    heading = title if title is not None else f"{ACT_WORDS[lane.index] if lane.index < 4 else ''} · {lane.name}（{lane.act_id}）"
    pages_here = sum(1 for v in lane.vertices if v.kind == "page")
    nodes_here = sum(1 for v in lane.vertices if v.kind == "node")
    draw.text((ox + MARGIN, oy + 8), heading, font=painter.font(16), fill=painter.c("brown"), anchor="lt")
    draw.text((ox + lane.width - MARGIN, oy + 12), f"{pages_here} 页 · {nodes_here} 节点", font=painter.font(11), fill=painter.c("gray"), anchor="rt")
    draw_edges(draw, lane, ox, oy, painter)
    draw_vertices(draw, lane, ox, oy, painter)


def legend_width(painter: Painter) -> int:
    small = painter.font(11)
    widths = [27 + int(painter.textlength(text, small)) + 22 for text in ("普通页", "结局页", "岔子页（答错后）", "剧情节点", "知识节点", "编程节点")]
    line = 36 + int(painter.textlength("选项的去向（√ 答对）", small)) + 24 + 36 + int(painter.textlength("答错进岔子页", small)) + 24         + 36 + int(painter.textlength("看完回到入口页", small))
    return max(sum(widths) + 22, line + 36)


def draw_legend(canvas: Image.Image, ox: int, oy: int, painter: Painter) -> int:
    draw = ImageDraw.Draw(canvas)
    small = painter.font(11)
    items = [
        ("box", "cream", "ink", "普通页"),
        ("box", "gold", "brown", "结局页"),
        ("box", "paper", "red", "岔子页（答错后）"),
        ("box", "green", "ink", "剧情节点"),
        ("box", "orange", "ink", "知识节点"),
        ("box", "brown", "ink", "编程节点"),
    ]
    x = ox
    for kind, fill, line, text in items:
        draw.rounded_rectangle([x, oy + 3, x + 22, oy + 17], radius=3, fill=painter.c(fill), outline=painter.c(line))
        draw.text((x + 27, oy + 10), text, font=small, fill=painter.c("ink"), anchor="lm")
        x += 27 + int(draw.textlength(text, font=small)) + 22
    y = oy + 26
    draw.line([(ox, y), (ox + 30, y)], fill=painter.c("ink"))
    _arrow(draw, (ox + 30, y), (1, 0), painter.c("ink"))
    draw.text((ox + 36, y), "下一页", font=small, fill=painter.c("ink"), anchor="lm")
    x2 = ox + 36 + int(draw.textlength("下一页", font=small)) + 24
    draw.line([(x2, y), (x2 + 30, y)], fill=painter.c("green"))
    _arrow(draw, (x2 + 30, y), (1, 0), painter.c("green"))
    draw.text((x2 + 36, y), "选项的去向（√ 答对）", font=small, fill=painter.c("ink"), anchor="lm")
    x3 = x2 + 36 + int(draw.textlength("选项的去向（√ 答对）", font=small)) + 24
    _dashed_line(draw, [(x3, y), (x3 + 30, y)], painter.c("red"))
    _arrow(draw, (x3 + 30, y), (1, 0), painter.c("red"))
    draw.text((x3 + 36, y), "答错进岔子页", font=small, fill=painter.c("ink"), anchor="lm")
    x4 = x3 + 36 + int(draw.textlength("答错进岔子页", font=small)) + 24
    _dashed_line(draw, [(x4, y), (x4 + 30, y)], painter.c("gray"))
    _arrow(draw, (x4 + 30, y), (1, 0), painter.c("gray"))
    draw.text((x4 + 36, y), "看完回到入口页", font=small, fill=painter.c("ink"), anchor="lm")
    return 44


def render(lanes: list[Lane], painter: Painter, which: list[int], title: str, subtitle: str) -> Image.Image:
    chosen = [lanes[i] for i in which]
    for lane in chosen:
        place(lane, painter)
    rows = [chosen[i:i + 2] for i in range(0, len(chosen), 2)]
    width = max(sum(lane.width for lane in row) + LANE_GAP * (len(row) - 1) for row in rows) + 2 * MARGIN
    width = max(width, int(painter.textlength(title, painter.font(18))) + 2 * MARGIN,
                int(painter.textlength(subtitle, painter.font(11))) + 2 * MARGIN, legend_width(painter) + 2 * MARGIN)
    height = 2 * MARGIN + 52
    for row in rows:
        height += max(lane.height for lane in row) + LANE_GAP
    height += 50
    canvas = Image.new("RGB", (width, height), painter.c("paper"))
    draw = ImageDraw.Draw(canvas)
    draw.rectangle([0, 0, width - 1, 50], fill=painter.c("brown"))
    draw.text((MARGIN, 8), title, font=painter.font(18), fill=painter.c("paper"), anchor="lt")
    draw.text((MARGIN, 33), subtitle, font=painter.font(11), fill=painter.c("cream"), anchor="lt")
    y = 2 * MARGIN + 52
    for row in rows:
        x = MARGIN
        for lane in row:
            draw_lane(canvas, lane, x, y, painter)
            x += lane.width + LANE_GAP
        y += max(lane.height for lane in row) + LANE_GAP
    draw_legend(canvas, MARGIN, y + 4, painter)
    return canvas


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="画分支图")
    parser.add_argument("--story", default=None, help="story.json 的路径，默认 story/story.json")
    parser.add_argument("--out", default=None, help="输出路径，默认 out/branch-map.png")
    parser.add_argument("--style", default=None, help="style.json 的路径（只借它的颜色和字体）")
    args = parser.parse_args(argv)
    root = find_root(args.story, args.out)
    story_path = locate(args.story, root, "story/story.json")
    try:
        data = read_json(story_path, strict=True)
        if not isinstance(data, dict):
            raise ToolError(f"{rel(story_path, root)} 的顶层要是对象")
        style = None
        style_path = locate(args.style, root, "style/style.json") if (args.style or (root / "style" / "style.json").is_file()) else None
        if style_path is not None and style_path.is_file():
            try:
                style = read_json(style_path)
            except ToolError:
                style = None
        story = Story(data)
        lanes, total_pages, total_nodes = layout(story)
        painter = Painter(style if isinstance(style, dict) else None, root)
        title = f"分支图 · {data.get('title', '')}".strip(" ·")
        subtitle = (f"{len(lanes)} 幕，{total_pages} 页，{total_nodes} 个节点。幕内从上到下是阅读顺序；"
                    "岔线往右伸出去再汇回来；岔子页在节点左边，看完回到入口页。")
        target = out_path(args.out or "out/branch-map.png", root)
        target.parent.mkdir(parents=True, exist_ok=True)
        if len(lanes) > 1:
            overview = render(lanes, painter, list(range(len(lanes))), title, subtitle)
        else:
            overview = render(lanes, painter, [0], title, subtitle)
        overview.save(target, format="PNG")
        written = [target]
        for lane in lanes:
            per_act = target.with_name(f"{target.stem}-act{lane.index + 1}{target.suffix}")
            render(lanes, painter, [lane.index], title, subtitle).save(per_act, format="PNG")
            written.append(per_act)
    except (ToolError, OSError) as exc:
        print(f"问题：画分支图失败：{exc}")
        return 1
    size = Image.open(target).size
    print(f"结论：分支图 {size[0]}×{size[1]}，{len(written)} 个文件")
    for path in written[1:]:
        print(f"另存：{rel(path, root)}")
    print(rel(target, root))
    return 0


if __name__ == "__main__":
    sys.exit(main())
