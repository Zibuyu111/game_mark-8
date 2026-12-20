"""各脚本共用的小工具：定位工程根目录、读写 JSON、集中报告问题、读取画风词表。

这些脚本都从工程根目录运行，例如::

    zcode-python -B -X utf8 tools/check_story.py story/story.json

相对路径先按当前目录找，找不到再按工程根目录找。工程根目录默认是 tools/ 的上一级，
可以用环境变量 MARK8_ROOT 改掉（自测时用）。
"""
from __future__ import annotations

import json
import os
from pathlib import Path
from typing import Any

# 工程根目录下约定的子目录。从一份文件的位置反推根目录时用。
CONVENTIONAL_DIRS = {
    "docs", "research", "style", "story", "program", "pages", "sfx",
    "review", "Unity", "out", "core.tests",
}
ROOT_MARKERS = ("style/style.json", "story/story.json", "docs/brief.md")


class ToolError(Exception):
    """工具自己能说清的错：直接把信息打印给用户，不打印堆栈。"""


def default_root() -> Path:
    """tools/ 的上一级。"""
    return Path(__file__).resolve().parent.parent


def resolve_path(path: str | os.PathLike[str]) -> Path:
    """把相对路径解析成绝对路径：先按当前目录，找不到再按工程根目录。"""
    p = Path(path)
    if p.is_absolute():
        return p
    if p.exists():
        return p.resolve()
    return find_root() / p


def find_root(*paths: str | os.PathLike[str] | None) -> Path:
    """推断工程根目录。

    顺序：环境变量 MARK8_ROOT；命令行给的文件所在目录往上找，第一个含根目录标记的；
    最后才是 tools/ 的上一级。
    """
    env = os.environ.get("MARK8_ROOT")
    if env:
        return Path(env).resolve()
    fallback = default_root()
    for raw in paths:
        if not raw:
            continue
        p = Path(raw)
        p = p.resolve() if p.is_absolute() else (p.resolve() if p.exists() else (Path.cwd() / p))
        for parent in (p if p.is_dir() else p.parent, *p.parents):
            if any((parent / marker).exists() for marker in ROOT_MARKERS):
                return parent
    return fallback


def locate(arg: str | os.PathLike[str] | None, root: Path, default: str) -> Path:
    """命令行上的输入路径：绝对路径照用；相对路径先按当前目录找，找不到按工程根目录找。没给就用默认的。"""
    if not arg:
        return root / default
    p = Path(arg)
    if p.is_absolute():
        return p
    if p.exists():
        return p.resolve()
    return root / p


def out_path(arg: str | os.PathLike[str], root: Path) -> Path:
    """命令行上的输出路径：绝对路径照用；相对路径按工程根目录算（当前目录就是根目录时两者相同）。"""
    p = Path(arg)
    if p.is_absolute():
        return p
    if Path.cwd().resolve() == root.resolve():
        return p.resolve()
    return root / p


def read_json(path: str | os.PathLike[str], *, strict: bool = False) -> Any:
    """读 UTF-8 的 JSON。strict 为真时，带 BOM 也算错。"""
    p = resolve_path(path)
    try:
        raw = p.read_bytes()
    except OSError as exc:
        raise ToolError(f"读不了 {p}：{exc}") from None
    if raw.startswith(b"\xef\xbb\xbf"):
        if strict:
            raise ToolError(f"{p} 带 BOM，约定是 UTF-8 无 BOM")
        raw = raw[3:]
    try:
        return json.loads(raw.decode("utf-8"))
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        raise ToolError(f"{p} 不是合法的 JSON：{exc}") from None


def write_json(path: str | os.PathLike[str], data: Any) -> Path:
    """按约定写 JSON：UTF-8 无 BOM，两空格缩进，文件末尾换行。"""
    p = resolve_path(path)
    p.parent.mkdir(parents=True, exist_ok=True)
    text = json.dumps(data, ensure_ascii=False, indent=2) + "\n"
    p.write_bytes(text.encode("utf-8"))
    return p


def rel(path: str | os.PathLike[str], root: Path | None = None) -> str:
    """尽量显示成相对工程根目录的路径，报错信息里用。"""
    p = Path(path)
    base = root if root is not None else find_root()
    try:
        return p.resolve().relative_to(base.resolve()).as_posix()
    except (ValueError, OSError):
        return str(p)


def style_catalog(style: dict, root: Path) -> dict:
    """整理 style.json 里的词表：版式、景别、角色、场景、道具。

    场景和道具还会并入 style/scenes.json、style/props.json（数组，条目和 style.json 的同构），
    同 id 时以 style.json 为准。
    """
    layouts: dict[str, list[tuple[int, int, int, int]]] = {}
    for layout in style.get("layouts") or []:
        if not isinstance(layout, dict) or "id" not in layout:
            continue
        panels = []
        for panel in layout.get("panels") or []:
            if isinstance(panel, dict) and all(key in panel for key in "xywh"):
                panels.append((int(panel["x"]), int(panel["y"]), int(panel["w"]), int(panel["h"])))
        layouts[str(layout["id"])] = panels

    def by_id(items: Any) -> dict[str, dict]:
        return {
            str(entry["id"]): entry
            for entry in items or []
            if isinstance(entry, dict) and "id" in entry
        }

    characters = by_id(style.get("characters"))
    scenes = by_id(style.get("scenes"))
    props = by_id(style.get("props"))
    for filename, target in (("scenes.json", scenes), ("props.json", props)):
        side = root / "style" / filename
        if not side.is_file():
            continue
        data = read_json(side)
        if isinstance(data, dict):
            data = next((data[key] for key in ("items", filename.split(".")[0]) if isinstance(data.get(key), list)), [])
        if isinstance(data, list):
            for key, entry in by_id(data).items():
                target.setdefault(key, entry)

    return {
        "layouts": layouts,
        "layout_names": {
            str(layout["id"]): str(layout.get("name", layout["id"]))
            for layout in style.get("layouts") or []
            if isinstance(layout, dict) and "id" in layout
        },
        "shots": [str(shot) for shot in style.get("shots") or []],
        "characters": characters,
        "scenes": scenes,
        "props": props,
    }


class Report:
    """把问题攒起来，最后一起打印。有问题退出码 1。"""

    def __init__(self, subject: str) -> None:
        self.subject = subject
        self.problems: list[str] = []
        self.notes: list[str] = []

    def error(self, message: str) -> None:
        self.problems.append(message)

    def note(self, message: str) -> None:
        self.notes.append(message)

    @property
    def ok(self) -> bool:
        return not self.problems

    def finish(self, summary: str = "") -> int:
        """打印全部问题和结论，返回退出码。"""
        for message in self.notes:
            print(f"提示：{message}")
        for message in self.problems:
            print(f"问题：{message}")
        if self.problems:
            print(f"结论：{self.subject} 有 {len(self.problems)} 个问题")
            return 1
        print(f"结论：{self.subject} 通过" + (f"（{summary}）" if summary else ""))
        return 0


def page_dirs(act: str) -> str:
    """页图所在目录：pages/<幕 id>/。"""
    return f"pages/{act}"
