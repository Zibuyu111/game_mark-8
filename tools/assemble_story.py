"""把 story/parts/ 下的片段合成 story/story.json。

用法：zcode-python -B -X utf8 tools/assemble_story.py
片段里带 acts、nodes、cards、ending、pages 这些顶层键的，是全剧的部分；其余文件是 {"页 id": 页}。
键为页 id 的对象并进 pages，按 id 排序（岔子页排在他那个编号的后面）。
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import find_root, rel  # noqa: E402


def sort_key(page_id: str) -> tuple:
    return (int("".join(ch for ch in page_id[1:] if ch.isdigit()) or 0), page_id)


def main() -> int:
    root = find_root(Path(__file__))
    parts_dir = root / "story" / "parts"
    story: dict = {
        "schemaVersion": 1,
        "id": "mark8-hello-world",
        "title": "从一本手册到 HELLO WORLD",
        "lang": "zh-CN",
        "startPage": "p01",
        "acts": [], "pages": {}, "nodes": {}, "cards": {}, "ending": {},
    }
    for path in sorted(parts_dir.glob("*.json")):
        data = json.loads(path.read_text(encoding="utf-8"))
        if not any(key in data for key in ("pages", "nodes", "cards", "ending", "acts")):
            data = {"pages": data}                  # 整个文件就是 {"页 id": 页}
        for key, value in data.items():
            if key in ("pages", "nodes", "cards") and isinstance(value, dict):
                story[key].update(value)
            elif isinstance(value, dict):
                story[key].update(value)
            else:
                story[key] = value
    story["pages"] = dict(sorted(story["pages"].items(), key=lambda kv: sort_key(kv[0])))
    story["nodes"] = dict(sorted(story["nodes"].items()))
    story["cards"] = dict(sorted(story["cards"].items()))
    target = root / "story" / "story.json"
    target.write_text(json.dumps(story, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    panels = sum(len(p.get("panels") or []) for p in story["pages"].values())
    print(f"{rel(target)}：{len(story['acts'])} 幕，{len(story['pages'])} 页，{panels} 格，{len(story['nodes'])} 个节点，{len(story['cards'])} 张知识卡")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
