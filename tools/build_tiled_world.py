"""Initialize editable Tiled maps, then export their layers and objects for Unity."""
import argparse
from collections import deque
import json
from pathlib import Path
from xml.etree import ElementTree as ET

from PIL import Image, ImageDraw
from build_story_maps import ASSETS, HEIGHT, MAPS, ROOT, WIDTH, rooms

WORLD = ROOT / "world/tiled"

# Outlines in source-scene pixels. Furniture bases are represented by gaps in the floor.
FLOORS = {
    "newsstand_dusk":[(77,117),(90,96),(120,75),(182,77),(172,107),(133,137),(215,169),(259,193),(346,149),(359,172),(268,222),(237,229),(88,159)],
    "kitchen_day":[(12,166),(96,155),(118,130),(145,135),(148,165),(197,180),(294,169),(328,156),(343,177),(320,204),(300,231),(13,231)],
    "club_room":[(8,125),(39,123),(44,154),(69,190),(131,204),(178,215),(310,212),(335,183),(327,158),(353,143),(381,156),(371,193),(348,231),(8,231)],
    "mailbox_day":[(75,143),(99,119),(162,139),(203,143),(233,122),(256,126),(296,150),(325,122),(351,143),(331,169),(254,215),(214,196)],
    "bedroom_night":[(12,191),(45,166),(71,151),(101,177),(169,201),(219,189),(242,156),(273,154),(290,178),(308,146),(326,165),(321,191),(292,224),(252,231),(16,231)],
    "surplus_shop":[(11,169),(46,147),(78,154),(102,177),(169,201),(219,195),(247,169),(295,175),(304,200),(341,188),(371,206),(376,231),(11,231)],
    "yard_sale":[(10,184),(111,181),(143,153),(140,132),(159,117),(173,136),(171,158),(194,181),(234,181),(263,190),(314,176),(337,149),(360,166),(349,191),(281,228),(11,231)],
    "campus_lab":[(17,215),(91,204),(120,184),(145,151),(146,115),(173,104),(190,116),(186,145),(190,163),(180,186),(216,204),(276,197),(313,200),(323,230),(16,231)],
    "parts_market":[(10,186),(94,181),(121,158),(151,133),(192,126),(212,141),(192,161),(182,182),(228,206),(296,207),(326,187),(338,153),(365,156),(365,190),(322,230),(10,231)],
    "workbench":[(108,200),(131,180),(153,174),(173,191),(209,196),(226,177),(226,159),(252,156),(265,172),(254,190),(273,194),(304,175),(326,192),(309,224),(289,231),(109,231)],
    "desk_wall":[(128,200),(149,168),(166,149),(190,153),(200,171),(188,191),(218,203),(278,207),(309,175),(330,180),(343,206),(320,231),(134,231)],
    "bedroom_dawn":[(15,173),(64,154),(93,167),(125,184),(174,197),(211,180),(242,167),(280,164),(309,152),(326,175),(320,201),(265,231),(13,231)],
}
ACTORS = {
    "newsstand_dusk": ("今日杂志", "sal", (158,133), "报社老板", "看封面。一本杂志就敢教你造电脑，你说这生意能成吗？"),
    "club_room": ("和雷说话", "ray", (352,139), "雷", "图纸和空板有了。内存和 CPU 得咱们自己跑一趟。"),
    "campus_lab": ("磁带归档", "dana", (182,105), "黛娜", "待归档的磁带在柜旁。别弄混编号，电传机还等着你搬走。"),
    "surplus_shop": ("柜台上的芯片", "sal", (287,162), "报社老板", "你在找 8008？先核对芯片上的型号，别只看卖家开价。"),
}
EXTRA = {
    "club_room": [("无线电台", 332, 184, "radio", "收音机调到台站，指示灯亮起。", "关掉无线电，房间安静下来。")],
    "bedroom_night": [("床头灯", 102, 179, "lamp", "床头灯照亮了资料包。", "床头灯熄灭了。")],
    "workbench": [("台灯", 163, 198, "lamp", "台灯亮了，工作台上的焊点清楚多了。", "台灯熄灭了。")],
    "campus_lab": [("磁带机", 163, 145, "tape", "按下播放键，磁带卷盘开始转动。", "按下停止键，卷盘停住了。")],
}
ANCHORS = {
    "newsstand_dusk": {"今日杂志": (140,154)},
    "club_room": {"杂志架": (35,165), "和雷说话": (341,169), "出门到街角": (26,116)},
    "campus_lab": {"磁带归档": (165,129)},
}
DIALOG = {
    "n01a": ("邮购地址抄好了。", "去寄订单"),
    "n01b": ("要一起看看图纸吗？", "请教雷"),
}

def properties(parent, values):
    root = ET.SubElement(parent, "properties")
    for key, value in values.items():
        if value in ("", None):
            continue
        attributes = {"name": key, "value": str(value)}
        if isinstance(value, bool):
            attributes.update(type="bool", value=str(value).lower())
        elif isinstance(value, int):
            attributes["type"] = "int"
        ET.SubElement(root, "property", attributes)

