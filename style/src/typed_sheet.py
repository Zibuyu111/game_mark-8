"""生成“打好的纸”道具：一张钉在墙上的纸，上面是电传打出的 HELLO WORLD。

用法：zcode-python -B -X utf8 style/src/typed_sheet.py
"""
from __future__ import annotations

import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))

import pixelkit as pk  # noqa: E402


def main() -> int:
    kit = pk.load()
    w, h = 150, 92
    im = kit.new_image(w, h, fill="key")
    kit.rect(im, (2, 4, w - 4, h - 6), fill="paper", outline="ink", width=1)
    kit.rect(im, (3, 5, w - 6, 2), fill="paper_sh")                       # 上边一道折影
    kit.rect(im, (w // 2 - 3, 0, 6, 6), fill="led_red", outline="ink", width=1)  # 图钉
    kit.text(im, 12, 14, "MARK-8   8008", font="code", color="metal_sh")
    for i in range(3):                                                      # 前面几行没打完的
        kit.rect(im, (12, 30 + i * 6, 12 + [96, 70, 84][i], 1), fill="metal_sh")
    kit.text(im, (w - kit.measure("HELLO WORLD", font="code", size=24)) // 2, 48, "HELLO WORLD",
             font="code", color="ink", size=24)
    kit.line(im, [(6, 8), (6, 84), (133, 84)], color="white")
    kit.line(im, [(10, 78), (124, 78)], color="paper_sh")
    kit.polygon(im, [(136, 81), (146, 81), (137, 89)], fill="paper_sh", outline="metal_sh")
    kit.points(im, [(w // 2 - 1, 1)], color="dusk_or")
    kit.save_image(im, "style/props/typed_sheet.png", transparent="key")
    print("style/props/typed_sheet.png", im.size)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
