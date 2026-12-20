"""从 research/facts.json 生成史实出处清单 out/sources.md。

用法::

    zcode-python -B -X utf8 tools/build_sources.py

按主题分组（Mark-8 硬件、8008 与电传、1974 年的爱好者），每条写出 id、状态、陈述、口径说明和出处
（标题、链接、原文摘句）。有争议的条目单独列在最后，标明不得进入台词、旁白和知识卡。
读不了 facts.json 就退出码 1。
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import ToolError, find_root, locate, out_path, read_json, rel  # noqa: E402

TOPIC_TITLES = {
    "mark8_hardware": "Mark-8 硬件",
    "cpu_8008_tty": "8008 与电传",
    "hobbyist_1974": "1974 年的爱好者",
}


def _one_line(text: object) -> str:
    return " ".join(str(text or "").split())


def _confirmed(fact: dict) -> str:
    """事实带 confirmedBy 字段，说明另有人独立打开出处核对过。"""
    return " · 独立复核" if fact.get("confirmedBy") else ""


def render(data: dict) -> str:
    facts = [f for f in data.get("facts") or [] if isinstance(f, dict)]
    verified = [f for f in facts if f.get("status") == "verified"]
    disputed = [f for f in facts if f.get("status") == "disputed"]
    lines = [
        "# 史实出处清单",
        "",
        "《Mark-8：从一本手册到 HELLO WORLD》的史实，按主题分组，每条附出处和原文摘句。",
        "",
        f"- 条目：{len(facts)} 条；已核实（verified）{len(verified)} 条；有争议（disputed）{len(disputed)} 条。",
        f"- 已核实：考据员附了出处和原文摘句。其中标了“独立复核”的 {sum(1 for f in verified if f.get('confirmedBy'))} 条，另有一个人打开出处核对过；"
        "没标的还没有经过独立复核。有争议的条目列在最后，不得进入台词、旁白和知识卡。",
        "- 生成自 `research/facts.json`（`tools/build_sources.py`）。",
        "",
    ]
    for topic, title in TOPIC_TITLES.items():
        group = [f for f in verified if f.get("topic") == topic]
        if not group:
            continue
        lines += [f"## {title}（{topic}）", ""]
        for fact in group:
            lines += [f"### {fact.get('id')} · 已核实{_confirmed(fact)}", "", f"**陈述**：{_one_line(fact.get('claim'))}", ""]
            if fact.get("confirmedBy"):
                lines += [f"**独立复核**：{_one_line(fact.get('confirmedBy'))}", ""]
            if fact.get("note"):
                lines += [f"**口径说明**：{_one_line(fact.get('note'))}", ""]
            lines += ["**出处**：", ""]
            for source in fact.get("sources") or []:
                if not isinstance(source, dict):
                    continue
                lines.append(f"- [{_one_line(source.get('title'))}]({source.get('url')})：「{_one_line(source.get('quote'))}」")
            lines.append("")
    others = [f for f in verified if f.get("topic") not in TOPIC_TITLES]
    if others:
        lines += ["## 其他主题", ""]
        for fact in others:
            lines += [f"### {fact.get('id')} · 已核实{_confirmed(fact)}（主题 {fact.get('topic')}）", "", f"**陈述**：{_one_line(fact.get('claim'))}", ""]
            for source in fact.get("sources") or []:
                if isinstance(source, dict):
                    lines.append(f"- [{_one_line(source.get('title'))}]({source.get('url')})：「{_one_line(source.get('quote'))}」")
            lines.append("")
    lines += ["## 有争议的条目（不得使用）", ""]
    if disputed:
        for fact in disputed:
            lines += [
                f"### {fact.get('id')} · 有争议",
                "",
                f"**陈述**：{_one_line(fact.get('claim'))}",
                "",
                f"**两种说法**：{_one_line(fact.get('note')) or '（没有写 note）'}",
                "",
            ]
            for source in fact.get("sources") or []:
                if isinstance(source, dict):
                    lines.append(f"- [{_one_line(source.get('title'))}]({source.get('url')})：「{_one_line(source.get('quote'))}」")
            lines.append("")
    else:
        lines += ["没有有争议的条目。", ""]
    return "\n".join(lines).rstrip() + "\n"


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="生成史实出处清单")
    parser.add_argument("--facts", default=None, help="facts.json 的路径，默认 research/facts.json")
    parser.add_argument("--out", default=None, help="输出路径，默认 out/sources.md")
    args = parser.parse_args(argv)
    root = find_root(args.facts, args.out)
    facts_path = locate(args.facts, root, "research/facts.json")
    target = out_path(args.out or "out/sources.md", root)
    try:
        data = read_json(facts_path, strict=True)
        if not isinstance(data, dict) or not isinstance(data.get("facts"), list):
            raise ToolError(f"{rel(facts_path, root)} 里没有 facts 数组")
        text = render(data)
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(text, encoding="utf-8")
    except (ToolError, OSError) as exc:
        print(f"问题：生成出处清单失败：{exc}")
        return 1
    verified = sum(1 for f in data["facts"] if isinstance(f, dict) and f.get("status") == "verified")
    print(f"结论：生成 {rel(target, root)}：{len(data['facts'])} 条史实，已核实 {verified} 条")
    return 0


if __name__ == "__main__":
    sys.exit(main())