def box_at(parent, i, kind, x, y, name=""):
    obj = ET.SubElement(parent, "object", id=str(i), name=name, type=kind, x=str(x), y=str(y))
    ET.SubElement(obj, "point")
    return obj

def set_shape(parent, i, kind, positions):
    x,y = positions[0]
    obj = ET.SubElement(parent,"object", id=str(i), type="walk", x=str(x), y=str(y))
    ET.SubElement(obj,kind,points=" ".join(f"{px-x},{py-y}" for px,py in positions))

def xml(path, element):
    ET.indent(element,space="  ")
    ET.ElementTree(element).write(path,encoding="utf-8",xml_declaration=True)

def initialize():
    (WORLD/"atlases").mkdir(parents=True,exist_ok=True)
    (WORLD/"characters").mkdir(exist_ok=True)
    for name in ("player","ray","dana","sal"):
        with Image.open(ASSETS/"MapActors"/(name+".png")) as sprite:
            sprite.save(WORLD/"characters"/(name+".png"))
    project = WORLD/"Mark8.tiled-project"
    project.write_text(json.dumps({"automappingRulesFile":"","commands":[],"compatibilityVersion":1100,
                                    "extensionsPath":"extensions","folders":["."],"properties":[],"propertyTypes":[]},indent=2)+"\n",encoding="utf8")
    for source in rooms:
        key = source["id"]
        path = WORLD/(key+".tmx")
        if path.exists():
            continue
        with Image.open(MAPS/(key+".png")) as atlas:
            atlas.save(WORLD/"atlases"/(key+".png"))
        ts = ET.Element("tileset",version="1.10",tiledversion="1.11.0",name=key, tilewidth="64",
                        tileheight="64",tilecount="96",columns="8")
        ET.SubElement(ts,"image",source=key+".png",width="512",height="768")
        xml(WORLD/"atlases"/(key+".tsx"),ts)
        map_el = ET.Element("map",version="1.10",tiledversion="1.11.0",orientation="orthogonal",renderorder="right-down",
                            width="8",height="4",tilewidth="64",tileheight="64",infinite="0",nextlayerid="7",nextobjectid="100")
        properties(map_el,{"title":source["title"],"outdoor":source["outdoor"]})
        ET.SubElement(map_el,"tileset",firstgid="1",source=f"atlases/{key}.tsx")
        for index,name in enumerate(("Ground","Furniture","Foreground")):
            layer=ET.SubElement(map_el,"layer",id=str(index+1),name=name,width="8",height="4")
            ET.SubElement(layer,"data",encoding="csv").text = "\n"+",\n".join(
                ",".join(str(1+index*32+y*8+x) for x in range(8)) for y in range(4))+"\n"
        collision = ET.SubElement(map_el,"objectgroup",id="4",name="Walkable",visible="0",color="#43a97d")
        set_shape(collision,1,"polygon",FLOORS[key])
        for i,line in enumerate(source["paths"],2):
            set_shape(collision,i,"polyline",line)
        interact = ET.SubElement(map_el,"objectgroup",id="5",name="Interactions",color="#ffe088")
        spawn=source["paths"][0][0]
        box_at(interact,20,"spawn",*spawn,"Player Entry")
        for i,point in enumerate(source["points"],21):
            label = point["label"]
            x,y = ANCHORS.get(key,{}).get(label,(point["x"],point["y"]))
            obj=box_at(interact,i,"door" if point.get("target") else "inspect",x,y,label)
            info={k:v for k,v in point.items() if k not in ("x","y","label")}
            actor = ACTORS.get(key)
            if actor and label == actor[0]:
                _,who,(ax,ay),name,dialogue=actor
                info.update(actor=who, actorX=ax, actorY=ay, speaker=name, note=dialogue)
                obj.set("type","talk")
            if point.get("activity") in DIALOG:
                info["followup"], info["confirm"]=DIALOG[point["activity"]]
            properties(obj,info)
        for i,(name,x,y,effect,on,off) in enumerate(EXTRA.get(key,[]),60):
            properties(box_at(interact,i,"switch",x,y,name),{"effect":effect,"note":on,"offNote":off})
        xml(path,map_el)

def props(element):
    return {p.get("name"): p.get("value") for p in element.findall("properties/property")}

def origin_and_points(element, shape):
    x,y = float(element.get("x",0)),float(element.get("y",0))
    return [(round(x+float(px)),round(y+float(py))) for px,py in
            (pair.split(",") for pair in shape.get("points").split())]

