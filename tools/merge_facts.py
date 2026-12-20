"""合并考据员各自写出的事实文件，生成 research/facts.json 和给编剧读的 research/facts.md。

用法：zcode-python -B -X utf8 tools/merge_facts.py
输入：research/facts-*.json（每个都是 schema 第 3 节的格式）。输出：research/facts.json、research/facts.md。
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import find_root  # noqa: E402

TOPIC_NAMES = {"mark8_hardware": "Mark-8 硬件", "cpu_8008_tty": "8008 与电传", "hobbyist_1974": "1974 年的爱好者"}


def main() -> int:
    root = find_root(Path(__file__))
    research = root / "research"
    facts, seen = [], {}
    for path in sorted(research.glob("facts-*.json")):
        data = json.loads(path.read_text(encoding="utf-8"))
        for fact in data.get("facts", []):
            if fact["id"] in seen:
                old = seen[fact["id"]]
                merged_src = old.setdefault("sources", [])
                for src in fact.get("sources", []):
                    if src not in merged_src:
                        merged_src.append(src)
                if fact.get("status") == "disputed":
                    old["status"] = "disputed"
                continue
            seen[fact["id"]] = fact
            facts.append(fact)
    facts.sort(key=lambda f: int(re.sub(r"\D", "", f["id"]) or 0))  # 编号顺序，check_facts 要求这样
    (research / "facts.json").write_text(
        json.dumps({"schemaVersion": 1, "facts": facts}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    lines = ["# 事实库摘要（给编剧、审读员读；自动生成，不要手改）", "",
             "由 `zcode-python -B -X utf8 tools/merge_facts.py` 从 `research/facts-*.json` 合并。",
             "完整的出处链接和原文摘句在 `research/facts.json`。`[有争议]` 的条目不得进入台词、旁白和知识卡。", ""]
    current = None
    for fact in facts:
        topic = fact.get("topic")
        if topic != current:
            current = topic
            lines += ["", f"## {TOPIC_NAMES.get(topic, topic)}（{topic}）", ""]
        flag = "有争议" if fact.get("status") == "disputed" else "已核实"
        lines.append(f"- {fact['id']} [{flag}] {fact['claim']}")
        if fact.get("status") == "disputed" and fact.get("note"):
            lines.append(f"  - 说明：{fact['note']}")
    verified = sum(1 for f in facts if f.get("status") == "verified")
    disputed = [f["id"] for f in facts if f.get("status") == "disputed"]
    lines += ["", f"合计 {len(facts)} 条：已核实 {verified} 条，有争议 {len(disputed)} 条（{'、'.join(disputed) or '无'}）。", ""]
    (research / "facts.md").write_text("\n".join(lines), encoding="utf-8")
    print(f"research/facts.json：{len(facts)} 条，已核实 {verified}，有争议 {len(disputed)}")
    print("research/facts.md 已更新")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
