"""Build the source material kit and export the current editable Tiled scenes."""
import json
from pathlib import Path
from PIL import Image, ImageDraw

from build_tiled_world import build

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Unity/Assets/Resources"
STAGE = ROOT / "style/stage/StorySets"
KIT = ROOT / "style/tiles"


def build_kit():
    materials = [
        ("walnut_floor", "club_room", (58,158)),
        ("blue_lab_tiles", "campus_lab", (16,167)),
        ("dusk_paving", "newsstand_dusk", (191,96)),
        ("dusk_road", "newsstand_dusk", (56,126)),
        ("old_shop_wall", "surplus_shop", (6,9)),
        ("bedroom_wall", "bedroom_night", (8,0)),
        ("shop_floor", "surplus_shop", (31,162)),
        ("market_paving", "parts_market", (0,0)),
    ]
    foreground = [
        "magazine", "booklet", "envelope", "radio_old", "teletype", "reel_drive",
        "parts_box", "chip1101", "chip8008", "pcb", "multimeter", "front_panel",
    ]
    metadata = {"materials": [], "props": []}
    KIT.mkdir(parents=True, exist_ok=True)
    atlas = Image.new("RGBA", (256, 128))
    for i, (name, scene, (x,y)) in enumerate(materials):
        with Image.open(STAGE/(scene+".png")) as source:
            cell = source.crop((x,y,x+64,y+64))
        u,v = i%4*64,i//4*64
        atlas.paste(cell,(u,v))
        metadata["materials"].append(dict(id=name, source=scene, x=u, y=v, w=64, h=64))
    atlas.save(KIT/"materials.png")

    props = []
    for name in foreground:
        with Image.open(ROOT / "style/stage/StoryProps" / (name+".png")) as source:
            image = source.convert("RGBA")
            props.append((name, image.crop(image.getbbox())))
    cell_w = ((max(im.width for _,im in props)+31)//32)*32
    cell_h = ((max(im.height for _,im in props)+31)//32)*32
    atlas = Image.new("RGBA", (cell_w*4, cell_h*3))
    for i,(name,image) in enumerate(props):
        x,y = i%4*cell_w,i//4*cell_h
        atlas.paste(image,(x,y))
        metadata["props"].append(dict(id=name, x=x, y=y, w=image.width, h=image.height))
    atlas.save(KIT/"objects.png")
    (KIT/"atlas.json").write_text(json.dumps(metadata,indent=2)+"\n",encoding="utf-8")

    token = Image.new("RGBA", (38,12))
    cursor = ImageDraw.Draw(token)
    cursor.ellipse((0,1,37,11),fill=(18,17,28,161))
    cursor.ellipse((4,1,33,8),outline=(237,187,113,255))
    path = ASSETS / "StoryTiles" / "foot_marker.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    token.save(path)

if __name__ == "__main__":
    build_kit()
    build()
