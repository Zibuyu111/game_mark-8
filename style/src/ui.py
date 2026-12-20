"""生成 style/ui/ 下的界面贴图（docs/ui-sprites.md 的清单）。

用法::

    zcode-python -B -X utf8 style/src/ui.py

按清单尺寸的一半来画（像素颗粒是 2 个画布单位），保存前最近邻放大 2 倍，
仍是 P 模式、只用调色板颜色。按钮上不画字；act、tag 上的字是放大前画的点阵。
另外在系统临时目录写一张预览图 mark8_ui_preview.png。
"""
from __future__ import annotations

import sys
import pathlib
import tempfile

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "tools"))

import pixelkit as pk  # noqa: E402
from PIL import Image  # noqa: E402

ROOT = pathlib.Path(__file__).resolve().parents[2]
OUT = ROOT / "style" / "ui"


def build_panel(kit: pk.Kit) -> Image.Image:
    """ui_panel 64×64（画布 128×128，九宫 24）：木纹深棕面板，ink 描边，内侧金线。"""
    im = kit.new_image(64, 64, fill="wood_sh")
    kit.rect(im, (0, 0, 64, 64), outline="ink")
    kit.rect(im, (2, 2, 60, 60), outline="wood")
    kit.rect(im, (4, 4, 56, 56), outline="shirt_y_sh")
    kit.line(im, [(5, 4), (58, 4)], color="gold")
    kit.line(im, [(4, 5), (4, 58)], color="gold")
    kit.line(im, [(5, 58), (58, 58)], color="hair_brn")
    for x, y in ((7, 7), (56, 7), (7, 56), (56, 56)):
        kit.rect(im, (x - 1, y - 1, 3, 3), fill="ink")
        kit.points(im, [(x, y), (x + 1, y)], color="gold")
    return im


def build_card(kit: pk.Kit) -> Image.Image:
    """ui_card 80×80（画布 160×160，九宫 24）：米黄纸卡，圆角，内侧细线。"""
    im = kit.new_image(80, 80, fill="key")
    kit.rounded_rect(im, (0, 0, 80, 80), radius=4, fill="paper", outline="ink")
    kit.rounded_rect(im, (3, 3, 74, 74), radius=3, outline="paper_sh")
    kit.line(im, [(7, 5), (72, 5)], color="white")
    kit.line(im, [(5, 7), (5, 72)], color="white")
    kit.line(im, [(8, 74), (71, 74)], color="skin_sh")
    return im


def _button(kit: pk.Kit, base: str, shadow: bool) -> Image.Image:
    """btn_* 64×32（画布 128×64，九宫 16）：ink 描边，右、下一条阴影。"""
    im = kit.new_image(64, 32, fill="key")
    kit.rounded_rect(im, (0, 0, 64, 32), radius=3, fill=base, outline="ink")
    if shadow:
        kit.line(im, [(2, 29), (61, 29)], color="wood_sh", width=2)
        kit.line(im, [(60, 4), (60, 28)], color="shirt_y_sh")
        kit.line(im, [(3, 2), (60, 2)], color="paper")
        kit.line(im, [(4, 3), (59, 3)], color="gold")
    else:
        kit.line(im, [(3, 3), (60, 3)], color="wood_sh")
        kit.line(im, [(4, 28), (59, 28)], color="gold")
    return im


def build_tty_paper(kit: pk.Kit) -> Image.Image:
    """tty_paper 64×64（画布 128×128，九宫 8）：白纸，每 8 像素一条淡线。"""
    im = kit.new_image(64, 64, fill="white")
    for y in (4, 59):
        kit.line(im, [(0, y), (63, y)], color="paper_sh")
    for x in (2, 61):
        kit.line(im, [(x, 4), (x, 59)], color="paper")
    return im


def build_act(kit: pk.Kit, ch: str) -> Image.Image:
    """act_* 48×24（画布 96×48）：ink 圆角块，paper 点阵字。"""
    im = kit.new_image(48, 24, fill="key")
    kit.rounded_rect(im, (0, 0, 48, 24), radius=5, fill="ink")
    kit.rounded_rect(im, (2, 2, 44, 20), radius=4, outline="wood")
    kit.line(im, [(7, 3), (40, 3)], color="gold")
    kit.text(im, 24, 12, ch, font="sfx", color="paper", anchor="mm")
    return im


def build_tag(kit: pk.Kit, text: str, base: str) -> Image.Image:
    """tag_* 48×20（画布 96×40）：色底、ink 描边、paper 点阵字。"""
    im = kit.new_image(48, 20, fill="key")
    kit.rounded_rect(im, (0, 0, 48, 20), radius=3, fill=base, outline="ink")
    kit.line(im, [(4, 2), (43, 2)], color="paper_sh")
    kit.line(im, [(5, 17), (42, 17)], color="shirt_gn_sh" if base == "shirt_gn" else "shirt_rd_sh")
    kit.text(im, 24, 10, text, font="dialogue", color="paper", anchor="mm")
    return im


def build_icon_card(kit: pk.Kit) -> Image.Image:
    """icon_card 24×24（画布 48×48）：小卡片加角上的星。"""
    im = kit.new_image(24, 24, fill="key")
    kit.rounded_rect(im, (2, 5, 17, 16), radius=2, fill="paper", outline="ink")
    kit.line(im, [(5, 10), (16, 10)], color="paper_sh")
    kit.line(im, [(5, 13), (13, 13)], color="paper_sh")
    kit.line(im, [(5, 7), (12, 7)], color="white")
    kit.line(im, [(5, 18), (15, 18)], color="wood")
    kit.polygon(im, [(18, 1), (19, 5), (23, 6), (19, 7), (18, 11), (17, 7), (13, 6), (17, 5)],
                fill="gold", outline="ink")
    return im