def compile_map(path):
    root = ET.parse(path).getroot()
    options=props(root)
    assert root.get("tilewidth") == root.get("tileheight") == "64",path
    tilesets=[]
    for reference in root.findall("tileset"):
        location = path.parent/reference.get("source")
        ts = ET.parse(location).getroot()
        tilesets.append((int(reference.get("firstgid")),int(ts.get("columns")),
                        Image.open(location.parent/ts.find("image").get("source")).convert("RGBA")))
    atlas=Image.new("RGBA",(512,768))
    for index,group in enumerate(("Ground","Furniture","Foreground")):
        layer=next(item for item in root.findall("layer") if item.get("name")==group)
        data=layer.find("data")
        assert data.get("encoding")=="csv", (path,group,"Set Tiled layer format to CSV")
        gids=[int(value.strip()) for value in data.text.split(",") if value.strip()]
        assert len(gids)==32
        for pos,gid in enumerate(gids):
            if gid==0: continue
            flags=gid & 0xE0000000
            gid &= 0x1FFFFFFF
            first,cols,image=max((ts for ts in tilesets if ts[0]<=gid),key=lambda ts: ts[0])
            x,y=(gid-first)%cols*64,(gid-first)//cols*64
            tile=image.crop((x,y,x+64,y+64))
            if flags & 0x20000000: tile=tile.transpose(Image.Transpose.TRANSPOSE)
            if flags & 0x80000000: tile=tile.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            if flags & 0x40000000: tile=tile.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
            atlas.paste(tile,(pos%8*64,index*256+pos//8*64))
    atlas.save(MAPS/(path.stem+".png"))

    mask=Image.new("L",(WIDTH,HEIGHT))
    draw=ImageDraw.Draw(mask)
    group=next(g for g in root.findall("objectgroup") if g.get("name")=="Walkable")
    blocked=[]
    for obj in group.findall("object"):
        polygon,polyline=obj.find("polygon"),obj.find("polyline")
        if polygon is not None:
            shape=origin_and_points(obj,polygon)
            if obj.get("type")=="block": blocked.append(shape)
            else: draw.polygon(shape,fill=255)
        elif polyline is not None:
            shape=origin_and_points(obj,polyline)
            draw.line(shape,fill=255,width=24,joint="curve")
            for x,y in shape: draw.ellipse((x-11,y-11,x+11,y+11),fill=255)
        elif obj.get("width") and obj.get("height"):
            x,y,w,h=(float(obj.get(k,0)) for k in ("x","y","width","height"))
            shape=[(x,y),(x+w,y),(x+w,y+h),(x,y+h)]
            if obj.get("type")=="block": blocked.append(shape)
            else: draw.polygon(shape,fill=255)
    for shape in blocked: draw.polygon(shape,fill=0)
    cells=["".join("1" if mask.getpixel((x,y)) else "0" for x in range(2,WIDTH,4))
           for y in range(2,HEIGHT,4)]
    group=next(g for g in root.findall("objectgroup") if g.get("name")=="Interactions")
    points=[]
    for obj in group.findall("object"):
        x,y=(round(float(obj.get(k,0))) for k in ("x","y"))
        if obj.get("type")=="spawn":
            spawn=(x//4,y//4)
            continue
        point=dict(label=obj.get("name"), kind=obj.get("type"),x=x,y=y,**props(obj))
        for name in ("actorX","actorY"):
            if name in point: point[name]=int(point[name])
        if "actorX" in point:
            center=(point["actorX"],point["actorY"])
            for row in range(max(0,(center[1]-5)//4),min(len(cells),(center[1]+5)//4+1)):
                line=list(cells[row])
                for col in range(max(0,(center[0]-6)//4),min(len(line),(center[0]+6)//4+1)):
                    line[col]="0"
                cells[row]="".join(line)
        points.append(point)
    reached={spawn}
    assert cells[spawn[1]][spawn[0]]=="1",path
    queue=deque(reached)
    while queue:
        x,y=queue.popleft()
        for candidate in ((x+1,y),(x-1,y),(x,y+1),(x,y-1)):
            col,row=candidate
            if 0<=row<len(cells) and 0<=col<len(cells[row]) and cells[row][col]=="1" and candidate not in reached:
                reached.add(candidate)
                queue.append(candidate)
    for point in points:
        assert any(abs(x*4+2-point["x"])+abs(y*4+2-point["y"])<=22 for x,y in reached),(path,point)
    return dict(id=path.stem,title=options["title"],outdoor=options.get("outdoor")=="true",
                walk=cells,spawnX=spawn[0],spawnY=spawn[1],points=points)

def build():
    maps=[compile_map(path) for path in sorted(WORLD.glob("*.tmx"))]
    graph={room["id"]:{p["target"] for p in room["points"] if p.get("target")} for room in maps}
    for room,targets in graph.items():
        assert all(room in graph[target] for target in targets),(room,targets)
    (MAPS/"maps.json").write_text(json.dumps({"maps":maps},ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    print(f"Exported {len(maps)} Tiled maps; {sum(len(r['points']) for r in maps)} reachable interactions.")

if __name__=="__main__":
    parser=argparse.ArgumentParser()
    parser.add_argument("--init",action="store_true")
    if parser.parse_args().init: initialize()
    build()
