"""把画好的素材装进 Unity 工程（Unity/）。

用法：zcode-python -B -X utf8 tools/export_unity.py

- pages/<幕>/<页 id>.png：按 canvas.exportScale 用最近邻放大，转成 RGB，写到 Unity/Assets/Resources/Pages/<页 id>.png。
  剧本里有、却还没画的页，生成一张写着“此页待补”的占位图，并在输出里列出来。
  Resources/Pages 里不在剧本里的旧图会删掉。
- page_back.png：纸的背面（米黄的纸加淡淡的横纹）。
- style/ui/*.png：复制到 Unity/Assets/Resources/UI/。
- sfx/*.wav：复制到 Unity/Assets/Resources/Sfx/。
- story/story.json、program/program.json：复制到 Unity/Assets/StreamingAssets/。
- sfx/sfx.json：复制到 Unity/Assets/StreamingAssets/sfx.json，把每条的 file 改写成 Resources 里的路径 "Sfx/<id>"。

退出码：0 成功；1 有占位页（素材没画完）；2 出错。
"""
from __future__ import annotations

import json
import shutil
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

import pixelkit as pk  # noqa: E402
from PIL import Image  # noqa: E402
from mk8common import ToolError, find_root, read_json, rel, resolve_path  # noqa: E402

SKIP_DIRS = {"Library", "Temp", "Logs", "obj", "UserSettings", ".vs", "Build"}


def _copy(src: Path, dst: Path) -> None:
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(src, dst)


def main() -> int:
    root = find_root(Path(__file__))
    kit = pk.load()
    unity = root / "Unity" / "Assets"
    pages_out = unity / "Resources" / "Pages"
    pages_out.mkdir(parents=True, exist_ok=True)
    story = read_json(root / "story" / "story.json")

    for folder in ("StorySets", "StoryProps", "Workshop"):
        for png in (root / "style" / "stage" / folder).glob("*.png"):
            _copy(png, unity / "Resources" / folder / png.name)

    wanted = [pid for act in story.get("acts", []) for pid in act.get("pages", []) if pid in story.get("pages", {})]
    missing: list[str] = []
    for old in pages_out.glob("*.png"):
        if old.name != "page_back.png" and old.stem not in wanted:
            old.unlink()
    for pid in wanted:
        spec = story["pages"][pid]
        src = root / "pages" / spec.get("act", "") / f"{pid}.png"
        if not src.is_file():
            im = kit.new_page("full", pid)
            kit.text(im, 24, 200, f"此页待补：{pid}", font="sfx", color="ink")
            kit.export_texture(im).save(pages_out / f"{pid}.png")
            missing.append(pid)
            continue
        with Image.open(src) as page:
            kit.export_texture(page).save(pages_out / f"{pid}.png")

    back = kit.new_image(kit.width, kit.height, fill="paper")
    kit.rect(back, (8, 8, kit.width - 16, kit.height - 16), outline="paper_sh")
    kit.rect(back, (13, 13, kit.width - 26, kit.height - 26), outline="white")
    for y in range(24, kit.height - 24, 11):
        kit.line(back, [(25, y), (kit.width - 26, y)], color="paper_sh")
    kit.line(back, [(30, 24), (30, kit.height - 25)], color="paper_sh")
    kit.export_texture(back).save(pages_out / "page_back.png")

    ui_src, ui_out = root / "style" / "ui", unity / "Resources" / "UI"
    if ui_src.is_dir():
        ui_out.mkdir(parents=True, exist_ok=True)
        for png in ui_src.glob("*.png"):
            _copy(png, ui_out / png.name)

    sfx_src, sfx_out = root / "sfx", unity / "Resources" / "Sfx"
    sfx_out.mkdir(parents=True, exist_ok=True)
    for wav in sfx_src.glob("*.wav"):
        _copy(wav, sfx_out / wav.name)

    streaming = unity / "StreamingAssets"
    streaming.mkdir(parents=True, exist_ok=True)
    for folder, name in (("story", "story.json"), ("program", "program.json")):
        src = root / folder / name
        if src.is_file():
            _copy(src, streaming / name)
        else:
            print("警告：找不到", rel(src))
    sfx_json = sfx_src / "sfx.json"
    if sfx_json.is_file():
        data = read_json(sfx_json)
        for sound in data.get("sounds", []):
            sound["file"] = "Sfx/" + str(sound.get("id"))
        (streaming / "sfx.json").write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    print(f"页图 {len(wanted) - len(missing)} 张，占位 {len(missing)} 张，界面贴图 {len(list(ui_src.glob('*.png'))) if ui_src.is_dir() else 0} 张，"
          f"音效 {len(list(sfx_src.glob('*.wav')))} 个 → {rel(pages_out.parent.parent)}")
    if missing:
        print("还没画的页：", "、".join(missing))
        return 1
    print("没有占位页")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
