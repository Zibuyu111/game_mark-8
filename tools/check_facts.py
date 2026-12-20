"""检查 research/facts.json，按 docs/json-schemas.md 第 3 节。

用法::

    zcode-python -B -X utf8 tools/check_facts.py [research/facts.json]

逐条打印问题，有问题退出码 1。检查的内容：
- schemaVersion 是 1；facts 是非空数组。
- 每条：id 是 F-加三位序号且不重复，数组顺序就是编号顺序；claim 非空；
  topic 是 mark8_hardware、cpu_8008_tty、hobbyist_1974 之一；status 是 verified 或 disputed。
- verified 的条目至少有一条出处，每条出处有 title、以 http 开头的 url、quote。
- disputed 的条目要有 note，写清两种说法和出处。
"""
from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import Report, ToolError, find_root, locate, read_json, rel  # noqa: E402

TOPICS = ("mark8_hardware", "cpu_8008_tty", "hobbyist_1974")
STATUSES = ("verified", "disputed")
ID_RE = re.compile(r"^F-(\d{3})$")


def check(path: Path) -> int:
    report = Report(rel(path))
    if not path.is_file():
        report.error(f"找不到 {path}")
        return report.finish()
    try:
        data = read_json(path, strict=True)
    except ToolError as exc:
        report.error(str(exc))
        return report.finish()
    if not isinstance(data, dict):
        report.error("顶层要是对象")
        return report.finish()
    version = data.get("schemaVersion")
    if version != 1 or isinstance(version, bool):
        report.error(f"schemaVersion 是 {version!r}，检查脚本只认识 1")
    facts = data.get("facts")
    if not isinstance(facts, list) or not facts:
        report.error("facts 要是非空数组")
        return report.finish()

    seen: set[str] = set()
    last_number = 0
    verified = disputed = 0
    for position, fact in enumerate(facts):
        if not isinstance(fact, dict):
            report.error(f"facts 第 {position + 1} 项不是对象")
            continue
        fact_id = fact.get("id")
        label = f"史实 {fact_id!r}" if isinstance(fact_id, str) else f"facts 第 {position + 1} 项"
        match = ID_RE.match(fact_id) if isinstance(fact_id, str) else None
        if not match:
            report.error(f"{label}：id 要写成 F- 加三位序号（比如 F-012），现在是 {fact_id!r}")
        else:
            if fact_id in seen:
                report.error(f"{label}：id 重复")
            seen.add(fact_id)
            number = int(match.group(1))
            if number < last_number:
                report.error(f"{label}：facts 的顺序要是编号顺序，它排在了 F-{last_number:03d} 后面")
            last_number = max(last_number, number)

        claim = fact.get("claim")
        if not isinstance(claim, str) or not claim.strip():
            report.error(f"{label}：缺 claim（一句话陈述）")
        topic = fact.get("topic")
        if topic not in TOPICS:
            report.error(f"{label}：topic 是 {topic!r}，只能是 {'、'.join(TOPICS)}")
        status = fact.get("status")
        if status not in STATUSES:
            report.error(f"{label}：status 是 {status!r}，只能是 verified 或 disputed")
        note = fact.get("note")
        if note is not None and not isinstance(note, str):
            report.error(f"{label}：note 要是字符串")

        sources = fact.get("sources")
        if sources is None:
            sources = []
        if not isinstance(sources, list):
            report.error(f"{label}：sources 要是数组")
            sources = []
        for number, source in enumerate(sources):
            if not isinstance(source, dict):
                report.error(f"{label} 的第 {number + 1} 条出处不是对象")
                continue
            where = f"{label} 的第 {number + 1} 条出处"
            title = source.get("title")
            if not isinstance(title, str) or not title.strip():
                report.error(f"{where}：缺 title")
            url = source.get("url")
            if not isinstance(url, str) or not re.match(r"^https?://\S+$", url):
                report.error(f"{where}：url 要是以 http:// 或 https:// 开头的完整链接，现在是 {url!r}")
            quote = source.get("quote")
            if not isinstance(quote, str) or not quote.strip():
                report.error(f"{where}：缺 quote（原文摘句）")

        if status == "verified":
            verified += 1
            if not sources:
                report.error(f"{label}：verified 的条目至少要有一条出处")
        elif status == "disputed":
            disputed += 1
            if not isinstance(note, str) or not note.strip():
                report.error(f"{label}：disputed 的条目要在 note 里写清两种说法和出处")
    return report.finish(f"共 {len(facts)} 条，verified {verified} 条，disputed {disputed} 条")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="检查 research/facts.json")
    parser.add_argument("facts", nargs="?", default="research/facts.json", help="facts.json 的路径，默认 research/facts.json")
    args = parser.parse_args(argv)
    return check(locate(args.facts, find_root(args.facts), "research/facts.json"))


if __name__ == "__main__":
    sys.exit(main())
