"""检查 story/story.json：docs/json-schemas.md 第 1 节的 12 条语义与不变量，外加跨文件引用。

用法::

    zcode-python -B -X utf8 tools/check_story.py [story/story.json]

同时读 style/style.json（版式、景别、角色、场景、道具、limits）、research/facts.json（知识卡引用的史实）、
program/program.json（code 节点的 programRef）；sfx/sfx.json 在的话也核对页面的 sfx。
逐条打印问题，每条写明页、格、节点、选项或知识卡的 id；有问题退出码 1。

12 条：
 1. id 唯一；所有引用都能解析。
 2. acts 恰好四项；startPage 在第一幕；每页恰好属于列出它的那一幕。
 3. 从 startPage 出发每页、每个节点都走得到；每页、每个节点都走得到结局；没有死路；
    除了"岔子页看完回到入口页"，没有环。
 4. 每个节点恰好有一个入口：恰好一页的 next 指向它。
 5. story 节点：至少两个选项，都没有 correct，各有 leadsTo。
 6. knowledge 节点：恰好一个正确选项且有 leadsTo；其余是 correct: false 且带 feedback（至少一页岔子页和一句解释）。
    岔子页是普通的页，按数组顺序用 next 串起来，最后一页的 next 指回节点的入口页。
 7. code 节点：没有 options，有 programRef 和 leadsTo；全剧恰好一个，在第四幕。
 8. 每页的格数等于版式的格数；格 id 是页 id 加字母序号；总格数 45 到 60，节点 8 到 10，每幕至少一个节点。
 9. 文字长度不超 style.json 的 limits；dialogue 必须有 who。
10. 标"史实"的卡片至少引用一条已核实的事实；facts 里不得出现 disputed 的条目。
11. 尾声变体的 mark 必须是某个选项设置过的标记。
12. next 为 "END" 的页只有结局页。
另外按 brief：页 id 是 p 加两位序号、全剧连续（岔子页可以再加字母）；四幕的 name 依次是起、承、转、合；
HELLO WORLD 只能大写、没有逗号和感叹号；选项最多 4 个（数字键 1 到 4）。
"""
from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import Report, ToolError, find_root, read_json, rel, style_catalog  # noqa: E402
from pixelkit import count_chars, wrap_text  # noqa: E402

PAGE_RE = re.compile(r"^p(\d{2})([a-z]{0,2})$")
NODE_RE = re.compile(r"^n\d{2}$")
CARD_RE = re.compile(r"^k\d{2}$")
MARK_RE = re.compile(r"^[a-z0-9_]+$")
HELLO_RE = re.compile(r"hello[\s,，!！]*world", re.IGNORECASE)
ACT_NAMES = ["起", "承", "转", "合"]
TEXT_KINDS = ("caption", "dialogue", "sfx")
KIND_LABEL = {"caption": "旁白", "dialogue": "对白", "sfx": "音效字"}
NODE_KINDS = ("story", "knowledge", "code")
TOTAL_PANELS = (45, 60)
TOTAL_NODES = (8, 10)
MAX_OPTIONS = 4
CARD_SHORT_CHARS = 40


def _is_str(value: object) -> bool:
    return isinstance(value, str) and value.strip() != ""


def _str_list(value: object) -> list[str] | None:
    """字符串数组才算合法（可以是空的）；不是数组或里面有非字符串就返回 None。"""
    if not isinstance(value, list) or not all(isinstance(v, str) for v in value):
        return None
    return list(value)


def _options(node: dict) -> list[dict]:
    options = node.get("options")
    return [o for o in options if isinstance(o, dict)] if isinstance(options, list) else []


def _feedback_pages(option: dict) -> list:
    feedback = option.get("feedback")
    if isinstance(feedback, dict) and isinstance(feedback.get("pages"), list):
        return list(feedback["pages"])
    return []


def _load_dialogue_font(style: dict, root: Path):
    """按 style.json 的 fonts.dialogue 取字体，量对白折行用。取不到返回 None。"""
    spec = style.get("fonts") if isinstance(style.get("fonts"), dict) else None
    spec = spec.get("dialogue") if isinstance(spec, dict) else None
    if not isinstance(spec, dict) or not isinstance(spec.get("size"), int):
        return None
    path = Path(str(spec.get("file", "")))
    if not path.is_absolute():
        path = root / path
    if not path.is_file():
        return None
    try:
        from PIL import ImageFont

        return ImageFont.truetype(str(path), int(spec["size"]), index=int(spec.get("index", 0) or 0))
    except (OSError, ValueError, TypeError):
        return None


