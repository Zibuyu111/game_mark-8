"""Export the three artwork planes, image-space hotspots and travel links for Unity."""
import json
from pathlib import Path
from xml.etree import ElementTree as ET

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
WORLD = ROOT / "world/tiled"
ASSETS = ROOT / "Unity/Assets/Resources"
MAPS = ASSETS / "StoryMaps"
WIDTH, HEIGHT = 504, 232


def props(element):
    return {p.get("name"): p.get("value") for p in element.findall("properties/property")}


def read_objects(path, root):
    points = []
    for layer in ("Interactions", "Exits"):
        for obj in root.findall(f'objectgroup[@name="{layer}"]/object'):
            label = obj.get("name")
            kind = obj.get("type", obj.get("class"))
            data = dict(label=label, kind=kind, **props(obj))
            assert kind in ("door", "talk", "inspect", "switch"), (path, label)
            assert label and all(p["label"] != label for p in points), (path, label)
            if layer == "Exits":
                assert kind == "door", (path,label)
            else:
                assert float(obj.get("rotation", 0)) == 0 and obj.find("polygon") is None, (path,label)
                x,y,w,h = (round(float(obj.get(k,0))) for k in ("x","y","width","height"))
                assert w > 0 and h > 0 and 0 <= x <= WIDTH-w and 0 <= y <= HEIGHT-h, (path,label)
                for p in points:
                    assert x+w <= p['x'] or p['x']+p['w'] <= x or y+h <= p['y'] or p['y']+p['h'] <= y, (path,label,p['label'])
                data.update(x=x,y=y,w=w,h=h)
            if kind == "door":
                assert data.get("target"), (path,label)
            else:
                assert data.get("note"), (path,label)
            if kind == "talk":
                assert data.get("speaker") and (ASSETS/"StoryActors"/data["actor"]/"0.png").exists(), (path,label)
            if kind == "switch":
                assert data.get("effect") and data.get("offNote"), (path,label)
                data["fx"],data["fy"] = int(data["fx"]),int(data["fy"])
                assert x <= data["fx"] < x+w and y <= data["fy"] < y+h, (path,label)
            if "prop" in data:
                assert (ASSETS/"StoryProps"/(data["prop"]+".png")).exists(), (path,label)
            points.append(data)
    return points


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

    return dict(id=path.stem, title=options["title"], points=read_objects(path,root))


def build():
    maps=[compile_map(path) for path in sorted(WORLD.glob("*.tmx"))]
    graph={room["id"]:{p["target"] for p in room["points"] if p.get("target")} for room in maps}
    for room,targets in graph.items():
        assert all(room in graph[target] for target in targets),(room,targets)
    seen=set()
    queue=["newsstand_dusk"]
    while queue:
        room=queue.pop()
        seen.add(room)
        queue.extend(graph[room]-seen)
    assert seen == set(graph), set(graph)-seen
    activities = {(r["id"],p["activity"]) for r in maps for p in r["points"] if "activity" in p}
    required = {("club_room","n01a"), ("club_room","n01b"), ("surplus_shop","n03"),
                ("parts_market","n05"), ("workbench","n06"), ("desk_wall","n07"),
                ("desk_wall","n08"), ("workbench","assembly")}
    assert required <= activities, required-activities
    (MAPS/"maps.json").write_text(json.dumps({"maps":maps},ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    print(f"Exported {len(maps)} scenes, {sum('w' in p for r in maps for p in r['points'])} hotspots, {sum(map(len,graph.values()))} exits.")


if __name__=="__main__":
    build()
