"""检查一页页图：模式、尺寸、颜色、每一格都不是空白。

用法::

    zcode-python -B -X utf8 tools/check_page.py pages/act1/p03.png --page p03

可选参数：--style style/style.json、--story story/story.json。
逐条打印问题，有问题退出码 1。检查的内容：
- 是 P 模式（文字才是点阵；灰度或 RGB 的图会被拒收）。
- 尺寸等于 style.json 的画布。
- 用到的颜色都在 style.json 的 palette 里，也没有用到调色板以外的序号。
- 按 story.json 里这一页的版式，每一格都不是空白（格子内部去掉四周 3 像素后至少有两种颜色）。
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

import numpy as np  # noqa: E402
from PIL import Image  # noqa: E402

from mk8common import Report, ToolError, find_root, read_json, rel, style_catalog  # noqa: E402

EDGE = 3  # 判断空白时忽略格子四周这么多像素，格线画在里面也不算内容


def _hex_to_rgb(value: object) -> tuple[int, int, int] | None:
    if not isinstance(value, str) or len(value) != 7 or value[0] != "#":
        return None
    try:
        return int(value[1:3], 16), int(value[3:5], 16), int(value[5:7], 16)
    except ValueError:
        return None


def check(image_path: Path, page_id: str, style_path: Path, story_path: Path | None) -> int:
    report = Report(f"{rel(image_path)}（页 {page_id}）")
    if not image_path.is_file():
        report.error(f"找不到页图 {image_path}")
        return report.finish()
    try:
        style = read_json(style_path, strict=True)
    except ToolError as exc:
        report.error(f"读不了画风文件：{exc}")
        return report.finish()
    if not isinstance(style, dict):
        report.error(f"{rel(style_path)} 的顶层要是对象")
        return report.finish()

    palette = style.get("palette") if isinstance(style.get("palette"), list) else []
    allowed = {_hex_to_rgb(entry.get("hex")) for entry in palette if isinstance(entry, dict)}
    allowed.discard(None)
    names = {}
    for entry in palette:
        if isinstance(entry, dict) and isinstance(entry.get("hex"), str):
            names[str(entry.get("hex")).upper()] = entry.get("name")

    canvas = style.get("canvas") if isinstance(style.get("canvas"), dict) else {}
    width, height = canvas.get("width"), canvas.get("height")

    try:
        with Image.open(image_path) as source:
            image = source.copy()
            image.load()
    except OSError as exc:
        report.error(f"页图读不了（不是 PNG 或者坏了）：{exc}")
        return report.finish()

    if image.mode != "P":
        report.error(f"页图是 {image.mode} 模式，必须是 P 模式（文字画在别的模式上会带抗锯齿）")
    if not (isinstance(width, int) and isinstance(height, int)):
        report.error(f"{rel(style_path)} 的 canvas 里没有 width、height")
    elif image.size != (width, height):
        report.error(f"页图是 {image.size[0]}×{image.size[1]}，画布是 {width}×{height}")

    if image.mode == "P":
        used = [int(v) for v in np.unique(np.asarray(image))]
        file_palette = image.getpalette() or []
        out_of_range = [i for i in used if i * 3 + 2 >= len(file_palette) or i >= 256]
        if out_of_range:
            report.error(f"用到了调色板以外的序号 {out_of_range}，调色板只有 {len(palette)} 色")
        stray = {}
        for index in used:
            if index in out_of_range:
                continue
            rgb = tuple(file_palette[index * 3:index * 3 + 3])
            if rgb not in allowed:
                stray.setdefault(rgb, []).append(index)
        for rgb, indices in sorted(stray.items()):
            report.error(
                f"用了调色板以外的颜色 #{rgb[0]:02X}{rgb[1]:02X}{rgb[2]:02X}（序号 {indices}），"
                f"style.json 的 palette 里没有它")
        used_count = len([i for i in used if i not in out_of_range])
        if used_count == 1:
            report.note("整页只有一种颜色")

    layout = None
    if story_path is None:
        report.error("不知道 story.json 在哪，没法查每一格")
    elif not story_path.is_file():
        report.error(f"找不到 {story_path}，没法查每一格")
    else:
        try:
            story = read_json(story_path)
        except ToolError as exc:
            report.error(f"读不了剧本：{exc}")
            story = None
        if isinstance(story, dict):
            pages = story.get("pages") if isinstance(story.get("pages"), dict) else {}
            page = pages.get(page_id)
            if not isinstance(page, dict):
                report.error(f"story.json 里没有页 {page_id}")
            else:
                layout = page.get("layout")
                catalog = style_catalog(style, find_root(style_path))
                if layout not in catalog["layouts"]:
                    report.error(f"页 {page_id} 用的版式 {layout!r} 不在 style.json 的 layouts 里")
                    layout = None
                else:
                    rects = catalog["layouts"][layout]
                    declared = page.get("panels") if isinstance(page.get("panels"), list) else []
                    if len(declared) != len(rects):
                        report.error(
                            f"页 {page_id}：剧本里有 {len(declared)} 格，版式 {layout!r} 有 {len(rects)} 格，对不上")
                    if image.mode == "P":
                        data = np.asarray(image)
                        for number, (x, y, w, h) in enumerate(rects):
                            panel_id = f"{page_id}{chr(ord('a') + number)}"
                            x0, y0, x1, y1 = x + EDGE, y + EDGE, x + w - EDGE, y + h - EDGE
                            x0, y0 = max(0, x0), max(0, y0)
                            x1, y1 = min(data.shape[1], x1), min(data.shape[0], y1)
                            if x1 <= x0 or y1 <= y0:
                                report.error(f"格 {panel_id} ({x}, {y}, {w}, {h}) 太小或者不在页图里")
                                continue
                            colors = np.unique(data[y0:y1, x0:x1])
                            if len(colors) < 2:
                                report.error(f"格 {panel_id} ({x}, {y}, {w}, {h}) 是空白的：里面只有一种颜色")
    return report.finish(f"{len(rects)} 格" if layout else "")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="检查一页页图")
    parser.add_argument("image", help="页图的路径，比如 pages/act1/p03.png")
    parser.add_argument("--page", required=True, help="页 id，比如 p03")
    parser.add_argument("--style", default=None, help="style.json 的路径，默认 style/style.json")
    parser.add_argument("--story", default=None, help="story.json 的路径，默认 story/story.json")
    args = parser.parse_args(argv)
    root = find_root(args.image, args.style, args.story)
    image_path = Path(args.image)
    if not image_path.is_absolute():
        candidate = Path.cwd() / image_path
        image_path = candidate if candidate.exists() else root / image_path
    style_path = Path(args.style) if args.style else root / "style" / "style.json"
    story_path = Path(args.story) if args.story else root / "story" / "story.json"
    return check(image_path, args.page, style_path, story_path)


if __name__ == "__main__":
    sys.exit(main())
