"""Pack the original artwork into lossless 64-pixel tiles and author the exploration routes."""
from collections import deque
import json
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Unity/Assets/Resources"
STAGE = ROOT / "style/stage/StorySets"
MAPS = ASSETS / "StoryMaps"
KIT = ROOT / "style/tiles"
WIDTH, HEIGHT, TILE = 504, 232, 64
STEP = 4
COLS, ROWS = (WIDTH + TILE - 1)//TILE, (HEIGHT + TILE - 1)//TILE

def route(label, target, at):
    return dict(label=label, target=target, x=at[0], y=at[1])

def inspect(label, at, note, prop="", activity=""):
    return dict(label=label, x=at[0], y=at[1], note=note, prop=prop, activity=activity)

def room(key, name, outside, paths, points):
    return dict(id=key, title=name, outdoor=outside, paths=paths, points=points)

rooms = [
    room("newsstand_dusk","街角报摊",True,[[(111,150),(145,166),(217,199),(253,213),(331,170)],[(111,150),(93,135),(104,111),(147,90)]],[
        inspect("今日杂志",(145,166),"1974 年 7 月号的封面上，Mark-8 占了最醒目的一栏。","magazine"),
        route("回家","kitchen_day",(253,213)),route("去无线电俱乐部","club_room",(331,170)),route("沿街去邮筒","mailbox_day",(147,90))]),
    room("kitchen_day","家中厨房",False,[[(30,204),(112,188),(162,201),(268,217),(318,186)],[(112,188),(125,160),(133,132)]],[
        route("出门去报摊","newsstand_dusk",(30,204)),inspect("桌上的信封",(133,132),"把剪下的邮购单和五美元装进信封，收件地址写在封面。","envelope"),
        route("去卧室","bedroom_night",(318,186))]),
    room("club_room","无线电俱乐部",False,[[(22,214),(88,213),(145,219),(315,222),(358,191),(339,160)],[(22,214),(22,155),(29,123),(25,104)],[(29,123),(31,141)]],[
        route("出门到街角","newsstand_dusk",(25,104)),inspect("杂志架",(31,141),"旧期刊夹着一页邮购广告。纸上还留着上次抄地址的铅笔印。","magazine","n01a"),
        inspect("和雷说话",(339,160),"雷说 Mark-8 提供的是图纸和空板，芯片得自己找。","booklet","n01b")]),
    room("mailbox_day","街角邮筒",True,[[(94,145),(139,152),(214,179),(252,196),(316,165),(334,145)],[(214,179),(229,147),(248,139)]],[
        route("回到报摊","newsstand_dusk",(94,145)),inspect("邮筒投信口",(248,139),"投信口下方写着收信时间。寄出的订单还要等几天才有回音。","envelope"),
        route("去旧货店","surplus_shop",(334,145)),route("去车库旧货摊","yard_sale",(252,196))]),
    room("bedroom_night","卧室 · 夜",False,[[(30,203),(94,196),(164,217),(239,223),(305,190),(315,164)],[(94,196),(66,166)],[(239,223),(267,191),(267,176)]],[
        route("回厨房","kitchen_day",(30,203)),inspect("床边资料包",(66,166),"说明书只有图纸、制作说明和实验。零件清单还得逐样核对。","booklet"),
        route("走到工作台","workbench",(315,164)),inspect("检查空插座",(267,176),"保持 8008 插座为空，按检修记录检查引脚对地电压。","multimeter","n06")]),
    room("surplus_shop","旧货店",False,[[(23,193),(84,199),(174,222),(241,214),(273,183)],[(84,199),(62,161)],[(241,214),(327,222),(351,207)]],[
        route("出店去邮筒","mailbox_day",(23,193)),inspect("1101 零件柜",(62,161),"这一排共 8 片 1101。每片提供一位，八位才能拼成一个字节。","chip1101","n03"),
        inspect("柜台上的芯片",(273,183),"包装上的型号比卖家的报价更值得先看一眼。","chip8008"),route("去零件市场","parts_market",(351,207))]),
    room("yard_sale","车库旧货摊",True,[[(33,211),(125,215),(179,189),(219,189),(254,205),(311,191),(345,166)],[(179,189),(163,146),(150,133)]],[
        route("回街角邮筒","mailbox_day",(33,211)),inspect("旧收音机",(150,133),"收音机天线还能伸缩，木壳边角已经有些磨损。","radio_old"),
        route("去大学机房","campus_lab",(345,166)),route("去零件市场","parts_market",(254,205))]),
    room("campus_lab","大学机房",False,[[(40,218),(112,224),(146,190),(169,156)],[(146,190),(210,217),(277,219),(290,205)],[(169,156),(164,138),(168,117)]],[
        route("离开机房","yard_sale",(40,218)),inspect("磁带归档",(168,117),"黛娜把待归档的磁带单独放在柜旁。盒上的编号按顺序排。","reel_drive"),
        inspect("旧电传机",(290,205),"这台退役电传可以搬回家。装好 Mark-8 后，从 3:0 串行输出连到它的输入。","teletype","assembly")]),
    room("parts_market","零件市场",True,[[(27,202),(93,204),(149,181),(176,154),(192,146)],[(149,181),(210,207),(245,221),(302,221),(343,192),(351,167)]],[
        route("回旧货店","surplus_shop",(27,202)),inspect("比较 8008 的标签",(192,146),"两颗都是 Intel 8008。原厂标价 120 美元，处理品店约 50 美元。","chip8008","n05"),
        route("去车库旧货摊","yard_sale",(343,192))]),
    room("workbench","工作台",False,[[(126,204),(157,206),(214,217),(276,216),(306,194)],[(214,217),(241,185),(242,171)]],[
        route("回到卧室","bedroom_night",(126,204)),inspect("检修主板",(242,171),"1 脚的对地电压应是 −9 V。在其他引脚读到相同值时，检查焊桥。","multimeter","n06"),
        inspect("装机和接线",(306,194),"装好 CPU、内存和前面板，再连接电传机。装机台里有分步手册。","pcb","assembly"),route("到书桌前","desk_wall",(276,216))]),
    room("desk_wall","书桌",False,[[(153,204),(182,209),(234,222),(289,222),(320,192)],[(182,209),(171,181),(175,165)]],[
        route("回工作台","workbench",(153,204)),inspect("串行插口",(175,165),"接线单写着 OUTPUT 3:0。", "teletype","n07"),
        inspect("拨码与数据灯",(320,192),"H 的 ASCII 码是 48H。数据灯从 D7 排到 D0。","front_panel","n08"),route("到卧室窗边","bedroom_dawn",(289,222))]),
    room("bedroom_dawn","卧室 · 清晨",False,[[(32,199),(97,186),(167,216),(232,222),(306,200),(309,174)]],[
        route("回到书桌","desk_wall",(32,199)),inspect("电传机与打印纸",(309,174),"电传的卷纸留着最后一次测试输出。","typed_sheet")]),
]

