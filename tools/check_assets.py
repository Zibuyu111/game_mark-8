"""核对几个 json 里提到的文件都在，页图齐全。

用法::

    zcode-python -B -X utf8 tools/check_assets.py

核对的内容：
- style/style.json（以及 style/props.json、style/scenes.json）里角色的 sheet、场景和道具的 image，
  四种字体的 file。缺了是问题。
- sfx/sfx.json 里每种音效的 file。缺了是问题。
- story/story.json 里每一页的页图 pages/<幕 id>/<页 id>.png。页图由 tools/render_pages.py 读剧本统一渲染，
  一页一个脚本的 pages/src/<幕 id>/<页 id>.py 是可选的。
  缺页只报告，不算问题：画师还在画的时候就要能跑这个脚本。
有问题退出码 1。
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import Report, ToolError, find_root, locate, read_json, rel, style_catalog  # noqa: E402


def check(style_path: Path, story_path: Path, sfx_path: Path) -> int:
    report = Report("素材文件")
    root = find_root(style_path, story_path)
    checked = 0

    # ---------- style.json ----------
    if not style_path.is_file():
        report.error(f"找不到 {style_path}")
    else:
        try:
            style = read_json(style_path)
            if isinstance(style, dict):
                catalog = style_catalog(style, root)
                entries: list[tuple[str, str, str]] = []
                for entry_id, entry in catalog["characters"].items():
                    entries.append((f"角色 {entry_id!r} 的设定图", str(entry.get("sheet") or ""), "sheet"))
                for entry_id, entry in catalog["scenes"].items():
                    entries.append((f"场景 {entry_id!r} 的背景图", str(entry.get("image") or ""), "image"))
                for entry_id, entry in catalog["props"].items():
                    entries.append((f"道具 {entry_id!r} 的图", str(entry.get("image") or ""), "image"))
                for label, relative, field in entries:
                    if not relative:
                        report.error(f"{label}：style.json 里没有写 {field}")
                        continue
                    path = Path(relative)
                    if not path.is_absolute():
                        path = root / path
                    checked += 1
                    if not path.is_file():
                        report.error(f"{label}：文件不存在：{rel(path, root)}")
                fonts = style.get("fonts") if isinstance(style.get("fonts"), dict) else {}
                for kind, spec in fonts.items():
                    file = spec.get("file") if isinstance(spec, dict) else None
                    if not isinstance(file, str) or not file:
                        report.error(f"字体 {kind!r}：没有写 file")
                        continue
                    path = Path(file)
                    if not path.is_absolute():
                        path = root / path
                    checked += 1
                    if not path.is_file():
                        report.error(f"字体 {kind!r}：字体文件不存在：{path}")
            else:
                report.error(f"{rel(style_path)} 的顶层要是对象")
        except ToolError as exc:
            report.error(str(exc))

    # ---------- sfx.json ----------
    if not sfx_path.is_file():
        report.error(f"找不到 {sfx_path}（先跑 tools/synth_sfx.py）")
    else:
        try:
            data = read_json(sfx_path)
            sounds = data.get("sounds") if isinstance(data, dict) else None
            if not isinstance(sounds, list):
                report.error(f"{rel(sfx_path)} 里没有 sounds 数组")
                sounds = []
            for sound in sounds:
                if not isinstance(sound, dict):
                    continue
                file = sound.get("file")
                if not isinstance(file, str) or not file:
                    report.error(f"音效 {sound.get('id')!r}：没有写 file")
                    continue
                path = Path(file)
                if not path.is_absolute():
                    path = root / path
                checked += 1
                if not path.is_file():
                    report.error(f"音效 {sound.get('id')!r}：文件不存在：{rel(path, root)}")
        except ToolError as exc:
            report.error(str(exc))

    # ---------- 页图 ----------
    missing_pages: list[str] = []
    missing_scripts: list[str] = []
    page_count = 0
    if not story_path.is_file():
        report.error(f"找不到 {story_path}")
    else:
        try:
            story = read_json(story_path)
            pages = story.get("pages") if isinstance(story, dict) else None
            if not isinstance(pages, dict):
                report.error(f"{rel(story_path)} 里没有 pages")
                pages = {}
            for page_id, page in pages.items():
                if not isinstance(page, dict):
                    continue
                act = str(page.get("act") or "")
                page_count += 1
                png = root / "pages" / act / f"{page_id}.png"
                script = root / "pages" / "src" / act / f"{page_id}.py"
                if not png.is_file():
                    missing_pages.append(f"{page_id}（{rel(png, root)}）")
                if not script.is_file():
                    missing_scripts.append(f"{page_id}（{rel(script, root)}）")
        except ToolError as exc:
            report.error(str(exc))
        known = {str(pid) for pid in pages}
        for png in sorted((root / "pages").glob("act*/*.png")) if (root / "pages").is_dir() else []:
            if png.stem not in known:
                report.note(f"{rel(png, root)} 不是 story.json 里的页")

    if page_count:
        if missing_pages:
            print(f"缺页：{len(missing_pages)} / {page_count} 页的页图还没有：" + "、".join(missing_pages))
        else:
            print(f"页图齐全：{page_count} 页都在。")
    if missing_scripts:
        # 页图现在是 tools/render_pages.py 读 story.json 统一渲染的，不再一页一个脚本；
        # 渲染脚本在，就不必再要 pages/src 下的单页脚本。
        renderer = root / "tools" / "render_pages.py"
        if renderer.is_file():
            print(f"绘图脚本：{len(missing_scripts)} 页由 {rel(renderer, root)} 按剧本统一渲染。")
        else:
            print(f"缺绘图脚本：{len(missing_scripts)} 页的 pages/src 脚本还没有：" + "、".join(missing_scripts))
    if report.ok:
        print(f"结论：素材文件都在（核对了 {checked} 个文件）" if checked else "结论：素材文件都在")
        return 0
    for message in report.notes:
        print(f"提示：{message}")
    for message in report.problems:
        print(f"问题：{message}")
    print(f"结论：素材文件有 {len(report.problems)} 个问题")
    return 1


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="核对素材文件和页图")
    parser.add_argument("--style", default=None, help="style.json 的路径")
    parser.add_argument("--story", default=None, help="story.json 的路径")
    parser.add_argument("--sfx", default=None, help="sfx.json 的路径")
    args = parser.parse_args(argv)
    root = find_root(args.style, args.story, args.sfx)
    style_path = locate(args.style, root, "style/style.json")
    story_path = locate(args.story, root, "story/story.json")
    sfx_path = locate(args.sfx, root, "sfx/sfx.json")
    return check(style_path, story_path, sfx_path)


if __name__ == "__main__":
    sys.exit(main())
