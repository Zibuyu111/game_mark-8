"""检查 style/style.json：调色板、字体、版式、词表。

用法::

    zcode-python -B -X utf8 tools/check_style.py [style/style.json]

逐条打印问题，有问题退出码 1。检查的内容：
- schemaVersion 是 1；canvas 是 3:4。
- 调色板不超过 32 色，index 从 0 连续编号，名字和颜色都不重复。
- fonts 里 dialogue、caption、sfx、code 四种字体的文件都在，而且能读。
- 版式至少一种；每种版式的格互不重叠、都在画布内。
- 词表非空：shots、layouts、characters（含 poses、faces）、scenes、props。
素材图（设定图、场景、道具的图片）在不在由 check_assets.py 查，这里不查。
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import Report, ToolError, find_root, locate, read_json, rel, style_catalog  # noqa: E402

FONT_KINDS = ("dialogue", "caption", "sfx", "code")
LIMIT_KEYS = ("dialogueCharsPerBubble", "dialogueLines", "bubbleCharsPerLine", "captionChars", "sfxChars", "bubblesPerPanel")
ID_CHARS = set("abcdefghijklmnopqrstuvwxyz0123456789_")


def _is_int(value: object) -> bool:
    return isinstance(value, int) and not isinstance(value, bool)


def _is_id(value: object) -> bool:
    return isinstance(value, str) and value != "" and set(value) <= ID_CHARS


def _is_hex(value: object) -> bool:
    if not isinstance(value, str) or len(value) != 7 or value[0] != "#":
        return False
    return all(ch in "0123456789abcdefABCDEF" for ch in value[1:])


def _is_identifier_list(value: object, label: str, report: Report) -> list:
    if not isinstance(value, list) or not value:
        report.error(f"{label} 要是非空数组")
        return []
    names = [v for v in value if _is_id(v)]
    bad = [v for v in value if not _is_id(v)]
    if bad:
        report.error(f"{label} 里只能写小写字母、数字、下划线，这些不行：{bad!r}")
    duplicates = sorted({v for v in names if names.count(v) > 1})
    if duplicates:
        report.error(f"{label} 里有重复：{duplicates}")
    return names


def _check_palette(style: dict, report: Report) -> int:
    palette = style.get("palette")
    if not isinstance(palette, list) or not palette:
        report.error("palette 要是非空数组")
        return 0
    if len(palette) > 32:
        report.error(f"调色板有 {len(palette)} 色，超过 32 色")
    names: list[str] = []
    hexes: list[str] = []
    indices: list[int] = []
    for position, entry in enumerate(palette):
        where = f"palette 第 {position + 1} 项"
        if not isinstance(entry, dict):
            report.error(f"{where} 不是对象")
            continue
        name = entry.get("name")
        if not isinstance(name, str) or not name.strip():
            report.error(f"{where} 缺 name")
        elif name in names:
            report.error(f"{where} 的名字 {name!r} 和前面的重复")
        else:
            names.append(name)
        if not _is_hex(entry.get("hex")):
            report.error(f"{where}（{name!r}）的 hex 要写成 #RRGGBB，现在是 {entry.get('hex')!r}")
        elif str(entry.get("hex")).upper() in hexes:
            report.error(f"{where}（{name!r}）的颜色 {entry.get('hex')} 和前面的重复")
        else:
            hexes.append(str(entry.get("hex")).upper())
        index = entry.get("index")
        if not _is_int(index):
            report.error(f"{where}（{name!r}）缺 index，或 index 不是整数：{index!r}")
        else:
            indices.append(index)
    if indices:
        expected = list(range(len(indices)))
        if sorted(indices) != expected:
            report.error(f"palette 的 index 要从 0 连续编号到 {len(indices) - 1}，现在是 {sorted(indices)}")
        duplicates = sorted({i for i in indices if indices.count(i) > 1})
        if duplicates:
            report.error(f"palette 的 index 重复：{duplicates}")
    return len(palette)


def _check_canvas(style: dict, report: Report) -> tuple[int, int]:
    canvas = style.get("canvas")
    if not isinstance(canvas, dict):
        report.error("缺 canvas（要有 width、height、exportScale）")
        return 0, 0
    width, height = canvas.get("width"), canvas.get("height")
    if not _is_int(width) or not _is_int(height) or width <= 0 or height <= 0:
        report.error(f"canvas 的 width、height 要是正整数，现在是 {width!r}×{height!r}")
        return 0, 0
    if width * 4 != height * 3:
        report.error(f"画布是 {width}×{height}，比例不是 3:4")
    elif (width, height) != (480, 640):
        report.note(f"画布是 {width}×{height}，brief 约定的是 480×640")
    scale = canvas.get("exportScale")
    if not _is_int(scale) or scale < 1:
        report.error(f"canvas.exportScale 要是正整数，现在是 {scale!r}")
    return width, height


def _check_fonts(style: dict, report: Report) -> int:
    fonts = style.get("fonts")
    if not isinstance(fonts, dict):
        report.error("缺 fonts，或者 fonts 不是对象")
        return 0
    ok = 0
    for kind in FONT_KINDS:
        spec = fonts.get(kind)
        where = f"fonts.{kind}"
        if not isinstance(spec, dict):
            report.error(f"{where} 缺失（要有 file、index、size）")
            continue
        file = spec.get("file")
        if not isinstance(file, str) or not file:
            report.error(f"{where} 缺 file")
            continue
        path = Path(file)
        if not path.is_absolute():
            path = find_root() / path
        if not path.is_file():
            report.error(f"{where} 的字体文件不存在：{path}")
            continue
        if not _is_int(spec.get("index", 0)) or spec.get("index", 0) < 0:
            report.error(f"{where} 的 index 要是不小于 0 的整数，现在是 {spec.get('index')!r}")
            continue
        if not _is_int(spec.get("size")) or spec.get("size", 0) <= 0:
            report.error(f"{where} 的 size 要是正整数，现在是 {spec.get('size')!r}")
            continue
        try:
            from PIL import ImageFont

            face = ImageFont.truetype(str(path), int(spec["size"]), index=int(spec.get("index", 0)))
            name = " ".join(face.getname())
        except OSError as exc:
            report.error(f"{where} 的字体读不了：{path}（index {spec.get('index')}）：{exc}")
            continue
        report.note(f"{where}：{name}，{spec['size']} 像素")
        ok += 1
    return ok


def _check_layouts(style: dict, width: int, height: int, report: Report) -> int:
    layouts = style.get("layouts")
    if not isinstance(layouts, list) or not layouts:
        report.error("layouts 要是非空数组")
        return 0
    ids = _is_identifier_list([layout.get("id") if isinstance(layout, dict) else None for layout in layouts], "layouts 的 id", report)
    for layout in layouts:
        if not isinstance(layout, dict):
            report.error("layouts 里有一项不是对象")
            continue
        layout_id = layout.get("id")
        where = f"版式 {layout_id!r}"
        if not isinstance(layout.get("name"), str) or not layout.get("name"):
            report.error(f"{where} 缺 name")
        panels = layout.get("panels")
        if not isinstance(panels, list) or not panels:
            report.error(f"{where} 的 panels 要是非空数组")
            continue
        boxes = []
        for number, panel in enumerate(panels):
            label = f"{where} 第 {number + 1} 格"
            if not isinstance(panel, dict) or not all(_is_int(panel.get(key)) for key in "xywh"):
                report.error(f"{label} 要写成 {{\"x\": .., \"y\": .., \"w\": .., \"h\": ..}}，都是整数，现在是 {panel!r}")
                continue
            x, y, w, h = (panel[key] for key in "xywh")
            if w <= 0 or h <= 0:
                report.error(f"{label} 的宽高要大于 0，现在是 {w}×{h}")
                continue
            if x < 0 or y < 0 or x + w > width or y + h > height:
                report.error(f"{label} ({x}, {y}, {w}, {h}) 超出了 {width}×{height} 的画布")
            boxes.append((x, y, w, h))
        for i in range(len(boxes)):
            for j in range(i + 1, len(boxes)):
                ax, ay, aw, ah = boxes[i]
                bx, by, bw, bh = boxes[j]
                if ax < bx + bw and bx < ax + aw and ay < by + bh and by < ay + ah:
                    report.error(f"{where} 的第 {i + 1} 格 {boxes[i]} 和第 {j + 1} 格 {boxes[j]} 重叠")
        if boxes and width and height:
            margin = min(
                min(b[0], b[1], width - b[0] - b[2], height - b[1] - b[3]) for b in boxes
            )
            if margin < 8:
                report.note(f"{where} 的格离画布边只有 {margin} 像素，约定留 8 像素以上")
    return len(ids)


def _check_vocabulary(style: dict, report: Report) -> None:
    shots = style.get("shots")
    if not isinstance(shots, list) or not shots:
        report.error("shots（景别）要是非空数组")
    else:
        _is_identifier_list(shots, "shots", report)

    characters = style.get("characters")
    if not isinstance(characters, list) or not characters:
        report.error("characters（角色）要是非空数组")
    else:
        for entry in characters:
            if not isinstance(entry, dict) or not _is_id(entry.get("id")):
                report.error(f"characters 里有一项缺 id（只能用小写字母、数字、下划线）：{entry!r}")
                continue
            where = f"角色 {entry.get('id')!r}"
            if not isinstance(entry.get("name"), str) or not entry.get("name"):
                report.error(f"{where} 缺 name")
            if not isinstance(entry.get("sheet"), str) or not entry.get("sheet"):
                report.error(f"{where} 缺 sheet（设定图的路径）")
            _is_identifier_list(entry.get("poses"), f"{where} 的 poses", report)
            _is_identifier_list(entry.get("faces"), f"{where} 的 faces", report)
            if not _is_int(entry.get("spriteHeight")) or entry.get("spriteHeight", 0) <= 0:
                report.error(f"{where} 的 spriteHeight 要是正整数，现在是 {entry.get('spriteHeight')!r}")
            grid = entry.get("sheetGrid")
            if grid is not None:
                if not isinstance(grid, dict) or not all(_is_int(grid.get(key)) and grid.get(key) > 0 for key in ("cellW", "cellH")):
                    report.error(f"{where} 的 sheetGrid 要有正整数 cellW、cellH，现在是 {grid!r}")
                else:
                    blocks = grid.get("blocks") or {}
                    facings = entry.get("facing") or ["front", "side", "back"]
                    poses, faces = entry.get("poses") or [], entry.get("faces") or []
                    if not isinstance(blocks, dict):
                        report.error(f"{where} 的 sheetGrid.blocks 要是对象：{{\"front\": [行, 列], ...}}")
                    else:
                        sheet = str(entry.get("sheet") or "")
                        path = Path(sheet)
                        if not path.is_absolute():
                            path = find_root() / path
                        size = None
                        if path.is_file():
                            try:
                                from PIL import Image

                                with Image.open(path) as image:
                                    size = image.size
                            except OSError:
                                size = None
                        for facing, origin in blocks.items():
                            where2 = f"{where} 的 sheetGrid.blocks[{facing!r}]"
                            if not (isinstance(origin, (list, tuple)) and len(origin) == 2 and all(_is_int(v) and v >= 0 for v in origin)):
                                report.error(f"{where2} 要写成 [行, 列]，两个不小于 0 的整数，现在是 {origin!r}")
                                continue
                            if facing not in facings:
                                report.error(f"{where2}：角色没有 {facing!r} 这个朝向（facing 里是 {facings}）")
                            if size:
                                need_w = (origin[1] + len(faces)) * grid["cellW"]
                                need_h = (origin[0] + len(poses)) * grid["cellH"]
                                if need_w > size[0] or need_h > size[1]:
                                    report.error(
                                        f"{where2}：从这一格往右下数，{len(faces)} 列 {len(poses)} 行需要 {need_w}×{need_h} 像素，"
                                        f"设定图只有 {size[0]}×{size[1]}")

    for key, label in (("scenes", "场景"), ("props", "道具")):
        items = style.get(key)
        if not isinstance(items, list) or not items:
            report.error(f"{key}（{label}）要是非空数组")
            continue
        seen = set()
        for entry in items:
            if not isinstance(entry, dict) or not _is_id(entry.get("id")):
                report.error(f"{key} 里有一项缺 id（只能用小写字母、数字、下划线）：{entry!r}")
                continue
            if entry["id"] in seen:
                report.error(f"{key} 里 id {entry['id']!r} 重复")
            seen.add(entry["id"])
            where = f"{label} {entry['id']!r}"
            if not isinstance(entry.get("name"), str) or not entry.get("name"):
                report.error(f"{where} 缺 name")
            field = "image"
            if not isinstance(entry.get(field), str) or not entry.get(field):
                report.error(f"{where} 缺 {field}（图片的路径）")


def _check_limits(style: dict, report: Report) -> None:
    limits = style.get("limits")
    if not isinstance(limits, dict):
        report.error("缺 limits，或者 limits 不是对象")
        return
    for key in LIMIT_KEYS:
        value = limits.get(key)
        if not _is_int(value) or value <= 0:
            report.error(f"limits.{key} 要是正整数，现在是 {value!r}")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="检查 style/style.json")
    parser.add_argument("style", nargs="?", default="style/style.json", help="style.json 的路径，默认 style/style.json")
    args = parser.parse_args(argv)
    path = locate(args.style, find_root(args.style), "style/style.json")
    report = Report(rel(path))
    if not path.is_file():
        print(f"问题：找不到 {path}")
        print(f"结论：{rel(path)} 有 1 个问题")
        return 1
    try:
        style = read_json(path, strict=True)
    except ToolError as exc:
        print(f"问题：{exc}")
        print(f"结论：{rel(path)} 有 1 个问题")
        return 1
    if not isinstance(style, dict):
        print(f"问题：{rel(path)} 的顶层要是对象")
        print(f"结论：{rel(path)} 有 1 个问题")
        return 1
    version = style.get("schemaVersion")
    if version != 1 or isinstance(version, bool):
        report.error(f"schemaVersion 是 {version!r}，检查脚本只认识 1")
    width, height = _check_canvas(style, report)
    colors = _check_palette(style, report)
    fonts = _check_fonts(style, report)
    layouts = _check_layouts(style, width, height, report)
    _check_limits(style, report)
    _check_vocabulary(style, report)
    catalog = style_catalog(style, find_root(path))
    summary = (
        f"调色板 {colors} 色，字体 {fonts} 种，版式 {layouts} 种，景别 {len(catalog['shots'])} 种，"
        f"角色 {len(catalog['characters'])} 个，场景 {len(catalog['scenes'])} 个，道具 {len(catalog['props'])} 个"
    )
    return report.finish(summary)


if __name__ == "__main__":
    sys.exit(main())