def get_layers(key):
    suffixes = ("","_mid","_near")
    layers = [Image.open(STAGE / (key+suffix+".png")).convert("RGBA") for suffix in suffixes]
    if key == "club_room":
        layers[0].alpha_composite(Image.open(STAGE/"club_entry.png").convert("RGBA"))
    return layers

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

def build():
    MAPS.mkdir(parents=True, exist_ok=True)
    packed = []
    for room in rooms:
        key = room["id"]
        layers = get_layers(key)
        assert all(layer.size == (WIDTH, HEIGHT) for layer in layers)
        atlas = Image.new("RGBA",(COLS*TILE, ROWS*TILE*3))
        for index, layer in enumerate(layers):
            for row in range(ROWS):
                for col in range(COLS):
                    x,y=col*TILE,row*TILE
                    patch=layer.crop((x,y,min(x+TILE,WIDTH),min(y+TILE,HEIGHT)))
                    atlas.paste(patch, (x,y+index*ROWS*TILE))
        atlas.save(MAPS / (key+".png"))
        with Image.open(MAPS / (key+".png")) as exported:
            assert all(exported.crop((0,i*ROWS*TILE,WIDTH,i*ROWS*TILE+HEIGHT)).tobytes()
                       == layer.tobytes() for i,layer in enumerate(layers))
        mask = Image.new("L",(WIDTH,HEIGHT))
        draw = ImageDraw.Draw(mask)
        paths=room["paths"]
        for path in paths:
            draw.line(path,fill=255,width=18,joint="curve")
            for x,y in path:
                draw.ellipse((x-8,y-8,x+8,y+8),fill=255)
        cols,rows=WIDTH//STEP,HEIGHT//STEP
        cells = ["".join("1" if mask.getpixel((x*STEP+STEP//2,y*STEP+STEP//2)) else "0" for x in range(cols))
                 for y in range(rows)]
        start = tuple(value//STEP for value in paths[0][0])
        queue=deque([start])
        reached={start}
        while queue:
            x,y=queue.popleft()
            for nx,ny in ((x+1,y),(x-1,y),(x,y+1),(x,y-1)):
                if 0<=nx<cols and 0<=ny<rows and cells[ny][nx]=="1" and (nx,ny) not in reached:
                    reached.add((nx,ny))
                    queue.append((nx,ny))
        for point in room["points"]:
            assert (point["x"]//STEP,point["y"]//STEP) in reached,(key,point)
            if point.get("target"):
                destination=next(r for r in rooms if r["id"]==point["target"])
                assert any(other.get("target")==key for other in destination["points"]),(key,point)
        room_data = {key:value for key,value in room.items() if key != "paths"}
        packed.append(dict(room_data, spawnX=start[0],spawnY=start[1],walk=cells))
    (MAPS/"maps.json").write_text(json.dumps({"maps":packed},ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    print(f"Verified {len(packed)} maps, {sum(len(r['points']) for r in packed)} reachable points, pixel-exact layer atlases.")

if __name__ == "__main__":
    build()
    build_kit()