def check(story_path: Path, style_path: Path, facts_path: Path, program_path: Path,
          sfx_path: Path | None) -> int:
    report = Report(rel(story_path))
    if not story_path.is_file():
        report.error(f"找不到 {story_path}")
        return report.finish()
    root = find_root(story_path)
    try:
        story = read_json(story_path, strict=True)
    except ToolError as exc:
        report.error(str(exc))
        return report.finish()
    if not isinstance(story, dict):
        report.error("顶层要是对象")
        return report.finish()

    def dict_of(container: object, key: str, label: str) -> dict[str, dict]:
        if not isinstance(container, dict):
            report.error(f"{key} 要是以{label} id 为键的对象")
            return {}
        out: dict[str, dict] = {}
        for name, value in container.items():
            if isinstance(value, dict):
                out[str(name)] = value
            else:
                report.error(f"{label} {name}：不是对象")
        return out

    pages = dict_of(story.get("pages"), "pages", "页")
    nodes = dict_of(story.get("nodes"), "nodes", "节点")
    cards = dict_of(story.get("cards"), "cards", "知识卡")
    acts: list[dict] = []
    raw_acts = story.get("acts")
    if not isinstance(raw_acts, list):
        report.error("acts 要是数组")
    else:
        for index, act in enumerate(raw_acts):
            if isinstance(act, dict):
                acts.append(act)
            else:
                report.error(f"acts 第 {index + 1} 项不是对象")

    def panel_ids(page_id: str) -> list[str]:
        panels = pages[page_id].get("panels")
        return [f"{page_id}{chr(ord('a') + i)}" for i in range(len(panels) if isinstance(panels, list) else 0)]

    def entries_of(node_id: str) -> list[str]:
        """next 指向这个节点的页。"""
        return [pid for pid, page in pages.items() if page.get("next") == node_id]

    # ---------- 旁证的文件 ----------
    style: dict | None = None
    catalog = {"layouts": {}, "shots": [], "characters": {}, "scenes": {}, "props": {}}
    limits: dict = {}
    if not style_path.is_file():
        report.error(f"读不了画风文件 {style_path}，没法核对版式、景别、角色、场景、道具和 limits")
    else:
        try:
            loaded = read_json(style_path, strict=True)
            if isinstance(loaded, dict):
                style = loaded
                catalog = style_catalog(loaded, root)
                limits = loaded.get("limits") if isinstance(loaded.get("limits"), dict) else {}
            else:
                report.error(f"{rel(style_path)} 的顶层要是对象")
        except ToolError as exc:
            report.error(f"读不了画风文件：{exc}")

    facts: dict[str, dict] = {}
    if not facts_path.is_file():
        report.error(f"读不了史实文件 {facts_path}，没法核对知识卡的 facts")
    else:
        try:
            loaded = read_json(facts_path)
            if isinstance(loaded, dict) and isinstance(loaded.get("facts"), list):
                facts = {str(f.get("id")): f for f in loaded["facts"] if isinstance(f, dict) and "id" in f}
            else:
                report.error(f"{rel(facts_path)} 里没有 facts 数组")
        except ToolError as exc:
            report.error(f"读不了史实文件：{exc}")

    programs: set[str] = set()
    if not program_path.is_file():
        report.error(f"读不了 {program_path}，没法核对 code 节点的 programRef")
    else:
        try:
            loaded = read_json(program_path)
            if isinstance(loaded, dict) and isinstance(loaded.get("programs"), list):
                programs = {str(p.get("id")) for p in loaded["programs"] if isinstance(p, dict) and "id" in p}
            else:
                report.error(f"{rel(program_path)} 里没有 programs 数组")
        except ToolError as exc:
            report.error(f"读不了终章程序文件：{exc}")

    sfx_ids: set[str] | None = None
    if sfx_path is not None and sfx_path.is_file():
        try:
            loaded = read_json(sfx_path)
            if isinstance(loaded, dict) and isinstance(loaded.get("sounds"), list):
                sfx_ids = {str(s.get("id")) for s in loaded["sounds"] if isinstance(s, dict) and "id" in s}
        except ToolError:
            sfx_ids = None
    if sfx_ids is None:
        report.note(f"{rel(sfx_path) if sfx_path else 'sfx/sfx.json'} 不在或读不了，页面的 sfx 没有核对")

    font = _load_dialogue_font(style, root) if style is not None else None
    if style is not None and font is None:
        report.note("style.json 的对话字体读不了，对白的行数没有按实际字宽核对")

    # ---------- 顶层 ----------
    version = story.get("schemaVersion")
    if version != 1 or isinstance(version, bool):
        report.error(f"schemaVersion 是 {version!r}，检查脚本只认识 1")
    for key in ("id", "title", "lang"):
        if not _is_str(story.get(key)):
            report.error(f"顶层缺 {key}，或者它不是非空字符串")

    # ---------- 幕 ----------
    act_ids: list[str] = []
    act_pages: dict[str, list[str]] = {}
    if len(acts) != 4:
        report.error(f"acts 有 {len(acts)} 项，要恰好四项")
    for index, act in enumerate(acts):
        act_id = act.get("id")
        where = f"第 {index + 1} 幕 {act_id!r}"
        if not isinstance(act_id, str):
            report.error(f"{where}：缺 id")
            continue
        act_ids.append(act_id)
        if act_id != f"act{index + 1}":
            report.error(f"{where}：id 按顺序应该是 {f'act{index + 1}'!r}")
        if index < 4 and act.get("name") != ACT_NAMES[index]:
            report.error(f"{where}：name 按顺序应该是 {ACT_NAMES[index]!r}，现在是 {act.get('name')!r}")
        listed = _str_list(act.get("pages"))
        if listed is None:
            report.error(f"{where}：pages 要是页 id 的数组")
            listed = []
        act_pages[act_id] = listed
        if not listed:
            report.error(f"{where}：pages 是空的")
        seen: set[str] = set()
        for page_id in listed:
            if page_id in seen:
                report.error(f"{where}：pages 里 {page_id} 列了两次")
            seen.add(page_id)
            if page_id not in pages:
                report.error(f"{where}：pages 里的 {page_id} 不是 story.json 里的页")
    listed_by: dict[str, list[str]] = {}
    for act_id, listed in act_pages.items():
        for page_id in listed:
            listed_by.setdefault(page_id, []).append(act_id)

    # ---------- 页与格 ----------
    page_ids = sorted(pages)
    for page_id in page_ids:
        if not PAGE_RE.match(page_id):
            report.error(f"页 {page_id}：id 要写成 p 加两位序号（岔子页可以再加最多两个小写字母，比如 p16x）")
    numbers = sorted({int(m.group(1)) for m in (PAGE_RE.match(pid) for pid in page_ids) if m})
    if numbers and numbers != list(range(1, max(numbers) + 1)):
        missing = [f"p{n:02d}" for n in range(1, max(numbers) + 1) if n not in numbers]
        report.error(f"页的编号不连续，全剧要连续编号，缺：{missing!r}")

    total_panels = 0
    marks: set[str] = set()
    feedback_pages: dict[str, list[str]] = {}  # 岔子页 → 进入它的"节点/选项"
    for page_id in page_ids:
        page = pages[page_id]
        where = f"页 {page_id}"
        if "id" in page:
            report.error(f"{where}：页是字典里的键，不要再写 id 字段")
        act = page.get("act")
        if act not in act_ids:
            report.error(f"{where}：act 是 {act!r}，不在 acts 里")
        elif listed_by.get(page_id) != [act]:
            where_listed = listed_by.get(page_id, [])
            if not where_listed:
                report.error(f"{where}：act 是 {act}，但没有任何一幕的 pages 列出它")
            else:
                report.error(f"{where}：act 是 {act}，却列在 {'、'.join(where_listed)} 的 pages 里")
        layout = page.get("layout")
        rect_count = None
        if style is not None:
            if layout not in catalog["layouts"]:
                report.error(f"{where}：layout 是 {layout!r}，style.json 里没有这种版式")
            else:
                rect_count = len(catalog["layouts"][layout])
        panels = page.get("panels")
        if not isinstance(panels, list) or not panels:
            report.error(f"{where}：panels 要是非空数组")
            panels = []
        total_panels += len(panels)
        if rect_count is not None and len(panels) != rect_count:
            report.error(f"{where}：版式 {layout!r} 有 {rect_count} 格，这一页写了 {len(panels)} 格")

        for index, panel in enumerate(panels):
            panel_id = f"{page_id}{chr(ord('a') + index)}"
            if not isinstance(panel, dict):
                report.error(f"{where} 第 {index + 1} 格不是对象")
                continue
            pwhere = f"{where} 格 {panel_id}"
            if panel.get("id") != panel_id:
                report.error(f"{pwhere}：id 写成了 {panel.get('id')!r}，应该是页 id 加字母序号 {panel_id!r}")
            if style is not None and panel.get("shot") not in catalog["shots"]:
                report.error(f"{pwhere}：shot 是 {panel.get('shot')!r}，只能是 style.json 的 shots：{catalog['shots']}")
            if style is not None and panel.get("scene") not in catalog["scenes"]:
                report.error(f"{pwhere}：scene 是 {panel.get('scene')!r}，style.json 里没有这个场景")
            if not _is_str(panel.get("picture")):
                report.error(f"{pwhere}：缺 picture（给画师的画面描述）")
            cast = panel.get("cast")
            if cast is None:
                cast = []
            if not isinstance(cast, list):
                report.error(f"{pwhere}：cast 要是数组")
                cast = []
            for member in cast:
                if not isinstance(member, dict):
                    report.error(f"{pwhere}：cast 里有一项不是对象")
                    continue
                who = member.get("who")
                entry = catalog["characters"].get(who) if isinstance(who, str) else None
                if style is not None and entry is None:
                    report.error(f"{pwhere}：who 是 {who!r}，style.json 里没有这个角色")
                    continue
                if entry is not None:
                    poses = [str(p) for p in entry.get("poses") or []]
                    faces = [str(f) for f in entry.get("faces") or []]
                    if member.get("pose") not in poses:
                        report.error(f"{pwhere}：角色 {who} 没有姿势 {member.get('pose')!r}，可用：{poses}")
                    if member.get("face") not in faces:
                        report.error(f"{pwhere}：角色 {who} 没有表情 {member.get('face')!r}，可用：{faces}")
            props = panel.get("props")
            if props is None:
                props = []
            if not isinstance(props, list) or not all(isinstance(p, str) for p in props):
                report.error(f"{pwhere}：props 要是道具 id 的数组")
                props = []
            for prop in props:
                if style is not None and prop not in catalog["props"]:
                    report.error(f"{pwhere}：道具 {prop!r} 不在 style.json 的 props 里")

            texts = panel.get("texts")
            if texts is None:
                texts = []
            if not isinstance(texts, list):
                report.error(f"{pwhere}：texts 要是数组")
                texts = []
            bubbles = 0
            for number, item in enumerate(texts):
                twhere = f"{pwhere} 第 {number + 1} 条文字"
                if not isinstance(item, dict):
                    report.error(f"{twhere}不是对象")
                    continue
                kind = item.get("kind")
                text = item.get("text")
                if kind in KIND_LABEL:
                    twhere = f"{pwhere} 的{KIND_LABEL[kind]}"
                if not _is_str(text):
                    report.error(f"{twhere}：text 是空的")
                    continue
                if kind not in TEXT_KINDS:
                    report.error(f"{twhere}「{text}」：kind 是 {kind!r}，只能是 caption、dialogue、sfx")
                    continue
                twhere = f"{twhere}「{text}」"
                if kind == "dialogue":
                    bubbles += 1
                    who = item.get("who")
                    if not isinstance(who, str) or not who:
                        report.error(f"{twhere}：对白必须有 who")
                    elif style is not None and who not in catalog["characters"]:
                        report.error(f"{twhere}：who 是 {who!r}，style.json 里没有这个角色")
                    total = limits.get("dialogueCharsPerBubble")
                    if isinstance(total, int) and count_chars(text) > total:
                        report.error(f"{twhere}：有 {count_chars(text)} 字，超过上限 {total} 字")
                    per_line = limits.get("bubbleCharsPerLine")
                    max_lines = limits.get("dialogueLines")
                    if isinstance(per_line, int) and isinstance(max_lines, int) and font is not None:
                        full = font.getlength("国") or 1
                        if "\n" in text:
                            lines = text.split("\n")
                            for line_number, line in enumerate(lines):
                                units = font.getlength(line) / full
                                if units > per_line + 1e-6:
                                    report.error(f"{twhere}：第 {line_number + 1} 行有 {units:.4g} 字宽，超过每行 {per_line} 字")
                            if len(lines) > max_lines:
                                report.error(f"{twhere}：写了 {len(lines)} 行，超过上限 {max_lines} 行")
                        else:
                            wrapped = wrap_text(text, font.getlength, per_line * full)
                            if len(wrapped) > max_lines:
                                report.error(f"{twhere}：自动折行后是 {len(wrapped)} 行（{' / '.join(wrapped)}），超过上限 {max_lines} 行")
                elif kind == "caption":
                    cap = limits.get("captionChars")
                    if isinstance(cap, int) and count_chars(text) > cap:
                        report.error(f"{twhere}：有 {count_chars(text)} 字，超过上限 {cap} 字")
                else:
                    cap = limits.get("sfxChars")
                    if isinstance(cap, int) and count_chars(text) > cap:
                        report.error(f"{twhere}：有 {count_chars(text)} 字，超过上限 {cap} 字")
                for hit in HELLO_RE.findall(text):
                    if hit != "HELLO WORLD":
                        report.error(f"{twhere}：{hit!r} 要写成大写的 HELLO WORLD，没有逗号和感叹号")
            per_panel = limits.get("bubblesPerPanel")
            if isinstance(per_panel, int) and bubbles > per_panel:
                report.error(f"{pwhere}：有 {bubbles} 个对白气泡，超过每格上限 {per_panel} 个")

        nxt = page.get("next")
        if not isinstance(nxt, str) or not nxt:
            report.error(f"{where}：缺 next（页 id、节点 id，或 \"END\"）")
        elif nxt not in pages and nxt not in nodes and nxt != "END":
            report.error(f"{where}：next 是 {nxt!r}，既不是页、节点，也不是 \"END\"")
        unlock = _str_list(page.get("unlockCards")) if "unlockCards" in page else []
        if unlock is None:
            report.error(f"{where}：unlockCards 要是知识卡 id 的数组")
            unlock = []
        for card_id in unlock:
            if card_id not in cards:
                report.error(f"{where}：unlockCards 里的 {card_id!r} 不是知识卡")
        if "sfx" in page:
            if not _is_str(page["sfx"]):
                report.error(f"{where}：sfx 要是 sfx.json 里的音效 id")
            elif sfx_ids is not None and page["sfx"] not in sfx_ids:
                report.error(f"{where}：sfx 是 {page['sfx']!r}，sfx/sfx.json 里没有这个音效")

    # ---------- 节点与选项 ----------
    code_nodes: list[str] = []
    nodes_per_act: dict[str, int] = {act_id: 0 for act_id in act_ids}
    for node_id in sorted(nodes):
        node = nodes[node_id]
        where = f"节点 {node_id}"
        if not NODE_RE.match(node_id):
            report.error(f"{where}：id 要写成 n 加两位序号")
        if node.get("id") != node_id:
            report.error(f"{where}：条目里的 id 写成了 {node.get('id')!r}，要和键一致")
        act = node.get("act")
        if act not in act_ids:
            report.error(f"{where}：act 是 {act!r}，不在 acts 里")
        else:
            nodes_per_act[act] += 1
        kind = node.get("kind")
        if kind not in NODE_KINDS:
            report.error(f"{where}：kind 是 {kind!r}，只能是 story、knowledge、code")
        if not _is_str(node.get("prompt")):
            report.error(f"{where}：缺 prompt")
        entries = entries_of(node_id)
        if len(entries) != 1:
            report.error(f"{where}：next 指向它的页有 {len(entries)} 个（{entries}），要恰好一个，那是它的入口页")
        if entries and act in act_ids and pages[entries[0]].get("act") != act:
            report.note(f"{where} 的 act 是 {act}，入口页 {entries[0]} 属于 {pages[entries[0]].get('act')}")

        raw_options = node.get("options")
        if kind == "code":
            code_nodes.append(node_id)
            if raw_options:
                report.error(f"{where}：code 节点不能有 options")
            ref = node.get("programRef")
            if not _is_str(ref):
                report.error(f"{where}：code 节点必须有 programRef")
            elif ref not in programs:
                report.error(f"{where}：programRef 是 {ref!r}，program/program.json 里没有这个程序")
            leads = node.get("leadsTo")
            if not _is_str(leads):
                report.error(f"{where}：code 节点必须有 leadsTo（通关后进入的页）")
            elif leads not in pages:
                report.error(f"{where}：leadsTo 是 {leads!r}，要是页 id")
        else:
            if "programRef" in node:
                report.error(f"{where}：只有 code 节点才有 programRef")
            if "leadsTo" in node:
                report.error(f"{where}：只有 code 节点才有节点自己的 leadsTo，别的节点的去向写在选项里")
            if kind == "knowledge" and "card" in node and node["card"] not in cards:
                report.error(f"{where}：card 是 {node.get('card')!r}，不是知识卡")

        if raw_options is not None and not isinstance(raw_options, list):
            report.error(f"{where}：options 要是数组")
            raw_options = None
        options = raw_options or []
        if len(options) > MAX_OPTIONS:
            report.error(f"{where}：有 {len(options)} 个选项，玩家用数字键 1 到 {MAX_OPTIONS} 选，最多 {MAX_OPTIONS} 个")
        flags: list[object] = []
        for index, option in enumerate(options):
            if not isinstance(option, dict):
                report.error(f"{where} 的第 {index + 1} 个选项不是对象")
                continue
            option_id = option.get("id")
            expected = f"{node_id}{chr(ord('a') + index)}"
            if option_id != expected:
                report.error(f"{where} 的第 {index + 1} 个选项：id 写成了 {option_id!r}，应该是节点 id 加字母序号 {expected!r}")
                owhere = f"{where} 的选项 {option_id!r}"
            else:
                owhere = f"选项 {option_id}"
            if not _is_str(option.get("label")):
                report.error(f"{owhere}：缺 label")
            flag = option.get("correct")
            flags.append(flag)
            leads = option.get("leadsTo")
            wrong_choice = kind == "knowledge" and flag is False
            if wrong_choice:
                if leads is not None:
                    report.error(f"{owhere}：答错的选项不写 leadsTo，看完岔子页会回到入口页重选")
            elif not _is_str(leads):
                report.error(f"{owhere}：缺 leadsTo")
            elif leads not in pages:
                report.error(f"{owhere}：leadsTo 是 {leads!r}，要是页 id")
            if "marks" in option:
                option_marks = option["marks"]
                if not isinstance(option_marks, list) or not all(isinstance(m, str) and MARK_RE.match(m) for m in option_marks):
                    report.error(f"{owhere}：marks 要是由小写字母、数字、下划线组成的标记数组")
                else:
                    marks.update(option_marks)
            feedback = option.get("feedback")
            if kind == "story":
                if "correct" in option:
                    report.error(f"{owhere}：story 节点的选项不能有 correct（剧情选项没有对错）")
                if feedback is not None:
                    report.error(f"{owhere}：story 节点的选项不能有 feedback（只有答错才有岔子页）")
            elif kind == "knowledge":
                if flag is True:
                    if feedback is not None:
                        report.error(f"{owhere}：正确选项不能有 feedback")
                elif flag is False:
                    if not isinstance(feedback, dict):
                        report.error(f"{owhere}：答错的选项要带 feedback（至少一页岔子页和一句解释）")
                    else:
                        fb_pages = _str_list(feedback.get("pages")) if "pages" in feedback else None
                        if not fb_pages:
                            report.error(f"{owhere}：feedback.pages 要是非空的页 id 数组")
                            fb_pages = []
                        for fb_page in fb_pages:
                            if fb_page not in pages:
                                report.error(f"{owhere}：feedback.pages 里的 {fb_page} 不是页")
                            else:
                                feedback_pages.setdefault(fb_page, []).append(f"选项 {option_id}")
                        if not _is_str(feedback.get("explain")):
                            report.error(f"{owhere}：feedback 缺 explain（一句解释为什么错）")
                else:
                    report.error(f"{owhere}：knowledge 节点的选项必须写 correct: true 或 false")
        if kind == "story" and len(options) < 2:
            report.error(f"{where}：story 节点至少要两个选项，现在是 {len(options)} 个")
        if kind == "knowledge":
            rights = flags.count(True)
            if rights != 1:
                report.error(f"{where}：恰好要有一个 correct: true 的选项，现在是 {rights} 个")
            if flags.count(False) < 1:
                report.error(f"{where}：至少要有一个 correct: false 的选项（答错的岔子）")

    if not TOTAL_NODES[0] <= len(nodes) <= TOTAL_NODES[1]:
        report.error(f"节点有 {len(nodes)} 个，要在 {TOTAL_NODES[0]} 到 {TOTAL_NODES[1]} 个之间")
    for act_id in act_ids:
        if nodes_per_act.get(act_id, 0) < 1:
            report.error(f"{act_id} 没有互动节点，每幕至少一个")
    if len(code_nodes) != 1:
        report.error(f"code 节点有 {len(code_nodes)} 个（{code_nodes}），全剧恰好要一个")
    if len(act_ids) == 4:
        for node_id in code_nodes:
            if nodes[node_id].get("act") != act_ids[3]:
                report.error(f"节点 {node_id}：code 节点要在第四幕 {act_ids[3]}，现在写的是 {nodes[node_id].get('act')!r}")
    if not TOTAL_PANELS[0] <= total_panels <= TOTAL_PANELS[1]:
        report.error(f"总格数是 {total_panels}，要在 {TOTAL_PANELS[0]} 到 {TOTAL_PANELS[1]} 之间")

    # ---------- 知识卡 ----------
    for card_id in sorted(cards):
        card = cards[card_id]
        where = f"知识卡 {card_id}"
        if not CARD_RE.match(card_id):
            report.error(f"{where}：id 要写成 k 加两位序号")
        if "id" in card:
            report.error(f"{where}：知识卡是字典里的键，不要再写 id 字段")
        if not _is_str(card.get("title")):
            report.error(f"{where}：缺 title")
        short = card.get("short")
        if not _is_str(short):
            report.error(f"{where}：缺 short（一句话版）")
        elif count_chars(short) > CARD_SHORT_CHARS:
            report.error(f"{where}：short 有 {count_chars(short)} 字，不超过 {CARD_SHORT_CHARS} 字")
        long = card.get("long")
        if not isinstance(long, list) or not long or not all(_is_str(p) for p in long):
            report.error(f"{where}：long 要是非空的字符串数组（深入版一段一条）")
        tag = card.get("tag")
        if tag not in ("史实", "演绎"):
            report.error(f"{where}：tag 是 {tag!r}，只能是 史实 或 演绎")
        refs = _str_list(card.get("facts")) if card.get("facts") is not None else []
        if refs is None:
            report.error(f"{where}：facts 要是史实 id 的数组")
            refs = []
        verified = 0
        for fact_id in refs:
            fact = facts.get(fact_id)
            if fact is None:
                report.error(f"{where}：facts 里的 {fact_id!r} 不在 research/facts.json 里")
                continue
            status = fact.get("status")
            if status == "disputed":
                report.error(f"{where}：引用了有争议的史实 {fact_id}（disputed），不得进入知识卡")
            elif status == "verified":
                verified += 1
            else:
                report.error(f"{where}：引用的史实 {fact_id} 状态是 {status!r}，既不是 verified 也不是 disputed")
        if tag == "史实" and verified < 1:
            report.error(f"{where}：标\"史实\"的卡片至少要引用一条 status 为 verified 的事实")

    # ---------- 结局与尾声 ----------
    ending = story.get("ending")
    ending_page = None
    variants: list = []
    if not isinstance(ending, dict):
        report.error("缺 ending，或者 ending 不是对象")
    else:
        ending_page = ending.get("page")
        if ending_page not in pages:
            report.error(f"结局页 {ending_page!r} 不是页")
            ending_page = None
        elif pages[ending_page].get("next") != "END":
            report.error(f"结局页 {ending_page}：next 必须是 \"END\"，现在是 {pages[ending_page].get('next')!r}")
        epilogue = ending.get("epilogue")
        if not isinstance(epilogue, dict):
            report.error("ending 里缺 epilogue，或者它不是对象")
        else:
            if not _is_str(epilogue.get("default")):
                report.error("尾声 epilogue 缺 default（默认尾声）")
            variants = epilogue.get("variants")
            if variants is None:
                variants = []
            if not isinstance(variants, list):
                report.error("epilogue.variants 要是数组")
                variants = []
            seen_marks: set[str] = set()
            for index, variant in enumerate(variants):
                vwhere = f"尾声第 {index + 1} 个变体"
                if not isinstance(variant, dict):
                    report.error(f"{vwhere}不是对象")
                    continue
                mark = variant.get("mark")
                if not isinstance(mark, str) or not MARK_RE.match(mark):
                    report.error(f"{vwhere}：mark 只能由小写字母、数字、下划线组成，现在是 {mark!r}")
                else:
                    if mark not in marks:
                        report.error(f"{vwhere}：mark {mark!r} 没有任何选项设置过它")
                    if mark in seen_marks:
                        report.error(f"{vwhere}：mark {mark!r} 和前面的变体重复")
                    seen_marks.add(mark)
                if not _is_str(variant.get("text")):
                    report.error(f"{vwhere}：缺 text")
    for page_id, page in pages.items():
        if page.get("next") == "END" and page_id != ending_page:
            report.error(f"页 {page_id}：next 是 \"END\"，但只有结局页 {ending_page!r} 才能是 \"END\"")

    # ---------- 起点 ----------
    start = story.get("startPage")
    if start not in pages:
        report.error(f"startPage 是 {start!r}，不是页")
        start = None
    elif act_ids and start not in act_pages.get(act_ids[0], []):
        report.error(f"startPage 是 {start}，它要属于第一幕 {act_ids[0]}")

    # ---------- 图：边 ----------
    edges: dict[str, list[str]] = {}
    returning: set[tuple[str, str]] = set()  # 岔子页回到入口页的边，查环时不算

    def add_edge(src: str, dst: str) -> None:
        edges.setdefault(src, []).append(dst)

    for page_id, page in pages.items():
        nxt = page.get("next")
        if isinstance(nxt, str) and (nxt in pages or nxt in nodes):
            add_edge(page_id, nxt)
    for node_id, node in nodes.items():
        for option in _options(node):
            if node.get("kind") == "code":
                continue
            leads = option.get("leadsTo")
            if isinstance(leads, str) and leads in pages:
                add_edge(node_id, leads)
            chain = _feedback_pages(option)
            if chain and isinstance(chain[0], str) and chain[0] in pages:
                add_edge(node_id, chain[0])
        if node.get("kind") == "code":
            leads = node.get("leadsTo")
            if isinstance(leads, str) and leads in pages:
                add_edge(node_id, leads)

    # 岔子页的接法：数组里的页用 next 串起来，最后一页回到入口页
    previous_of: dict[str, str] = {}
    for node_id, node in nodes.items():
        entries = entries_of(node_id)
        for option in _options(node):
            chain = [p for p in _feedback_pages(option) if p in pages]
            if len(chain) != len(_feedback_pages(option)):
                continue
            for earlier, later in zip(chain, chain[1:]):
                if pages[earlier].get("next") != later:
                    report.error(
                        f"岔子页 {earlier}：按数组顺序看完要去 {later}，它的 next 要写成 {later!r}，"
                        f"现在是 {pages[earlier].get('next')!r}")
                add_edge(earlier, later)
                previous_of[later] = earlier
            if chain and len(entries) == 1:
                last = chain[-1]
                if pages[last].get("next") != entries[0]:
                    report.error(
                        f"岔子页 {last}：看完要回到节点 {node_id} 的入口页 {entries[0]}，它的 next 要写成 {entries[0]!r}，"
                        f"现在是 {pages[last].get('next')!r}")
                add_edge(last, entries[0])
                returning.add((last, entries[0]))
    # 岔子页只能因为答错进入
    for fb_page, sources in feedback_pages.items():
        for node_id, node in nodes.items():
            for option in _options(node):
                if node.get("kind") == "code":
                    continue
                if option.get("leadsTo") == fb_page:
                    report.error(f"岔子页 {fb_page} 只能因为答错进入，但 {sources[0] if sources else '某处'} 之外，选项 {option.get('id')} 的 leadsTo 也指向它")
        for page_id, page in pages.items():
            if page.get("next") == fb_page and previous_of.get(fb_page) != page_id:
                report.error(f"岔子页 {fb_page} 只能因为答错进入，但页 {page_id} 的 next 也指向它")

    # ---------- 图：可达、能到结局、没有环 ----------
    if start is not None:
        reachable: set[str] = set()
        stack = [start]
        while stack:
            current = stack.pop()
            if current in reachable:
                continue
            reachable.add(current)
            stack.extend(edges.get(current, []))
        for target in sorted(set(pages) - reachable):
            report.error(f"页 {target}：从 startPage 走不到这一页")
        for target in sorted(set(nodes) - reachable):
            report.error(f"节点 {target}：从 startPage 走不到这个节点")

        if ending_page is not None:
            reverse: dict[str, list[str]] = {}
            for src, targets in edges.items():
                for dst in targets:
                    reverse.setdefault(dst, []).append(src)
            can_end: set[str] = set()
            stack = [ending_page]
            while stack:
                current = stack.pop()
                if current in can_end:
                    continue
                can_end.add(current)
                stack.extend(reverse.get(current, []))
            for target in sorted(set(pages) - can_end):
                report.error(f"页 {target}：从这一页走不到结局页 {ending_page}")
            for target in sorted(set(nodes) - can_end):
                report.error(f"节点 {target}：从这个节点走不到结局页 {ending_page}")

        WHITE, GREY, BLACK = 0, 1, 2
        color = {vertex: WHITE for vertex in list(pages) + list(nodes)}
        cycle: list[str] | None = None
        for origin in list(pages) + list(nodes):
            if color[origin] != WHITE:
                continue
            stack = [(origin, iter(edges.get(origin, [])))]
            color[origin] = GREY
            path = [origin]
            while stack and cycle is None:
                vertex, iterator = stack[-1]
                for nxt in iterator:
                    if (vertex, nxt) in returning:
                        continue
                    if color[nxt] == GREY:
                        cycle = path[path.index(nxt):] + [nxt]
                        break
                    if color[nxt] == WHITE:
                        color[nxt] = GREY
                        path.append(nxt)
                        stack.append((nxt, iter(edges.get(nxt, []))))
                        break
                else:
                    color[vertex] = BLACK
                    stack.pop()
                    path.pop()
            if cycle is not None:
                report.error("有环：" + " → ".join(cycle) + "（岔子页看完回到入口页不算环）")
                break

    # ---------- 提示（不算问题） ----------
    unlocked: set[str] = set()
    for page in pages.values():
        for card_id in page.get("unlockCards") or []:
            if isinstance(card_id, str):
                unlocked.add(card_id)
    for node in nodes.values():
        if isinstance(node.get("card"), str):
            unlocked.add(node["card"])
    for card_id in sorted(set(cards) - unlocked):
        report.note(f"知识卡 {card_id} 没有任何页面或节点会解锁它")
    used_marks = {v.get("mark") for v in variants if isinstance(v, dict)}
    unused = sorted(marks - used_marks)
    if unused:
        report.note("这些标记没有任何尾声变体用到：" + "、".join(unused))

    # ---------- id 唯一 ----------
    owners: dict[str, list[str]] = {}
    for act_id in act_ids:
        owners.setdefault(act_id, []).append("幕")
    for page_id in pages:
        owners.setdefault(page_id, []).append("页")
        for panel_id in panel_ids(page_id):
            owners.setdefault(panel_id, []).append("格")
    for node_id, node in nodes.items():
        owners.setdefault(node_id, []).append("节点")
        for option in _options(node):
            if isinstance(option.get("id"), str):
                owners.setdefault(option["id"], []).append("选项")
    for card_id in cards:
        owners.setdefault(card_id, []).append("知识卡")
    for key, kinds in sorted(owners.items()):
        if len(kinds) > 1:
            report.error(f"id {key} 重复：既是{'，又是'.join(kinds)}")

    return report.finish(f"{len(pages)} 页，{total_panels} 格，{len(nodes)} 个节点，{len(cards)} 张知识卡")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="检查 story/story.json")
    parser.add_argument("story", nargs="?", default="story/story.json", help="story.json 的路径，默认 story/story.json")
    parser.add_argument("--style", default=None, help="style.json 的路径")
    parser.add_argument("--facts", default=None, help="facts.json 的路径")
    parser.add_argument("--program", default=None, help="program.json 的路径")
    parser.add_argument("--sfx", default=None, help="sfx.json 的路径；写 none 就不核对")
    parser.add_argument("--root", default=None, help="工程根目录，默认自动推断")
    args = parser.parse_args(argv)
    root = Path(args.root).resolve() if args.root else find_root(args.story)
    story_path = Path(args.story)
    if not story_path.is_absolute():
        candidate = Path.cwd() / story_path
        story_path = candidate if candidate.exists() else root / story_path
    style_path = Path(args.style) if args.style else root / "style" / "style.json"
    facts_path = Path(args.facts) if args.facts else root / "research" / "facts.json"
    program_path = Path(args.program) if args.program else root / "program" / "program.json"
    sfx_path = None if args.sfx == "none" else (Path(args.sfx) if args.sfx else root / "sfx" / "sfx.json")
    return check(story_path, style_path, facts_path, program_path, sfx_path)


if __name__ == "__main__":
    sys.exit(main())