def build_icon_menu(kit: pk.Kit) -> Image.Image:
    """icon_menu 24×24（画布 48×48）：三条横线。"""
    im = kit.new_image(24, 24, fill="key")
    for y in (5, 11, 17):
        kit.line(im, [(4, y + 1), (21, y + 1)], color="wood_sh", width=2)
        kit.line(im, [(3, y), (20, y)], color="ink", width=2)
    return im


def _arrow(kit: pk.Kit, flip: bool) -> Image.Image:
    """arrow_* 24×24（画布 48×48）：ink 圆底、paper 箭头。"""
    im = kit.new_image(24, 24, fill="key")
    kit.ellipse(im, (0, 0, 24, 24), fill="ink")
    kit.ellipse(im, (2, 2, 20, 20), outline="wood")
    if flip:
        kit.polygon(im, [(15, 6), (9, 12), (15, 18), (15, 15), (12, 12), (15, 9)], fill="paper")
    else:
        kit.polygon(im, [(9, 6), (15, 12), (9, 18), (9, 15), (12, 12), (9, 9)], fill="paper")
    return im


def build_dot(kit: pk.Kit, on: bool) -> Image.Image:
    """dot_* 8×8（画布 16×16）。"""
    im = kit.new_image(8, 8, fill="key")
    kit.ellipse(im, (0, 0, 8, 8), fill="dusk_or" if on else "paper_sh", outline="ink")
    if on:
        kit.points(im, [(2, 2)], color="white")
    kit.points(im, [(4, 5), (5, 5)], color="shirt_y_sh" if on else "metal_sh")
    return im


def build_white(kit: pk.Kit) -> Image.Image:
    """ui_white 4×4（画布 8×8）：纯白。"""
    return kit.new_image(4, 4, fill="white")


def upscale2(im: Image.Image) -> Image.Image:
    """最近邻放大 2 倍，保持 P 模式和调色板。"""
    return im.resize((im.width * 2, im.height * 2), Image.Resampling.NEAREST)


def make_preview(images: list[tuple[str, Image.Image]], path: pathlib.Path) -> None:
    """把贴图拼到中灰底预览图上，供 Read 检查（已是放大 2 倍的成品尺寸）。"""
    from PIL import ImageDraw
    cols = 4
    cell_w = max(im.width for _, im in images) + 32
    cell_h = max(im.height for _, im in images) + 30
    rows = (len(images) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * cell_w, rows * cell_h), (90, 100, 96))
    draw = ImageDraw.Draw(sheet)
    for i, (name, im) in enumerate(images):
        cx, cy = (i % cols) * cell_w, (i // cols) * cell_h
        rgba = im.convert("RGBA")
        pixels = rgba.load()
        for yy in range(rgba.height):
            for xx in range(rgba.width):
                if pixels[xx, yy][:3] == (255, 0, 255):
                    pixels[xx, yy] = (0, 0, 0, 0)
        sheet.paste(rgba, (cx + 12, cy + 22), rgba)
        draw.text((cx + 10, cy + 6), name, fill=(20, 16, 12))
    sheet.save(path)


def main() -> int:
    kit = pk.load()
    OUT.mkdir(parents=True, exist_ok=True)
    act_chars = {"act_1": "起", "act_2": "承", "act_3": "转", "act_4": "合"}
    small: list[tuple[str, Image.Image]] = [
        ("ui_panel", build_panel(kit)),
        ("ui_card", build_card(kit)),
        ("btn_normal", _button(kit, "shirt_y", True)),
        ("btn_hover", _button(kit, "dusk_or", True)),
        ("btn_pressed", _button(kit, "shirt_y_sh", False)),
        ("tty_paper", build_tty_paper(kit)),
        ("act_1", build_act(kit, act_chars["act_1"])),
        ("act_2", build_act(kit, act_chars["act_2"])),
        ("act_3", build_act(kit, act_chars["act_3"])),
        ("act_4", build_act(kit, act_chars["act_4"])),
        ("tag_fact", build_tag(kit, "史实", "shirt_gn")),
        ("tag_fiction", build_tag(kit, "演绎", "shirt_rd")),
        ("icon_card", build_icon_card(kit)),
        ("icon_menu", build_icon_menu(kit)),
        ("arrow_left", _arrow(kit, True)),
        ("arrow_right", _arrow(kit, False)),
        ("dot_on", build_dot(kit, True)),
        ("dot_off", build_dot(kit, False)),
        ("ui_white", build_white(kit)),
    ]
    images = []
    for name, im in small:
        big = upscale2(im)
        target = kit.save_image(big, OUT / f"{name}.png", transparent="key")
        images.append((name, big))
        print(f"{name:<13} {im.width}x{im.height} -> {big.width}x{big.height}  {target.name}")
    preview = pathlib.Path(tempfile.gettempdir()) / "mark8_ui_preview.png"
    make_preview(images, preview)
    print(f"预览图：{preview}")
    print(f"结论：生成 {len(images)} 张界面贴图")
    return 0


if __name__ == "__main__":
    sys.exit(main())
