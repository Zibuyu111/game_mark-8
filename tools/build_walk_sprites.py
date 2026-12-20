"""Create the full-body map sprite sheets. Each row is down, left, right, up."""
from pathlib import Path
import itertools
import json
import os
import subprocess
import sys

from PIL import Image, ImageDraw, ImageChops

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Unity/Assets/Resources/MapActors"
SIZE = (36, 48)
INK = "#181821"

CAST = {
    "player": ("#262735", "#414852", "#646a76", "#242a3a", "#393b50", "#62566a", "#c49277", "#e6bb97"),
    "ray": ("#42483b", "#63694e", "#8c9070", "#303a3d", "#4b5b5e", "#8b7e70", "#c6997d", "#ecd0a7"),
    "sal": ("#303a48", "#465260", "#71858a", "#282933", "#47444c", "#726772", "#c19073", "#e6be96"),
    "dana": ("#3c4d6c", "#5b7091", "#8799bb", "#373745", "#555467", "#604337", "#c8876c", "#edc1a0"),
}

def actor(who, direction, frame):
    dark, dress, lit, pants, seam, shade, skin, light = CAST[who]
    image = Image.new("RGBA", SIZE)
    draw = ImageDraw.Draw(image)
    side = direction in (1, 2)
    back = direction == 3
    phase = (0, -1, 0, 1)[frame]
    bob = frame % 2
    y = -bob
    hair = {"player": "#252537", "ray": "#aaa194", "sal": "#847675", "dana": "#af8754"}[who]
    hair_hi = {"player": "#454758", "ray": "#e4d9b5", "sal": "#b7ab9d", "dana": "#ebc48b"}[who]

    def poly(fill, points, outline=None):
        p = [(x, yy + y) for x, yy in points]
        draw.polygon(p, fill=fill, outline=outline)

    def line(fill, *points):
        draw.line([(x, yy + y) for x, yy in points], fill=fill)

    y = 0
    stride = (0, 2, 0, -2)[frame]
    for j, x in enumerate((13, 20) if not side else (15, 19)):
        stride1 = stride if j == 0 else -stride
        dx = stride1 if side else (1 if j else -1)
        foot = 45 - (max(0, stride1) if not side else abs(stride1) // 2)
        poly(pants, [(x-3,31),(x+4,31),(x+4,37),(x+2+dx,foot-2),
                     (x-3+dx,foot-2),(x-3,38)], INK)
        line(seam, (x-1,34),(x-1,38),(x+dx-1,foot-3))
        poly("#272631", [(x-3+dx,foot-3),(x+2+dx,foot-3),(x+4+dx,foot-1),
                         (x+4+dx,foot+1),(x-4+dx,foot+1),(x-4+dx,foot-1)], INK)
        line("#66606b",(x-1+dx,foot-2),(x+2+dx,foot-2))

    y = -bob
    offsets = (-phase*2, phase*2)
    for j, x in enumerate((9, 25) if not side else (12, 23)):
        dy = offsets[j]
        poly(dark, [(x-3,21),(x+3,21),(x+4,26),(x+3,31+dy),(x-2,33+dy),
                    (x-4,30+dy),(x-4,25)], INK)
        line(dress,(x-2,23),(x-3,28+dy),(x-2,30+dy))
        poly(skin, [(x-2,30+dy),(x+2,30+dy),(x+2,33+dy),(x,35+dy),(x-2,34+dy)], shade)
        line(light,(x-1,32+dy),(x-1,33+dy))

    poly(dark, [(13,18),(22,18),(26 if not side else 24,23),(25,29),(24,35),
                (18,36),(11,35),(10,31),(10,23)], INK)
    poly(dress, [(13,21),(21,21),(24,24),(23,29),(21,34),(13,33),(12,28)])
    line(lit,(14,22),(13,25),(13,29))
    line(dark,(12,33),(17,34),(22,33))
    if back:
        line(lit,(13,24),(17,25),(22,24))
        line(dark,(16,27),(16,31))
    else:
        line(lit,(12,22),(15,24),(17,22),(20,24),(23,22))
        line(dark,(17,25),(17,32))
        line(lit,(21,27),(23,27),(23,30))
        draw.point((18,29+y),fill=lit)
        draw.point((18,32+y),fill=lit)
    poly(skin, [(14,16),(21,16),(21,21),(18,23),(15,21)], shade)

    if who == "dana":
        poly(hair, [(9,10),(11,4),(16,2),(23,3),(27,7),(28,19),
                    (26,23),(21,22),(17,20),(11,22),(8,19)], INK)
        line(hair_hi,(10,19),(12,15),(12,10),(16,4),(21,4))
        line("#cf9e65",(25,6),(26,12),(26,20))

    if side:
        poly(skin, [(12,8),(16,5),(22,6),(25,10),(24,16),(21,20),(15,20),
                    (13,18),(13,16),(10,15),(12,13)], INK)
        poly(light, [(12,13),(13,10),(17,8),(21,8),(21,14),(19,17),(16,18),(13,16)])
        line(shade,(15,18),(17,18),(20,16))
    else:
        poly(skin, [(11,8),(14,5),(21,5),(24,8),(26,13),(24,18),(21,21),
                    (15,21),(11,18),(9,13)], INK)
        poly(light, [(12,10),(16,7),(21,8),(23,10),(23,16),(20,19),
                     (15,18),(12,15)])
        line(shade,(10,14),(12,16),(13,18),(17,20),(20,20))
    if back:
        poly(hair, [(10,8),(13,4),(19,3),(24,5),(26,9),(25,16),(22,20),
                    (12,19),(9,15)], INK)
        line(hair_hi,(11,11),(13,7),(18,5),(22,6))
        line(shade,(13,16),(19,18),(23,16))
    elif who == "player":
        poly(hair, [(9,12),(8,9),(10,5),(13,5),(15,2),(21,2),(24,4),(27,8),
                    (26,12),(24,15),(22,12),(20,10),(17,10),(15,12),(12,12),(11,15)], INK)
        line(hair_hi,(10,9),(13,6),(16,6),(19,4),(22,6))
        line("#333546",(11,10),(15,9),(18,8),(22,9))
    elif who == "ray":
        line(hair_hi,(10,13),(10,9),(12,6),(16,5),(21,5),(24,8),(25,13))
        poly(hair_hi, [(11,15),(14,16),(16,17),(18,16),(22,16),(23,18),
                       (21,21),(18,23),(15,21),(12,19)], hair)
        line("#bdb1a0",(14,18),(16,21),(19,21),(21,18))
    elif who == "sal":
        poly(hair, [(9,12),(10,7),(13,4),(18,3),(22,4),(26,8),(26,13),
                    (24,15),(23,10),(20,7),(16,7),(13,9),(12,13)], INK)
        line(hair_hi,(11,9),(14,6),(18,5),(21,6),(24,8))
        line(shade,(15,17),(18,16),(21,17))
    else:
        poly(hair, [(9,12),(9,8),(12,4),(16,3),(21,3),(25,6),(27,11),(24,13),
                    (23,9),(20,9),(19,7),(16,8),(15,10),(13,9),(11,13)], None)
        line(hair_hi,(11,8),(14,5),(18,4),(22,5),(24,7))
        line("#d7a66a",(24,10),(25,15),(25,19))

    if not back:
        if side:
            if who in ("player", "ray", "sal"):
                line(INK,(12,12),(16,12),(16,14),(13,14),(12,13))
                line(shade,(16,12),(20,12))
            else:
                line(INK,(13,12),(16,12))
                draw.point((14,13+y),fill="#677a97")
            line(shade,(13,17),(15,17))
        else:
            line(INK,(12,13),(15,13))
            line(INK,(20,13),(23,13))
            if who != "dana":
                line(shade,(12,14),(13,15),(15,15),(16,13),(19,13),
                     (20,15),(22,15),(23,14))
            else:
                draw.point((14,14+y),fill="#617ca3")
                draw.point((21,14+y),fill="#617ca3")
            line(shade,(16,17),(19,17))

    if direction == 2:
        return image.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    return image

def draw_runs(image):
    for y in range(image.height):
        x = 0
        for rgba, group in itertools.groupby(image.getpixel((i,y)) for i in range(image.width)):
            width = sum(1 for _ in group)
            if rgba[3]:
                yield dict(x=x, y=y, w=width, color=bytes(rgba).hex())
            x += width

def export_from_pixelorama(sheets):
    bridge = Path(os.environ["LOCALAPPDATA"]) / "Programs/Pixelorama-MCP/server.py"
    with subprocess.Popen([sys.executable, "-I", str(bridge)], stdin=subprocess.PIPE,
                          stdout=subprocess.PIPE, encoding="utf-8") as process:
        ids = itertools.count(1)

        def call(method, **args):
            msg = dict(jsonrpc="2.0", id=next(ids), method="tools/call",
                       params=dict(name="pixelorama_"+method, arguments=args))
            process.stdin.write(json.dumps(msg) + "\n")
            process.stdin.flush()
            result = json.loads(process.stdout.readline())["result"]
            if result.get("isError"):
                raise RuntimeError(result["content"][0]["text"])
            return json.loads(result["content"][0]["text"])

        try:
            call("status")
            for who, sheet in sheets.items():
                project = call("new", name="Mark-8 walk · "+who, width=sheet.width, height=sheet.height)["project"]
                call("draw", project=project, frame=0, layer=0, rects=list(draw_runs(sheet)))
                result = call("export", project=project, columns=1)
                frame, = Path(result["directory"]).glob("frame_*.png")
                with Image.open(frame) as source:
                    actual = source.convert("RGBA")
                    assert not ImageChops.difference(actual,sheet).getbbox(alpha_only=False), who
                    yield who, actual
        finally:
            process.stdin.close()

def build(use_pixelorama):
    OUT.mkdir(parents=True,exist_ok=True)
    sheets = {}
    for who in CAST:
        sheet = Image.new("RGBA",(SIZE[0]*4,SIZE[1]*4))
        for direction in range(4):
            for frame in range(4):
                sheet.paste(actor(who,direction,frame),(frame*SIZE[0],direction*SIZE[1]))
        sheets[who] = sheet
    source = export_from_pixelorama(sheets) if use_pixelorama else sheets.items()
    for who, sheet in source:
        sheet.save(OUT/(who+".png"))
    effects = OUT.parent / "StoryTiles"
    effects.mkdir(exist_ok=True)
    lamp = Image.new("RGBA",(48,32))
    paint = ImageDraw.Draw(lamp)
    for i,alpha in enumerate((18,31,48,72,102,133)):
        paint.ellipse((i*3,i*2,47-i*3,31-i*2),fill=(255,195,102,alpha))
    lamp.save(effects/"lamp_glow.png")
    device = Image.new("RGBA",(12,6))
    paint = ImageDraw.Draw(device)
    paint.rectangle((0,0,11,5), fill="#2b313b")
    paint.rectangle((2,1,4,4), fill="#ffe095")
    paint.rectangle((7,1,9,4), fill="#a8e9af")
    device.save(effects/"device_glow.png")

if __name__ == "__main__":
    build("--pixelorama" in sys.argv)
