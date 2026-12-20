"""把成品自检截的图拼成总览图。

用法：
    zcode-python -B -X utf8 tools/player_sheet.py out/player-shots/16x9 out/_view/sheet.png [每张缩到多宽]

每张图上面标文件名，三列排。只用来审图，不进交付物。
"""
from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image, ImageDraw


def main(argv: list[str]) -> int:
    folder, target = Path(argv[0]), Path(argv[1])
    thumb_w = int(argv[2]) if len(argv) > 2 else 640
    shots = sorted(folder.glob("*.png"))
    if not shots:
        print(f"{folder} 里没有图")
        return 1
    cols = 3
    w, h = Image.open(shots[0]).size
    thumb_h = round(h * thumb_w / w)
    rows = (len(shots) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * thumb_w + (cols + 1) * 6, rows * (thumb_h + 24) + 6), (30, 24, 20))
    draw = ImageDraw.Draw(sheet)
    for i, shot in enumerate(shots):
        image = Image.open(shot).convert("RGB")
        if image.size != (thumb_w, thumb_h):
            image = image.resize((thumb_w, thumb_h), Image.LANCZOS)
        x = 6 + (i % cols) * (thumb_w + 6)
        y = 6 + (i // cols) * (thumb_h + 24)
        draw.text((x + 4, y + 2), shot.stem, fill=(240, 230, 200))
        sheet.paste(image, (x, y + 18))
    sheet.save(target)
    print(f"{target} {sheet.size[0]}×{sheet.size[1]}，{len(shots)} 张")
    return 0


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
