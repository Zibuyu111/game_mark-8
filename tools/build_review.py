"""生成自包含的 HTML 审稿页（图片内嵌，单个文件就能打开）。

用法::

    zcode-python -B -X utf8 tools/build_review.py script     # review/01-script.html  剧本
    zcode-python -B -X utf8 tools/build_review.py act 2      # review/03-act2.html    第二幕（承）
    zcode-python -B -X utf8 tools/build_review.py final --results review/acceptance.json

- script：四幕梗概、逐页的分镜与台词、节点与选项、知识卡、史实标注、结局与尾声。
- act N：本幕每一页的图，图下面是这一页的台词和节点。页图还没画出来的，放一块占位。
- final：怎么打开和游玩、操作说明、验收结果（通过 --results 提供）。
读 story/story.json、style/style.json、research/facts.json、program/program.json；
生成成功后把路径打印在最后一行。读不了必需的文件就退出码 1。
"""
from __future__ import annotations

import argparse
import base64
import datetime
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import ToolError, find_root, out_path, read_json, rel, style_catalog  # noqa: E402

ACT_LABELS = ["起", "承", "转", "合"]
REVIEW_FILES = ["01-script.html", "02-act1.html", "03-act2.html", "04-act3.html", "05-act4.html", "06-final.html"]
REVIEW_TITLES = ["剧本", "第一幕·起", "第二幕·承", "第三幕·转", "第四幕·合", "验收说明"]

CSS = """
:root{--paper:#f2e6c9;--cream:#faf3e0;--sand:#d9be8c;--brown:#5b3220;--ink:#2a1a12;--orange:#d96c2a;
--green:#2f5d3a;--red:#c8322b;--gold:#e0a83c;--gray:#6b6259}
*{box-sizing:border-box}
body{margin:0;background:var(--paper);color:var(--ink);font:15px/1.7 "Microsoft YaHei","PingFang SC","SimSun",system-ui,sans-serif}
header{background:var(--brown);color:var(--cream);padding:22px 36px 18px}
header h1{margin:0 0 6px;font-size:26px;letter-spacing:1px}
header .sub{opacity:.9}
nav{background:var(--sand);padding:8px 36px;font-size:14px}
nav a{color:var(--brown);margin-right:18px;text-decoration:none;border-bottom:1px dotted var(--brown)}
nav a.here{font-weight:700;border-bottom:none}
main{max-width:1180px;margin:0 auto;padding:24px 28px 60px}
h2{font-size:20px;margin:40px 0 14px;padding-left:10px;border-left:5px solid var(--orange)}
h3{font-size:17px;margin:22px 0 10px}
.card{background:var(--cream);border:1px solid var(--sand);border-radius:6px;padding:14px 18px;margin:12px 0}
.act{border-left:6px solid var(--orange)}
.page{display:grid;grid-template-columns:230px 1fr;gap:18px;align-items:start}
.page.nopic{grid-template-columns:1fr}
.page img{width:230px;image-rendering:pixelated;border:2px solid var(--brown);background:#fff}
.thumb{width:120px;image-rendering:pixelated;border:2px solid var(--brown);vertical-align:top}
.missing{width:230px;height:307px;display:flex;align-items:center;justify-content:center;text-align:center;
background:repeating-linear-gradient(45deg,var(--paper),var(--paper) 8px,var(--sand) 8px,var(--sand) 16px);
border:2px dashed var(--brown);color:var(--brown);font-weight:700;padding:10px}
.pid{font-weight:700;font-size:17px;margin-right:8px}
.badge{display:inline-block;padding:0 8px;border-radius:10px;font-size:12px;font-weight:700;color:#fff;vertical-align:2px;margin-right:6px}
.b-feedback{background:var(--red)}.b-end{background:var(--brown)}.b-start{background:var(--green)}
.b-story{background:var(--green)}.b-knowledge{background:var(--orange)}.b-code{background:var(--brown)}
.b-史实{background:var(--green)}.b-演绎{background:var(--gray)}
.b-verified{background:var(--green)}.b-disputed{background:var(--red)}
.meta{color:var(--gray);font-size:13px}
.panels{display:grid;grid-template-columns:repeat(auto-fit,minmax(300px,1fr));gap:12px}
.panel{border:1px solid var(--sand);border-radius:5px;padding:10px 12px;background:#fff8ea}
.panel .ph{font-weight:700}
.picture{color:var(--brown);margin:4px 0}
.t{margin:4px 0;padding:4px 10px;border-radius:12px;display:inline-block}
.t.caption{background:var(--paper);border:1px solid var(--sand);border-radius:4px}
.t.dialogue{background:#fff;border:1px solid var(--brown)}
.t.dialogue .who{color:var(--orange);margin-right:4px}
.t.sfx{background:var(--ink);color:var(--gold);font-weight:700;letter-spacing:2px}
table{border-collapse:collapse;width:100%;background:var(--cream);font-size:14px}
th,td{border:1px solid var(--sand);padding:6px 10px;vertical-align:top;text-align:left}
th{background:var(--sand)}
.opt{display:block;margin:2px 0}
.ok{color:var(--green);font-weight:700}.bad{color:var(--red);font-weight:700}
.explain{color:var(--red)}
.kcard{border-left:5px solid var(--green)}
.kcard.演绎{border-left-color:var(--gray)}
.fact{font-size:14px;margin:3px 0}
.sources{font-size:13px;color:var(--gray);margin:2px 0 6px 18px}
.placeholder{border:2px dashed var(--orange);background:#fff3df;padding:12px 16px;margin:10px 0}
kbd{background:#fff;border:1px solid var(--brown);border-bottom-width:3px;border-radius:4px;padding:0 7px;font:13px/1.6 Consolas,monospace}
.keys td:first-child{white-space:nowrap}
.results code{overflow-wrap:anywhere}
footer{color:var(--gray);font-size:13px;text-align:center;padding:20px}
details summary{cursor:pointer;font-weight:700;color:var(--brown)}
ul.ops{margin:4px 0}
.big{width:100%;max-width:720px;image-rendering:pixelated;border:3px solid var(--brown);background:#fff;display:block}
figure{margin:0}
figcaption{margin-top:8px}
"""


def esc(value: object) -> str:
    return (str(value).replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace('"', "&quot;"))


class Context:
    def __init__(self, root: Path, need_story: bool) -> None:
        self.root = root
        self.story: dict = {}
        self.style: dict = {}
        self.catalog = {"layouts": {}, "layout_names": {}, "shots": [], "characters": {}, "scenes": {}, "props": {}}
        self.facts: dict[str, dict] = {}
        self.programs: dict[str, dict] = {}
        self.warnings: list[str] = []
        story_path = root / "story" / "story.json"
        if need_story or story_path.is_file():
            self.story = self._load(story_path, "剧本", optional=not need_story) or {}
        self.style = self._load(root / "style" / "style.json", "画风", optional=True) or {}
        if isinstance(self.style, dict):
            self.catalog = style_catalog(self.style, root)
        facts = self._load(root / "research" / "facts.json", "史实", optional=True)
        if isinstance(facts, dict) and isinstance(facts.get("facts"), list):
            self.facts = {str(f.get("id")): f for f in facts["facts"] if isinstance(f, dict) and "id" in f}
        program = self._load(root / "program" / "program.json", "终章程序", optional=True)
        if isinstance(program, dict) and isinstance(program.get("programs"), list):
            self.programs = {str(p.get("id")): p for p in program["programs"] if isinstance(p, dict) and "id" in p}

    def _load(self, path: Path, label: str, optional: bool = False):
        if not path.is_file():
            if optional:
                self.warnings.append(f"没有 {rel(path, self.root)}，相关内容从略")
                return None
            raise ToolError(f"找不到{label}文件 {path}")
        try:
            return read_json(path)
        except ToolError as exc:
            if optional:
                self.warnings.append(f"{label}文件读不了，相关内容从略：{exc}")
                return None
            raise

    # ---- 词表 ----
    @property
    def pages(self) -> dict[str, dict]:
        return self.story.get("pages") if isinstance(self.story.get("pages"), dict) else {}

    @property
    def nodes(self) -> dict[str, dict]:
        return self.story.get("nodes") if isinstance(self.story.get("nodes"), dict) else {}

    @property
    def cards(self) -> dict[str, dict]:
        return self.story.get("cards") if isinstance(self.story.get("cards"), dict) else {}

    @property
    def acts(self) -> list[dict]:
        return [a for a in self.story.get("acts") or [] if isinstance(a, dict)]

    def layout_name(self, layout_id: object) -> str:
        return self.catalog["layout_names"].get(str(layout_id), str(layout_id or ""))

    def character_name(self, who: object) -> str:
        entry = self.catalog["characters"].get(str(who))
        return str(entry.get("name") or who) if entry else str(who)

    def scene_name(self, scene: object) -> str:
        entry = self.catalog["scenes"].get(str(scene))
        return str(entry.get("name") or scene) if entry else str(scene)

    def prop_name(self, prop: object) -> str:
        entry = self.catalog["props"].get(str(prop))
        return str(entry.get("name") or prop) if entry else str(prop)

    def page_image(self, page_id: str, css: str = "thumb") -> str | None:
        page = self.pages.get(page_id)
        if not isinstance(page, dict):
            return None
        path = self.root / "pages" / str(page.get("act") or "") / f"{page_id}.png"
        if not path.is_file():
            return None
        data = base64.b64encode(path.read_bytes()).decode("ascii")
        return f'<img class="{css}" src="data:image/png;base64,{data}" alt="页 {esc(page_id)}">'


def document(title: str, body: str, here: int | None = None) -> str:
    links = []
    for index, (name, label) in enumerate(zip(REVIEW_FILES, REVIEW_TITLES)):
        klass = ' class="here"' if index == here else ""
        links.append(f'<a href="{name}"{klass}>{esc(label)}</a>')
    nav = "".join(links)
    return (
        "<!DOCTYPE html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\">"
        f"<title>{esc(title)}</title><style>{CSS}</style></head><body>"
        f"<header><h1>{esc(title)}</h1></header><nav>{nav}</nav><main>{body}</main>"
        f"<footer>由 tools/build_review.py 生成于 {datetime.datetime.now():%Y-%m-%d %H:%M}</footer></body></html>"
    )


def texts_html(ctx: Context, texts: object) -> str:
    if not isinstance(texts, list) or not texts:
        return '<p class="meta">（没有文字）</p>'
    out = []
    for item in texts:
        if not isinstance(item, dict):
            continue
        kind, text = item.get("kind"), item.get("text")
        if kind == "dialogue":
            who = ctx.character_name(item.get("who") or "?")
            out.append(f'<p class="t dialogue"><span class="who">{esc(who)}</span>「{esc(text)}」</p>')
        elif kind == "sfx":
            out.append(f'<p class="t sfx">{esc(text)}</p>')
        else:
            out.append(f'<p class="t caption">{esc(text)}</p>')
    return "".join(out)


def page_badges(ctx: Context, page_id: str) -> str:
    badges = []
    if ctx.story.get("startPage") == page_id:
        badges.append('<span class="badge b-start">起点</span>')
    ending = ctx.story.get("ending") if isinstance(ctx.story.get("ending"), dict) else {}
    if ending.get("page") == page_id:
        badges.append('<span class="badge b-end">结局</span>')
    for node in ctx.nodes.values():
        if not isinstance(node, dict):
            continue
        for option in node.get("options") or []:
            if isinstance(option, dict) and isinstance(option.get("feedback"), dict) and page_id in (option["feedback"].get("pages") or []):
                badges.append('<span class="badge b-feedback">岔子页</span>')
                return "".join(badges)
    return "".join(badges)


def node_html(ctx: Context, node_id: str, node: dict) -> str:
    kind = node.get("kind")
    options = []
    for option in node.get("options") or []:
        if not isinstance(option, dict):
            continue
        label = esc(option.get("label"))
        if kind == "knowledge":
            if option.get("correct") is True:
                options.append(f'<span class="opt"><span class="ok">✓</span> {esc(option.get("id"))} {label} → {esc(option.get("leadsTo"))}</span>')
            else:
                feedback = option.get("feedback") if isinstance(option.get("feedback"), dict) else {}
                pages = "、".join(esc(p) for p in feedback.get("pages") or [])
                options.append(
                    f'<span class="opt"><span class="bad">✗</span> {esc(option.get("id"))} {label} → 岔子页 {pages}'
                    f'<span class="explain">（{esc(feedback.get("explain"))}）</span></span>')
        else:
            marks = "".join(f'<span class="badge b-story">{esc(m)}</span>' for m in option.get("marks") or [])
            options.append(f'<span class="opt">{esc(option.get("id"))} {label} → {esc(option.get("leadsTo"))} {marks}</span>')
    extra = ""
    if kind == "code":
        program = ctx.programs.get(str(node.get("programRef")))
        slots = len(program.get("slots") or []) if program else "?"
        extra = f'<p class="opt">程序 {esc(node.get("programRef"))}（{slots} 个槽位）→ 通关后进入 {esc(node.get("leadsTo"))}</p>'
    card = ""
    if node.get("card"):
        title = ctx.cards.get(str(node["card"]), {}).get("title", node["card"])
        card = f'<p class="meta">答对后解锁知识卡 {esc(node["card"])}《{esc(title)}》</p>'
    return (
        f'<div class="card"><span class="pid">{esc(node_id)}</span>'
        f'<span class="badge b-{esc(kind)}">{esc(kind)}</span>'
        f'<span class="meta">入口页：{esc(node.get("_entry", ""))}</span>'
        f'<p><b>{esc(node.get("prompt"))}</b></p><ul class="ops">{"".join(options) or extra}</ul>{card}</div>'
    )


def build_script(ctx: Context) -> str:
    story = ctx.story
    pages, nodes, cards = ctx.pages, ctx.nodes, ctx.cards
    total_panels = sum(len(p.get("panels") or []) for p in pages.values() if isinstance(p, dict))
    feedback_ids = {pid for n in nodes.values() if isinstance(n, dict) for o in n.get("options") or [] if isinstance(o, dict)
                    and isinstance(o.get("feedback"), dict) for pid in o["feedback"].get("pages") or []}
    body = [f'<p class="sub">{esc(story.get("title"))} · {len(ctx.acts)} 幕，{len(pages)} 页，{total_panels} 格，'
            f'{len(nodes)} 个节点，{len(cards)} 张知识卡</p>']
    for warning in ctx.warnings:
        body.append(f'<p class="placeholder">注意：{esc(warning)}</p>')

    # ---- 四幕梗概 ----
    body.append("<h2>一、四幕梗概</h2>")
    for index, act in enumerate(ctx.acts):
        ids = [pid for pid in act.get("pages") or [] if pid in pages]
        panels = sum(len(pages[pid].get("panels") or []) for pid in ids)
        act_nodes = [nid for nid, n in nodes.items() if isinstance(n, dict) and n.get("act") == act.get("id")]
        captions = []
        for pid in ids:
            first = next((t.get("text") for panel in pages[pid].get("panels") or [] if isinstance(panel, dict)
                          for t in panel.get("texts") or [] if isinstance(t, dict) and t.get("kind") == "caption"), None)
            if first:
                captions.append(f'<li><span class="meta">{esc(pid)}</span> {esc(first)}</li>')
        node_lines = "".join(f'<li>{esc(nid)}（{esc(nodes[nid].get("kind"))}）：{esc(nodes[nid].get("prompt"))}</li>' for nid in act_nodes)
        body.append(
            f'<div class="card act"><h3>第 {index + 1} 幕 · {esc(act.get("name"))}（{esc(act.get("id"))}）'
            f'<span class="meta">{len(ids)} 页，{panels} 格</span></h3>'
            f'<p><b>互动节点</b></p><ul>{node_lines or "<li class=\"meta\">（没有）</li>"}</ul>'
            f'<p><b>顺着旁白读</b></p><ul>{"".join(captions) or "<li class=\"meta\">（这一幕没有旁白）</li>"}</ul></div>'
        )

    # ---- 逐页分镜与台词 ----
    body.append("<h2>二、逐页的分镜与台词</h2>")
    for index, act in enumerate(ctx.acts):
        body.append(f'<h3>第 {index + 1} 幕 · {esc(act.get("name"))}</h3>')
        for pid in act.get("pages") or []:
            page = pages.get(pid)
            if not isinstance(page, dict):
                body.append(f'<div class="card"><span class="pid">{esc(pid)}</span><span class="bad">story.json 的 pages 里没有这一页</span></div>')
                continue
            image = ctx.page_image(pid)
            panels = []
            for number, panel in enumerate(page.get("panels") or []):
                if not isinstance(panel, dict):
                    continue
                cast = "、".join(
                    f'{esc(ctx.character_name(m.get("who")))}（{esc(m.get("pose"))}／{esc(m.get("face"))}）'
                    for m in panel.get("cast") or [] if isinstance(m, dict))
                props = "、".join(esc(ctx.prop_name(p)) for p in panel.get("props") or [])
                panels.append(
                    f'<div class="panel"><div class="ph">{esc(panel.get("id"))}'
                    f'<span class="meta"> {esc(panel.get("shot"))} · {esc(ctx.scene_name(panel.get("scene")))}</span></div>'
                    f'<p class="meta">人物：{cast or "无"}{("；道具：" + props) if props else ""}</p>'
                    f'<p class="picture">{esc(panel.get("picture"))}</p>{texts_html(ctx, panel.get("texts"))}</div>'
                )
            unlock = "、".join(esc(c) for c in page.get("unlockCards") or [])
            meta = f'版式 {esc(ctx.layout_name(page.get("layout")))}（{esc(page.get("layout"))}） · 下一页 {esc(page.get("next"))}'
            if unlock:
                meta += f' · 解锁 {unlock}'
            if page.get("sfx"):
                meta += f' · 音效 {esc(page.get("sfx"))}'
            body.append(
                f'<div class="card page{"" if image else " nopic"}">{image or ""}<div>'
                f'<span class="pid">{esc(pid)}</span>{page_badges(ctx, pid)}<div class="meta">{meta}</div>'
                f'<div class="panels">{"".join(panels)}</div></div></div>'
            )

    # ---- 节点与选项 ----
    body.append("<h2>三、节点与选项</h2>")
    body.append('<p class="meta">每个节点恰好有一个入口页（那一页的 next 指向它）。答错后先进岔子页，看完回到入口页重选。</p>')
    for nid in sorted(nodes):
        node = nodes[nid]
        if not isinstance(node, dict):
            continue
        node = dict(node)
        node["_entry"] = "、".join(pid for pid, p in pages.items() if isinstance(p, dict) and p.get("next") == nid)
        body.append(node_html(ctx, nid, node))

    # ---- 知识卡 ----
    body.append("<h2>四、知识卡</h2>")
    for cid in sorted(cards):
        card = cards[cid]
        if not isinstance(card, dict):
            continue
        long = "".join(f"<p>{esc(p)}</p>" for p in card.get("long") or [])
        facts = "".join(
            f'<div class="fact"><span class="badge b-{esc(ctx.facts.get(fid, {}).get("status", "unknown"))}">{esc(fid)} {esc(ctx.facts.get(fid, {}).get("status", "不在 facts.json"))}</span>'
            f'{esc(ctx.facts.get(fid, {}).get("claim", ""))}</div>'
            for fid in card.get("facts") or [])
        body.append(
            f'<div class="card kcard {esc(card.get("tag"))}"><span class="pid">{esc(cid)}</span>《{esc(card.get("title"))}》'
            f'<span class="badge b-{esc(card.get("tag"))}">{esc(card.get("tag"))}</span>'
            f'<p><b>一句话版：</b>{esc(card.get("short"))}</p><div>{long}</div>'
            f'<p class="meta">引用的史实：</p>{facts or "<p class=\"meta\">（没有）</p>"}</div>'
        )

    # ---- 史实标注 ----
    body.append("<h2>五、史实标注</h2>")
    referenced = [fid for cid in sorted(cards) for fid in cards[cid].get("facts") or [] if isinstance(cards[cid], dict)]
    rows = []
    for fid in dict.fromkeys(referenced):
        fact = ctx.facts.get(fid)
        if not fact:
            rows.append(f'<tr><td>{esc(fid)}</td><td><span class="badge b-disputed">不在 facts.json</span></td><td colspan="2"></td></tr>')
            continue
        used = "、".join(esc(c) for c in sorted(cards) if isinstance(cards[c], dict) and fid in (cards[c].get("facts") or []))
        sources = "".join(f'<div class="sources">· <a href="{esc(s.get("url"))}">{esc(s.get("title"))}</a>：「{esc(s.get("quote"))}」</div>'
                          for s in fact.get("sources") or [] if isinstance(s, dict))
        note = f'<div class="sources">口径说明：{esc(fact.get("note"))}</div>' if fact.get("note") else ""
        rows.append(
            f'<tr><td>{esc(fid)}<br><span class="badge b-{esc(fact.get("status"))}">{esc(fact.get("status"))}</span></td>'
            f'<td>{esc(fact.get("claim"))}{sources}{note}</td><td>{used}</td></tr>'
        )
    body.append(f'<table><tr><th style="width:120px">史实</th><th>陈述与出处</th><th style="width:120px">引用它的卡片</th></tr>{"".join(rows)}</table>'
                if rows else "<p class=\"meta\">没有知识卡引用史实。</p>")
    disputed = [f for f in ctx.facts.values() if f.get("status") == "disputed"]
    if disputed:
        body.append('<h3>有争议的史实（不得进入台词、旁白和知识卡）</h3><ul>' + "".join(
            f'<li><span class="badge b-disputed">{esc(f.get("id"))}</span> {esc(f.get("claim"))} <span class="meta">{esc(f.get("note"))}</span></li>'
            for f in disputed) + "</ul>")
    unused = [f for fid, f in ctx.facts.items() if f.get("status") == "verified" and fid not in referenced]
    if unused:
        body.append(f'<details><summary>其余 {len(unused)} 条已核实、但没被知识卡引用的史实</summary><ul>' + "".join(
            f'<li><span class="badge b-verified">{esc(f.get("id"))}</span> {esc(f.get("claim"))}</li>' for f in unused) + "</ul></details>")

    # ---- 结局与尾声 ----
    ending = story.get("ending") if isinstance(story.get("ending"), dict) else {}
    epilogue = ending.get("epilogue") if isinstance(ending.get("epilogue"), dict) else {}
    variants = "".join(
        f'<li>走过 <span class="badge b-story">{esc(v.get("mark"))}</span> 的玩家：{esc(v.get("text"))}</li>'
        for v in epilogue.get("variants") or [] if isinstance(v, dict))
    body.append(
        f'<h2>六、结局与尾声</h2><div class="card"><p>结局页：<span class="pid">{esc(ending.get("page"))}</span>'
        f'{ctx.page_image(str(ending.get("page"))) or ""}</p><p><b>默认尾声：</b>{esc(epilogue.get("default"))}</p>'
        f'<p><b>随选择变化的尾声</b>（按顺序，第一个命中的生效）：</p><ul>{variants or "<li class=\"meta\">（没有变体）</li>"}</ul></div>'
    )
    if feedback_ids:
        body.append(f'<p class="meta">岔子页共 {len(feedback_ids)} 页：{esc("、".join(sorted(feedback_ids)))}</p>')
    return document(f"{story.get('title', '剧本')} · 分镜剧本", "".join(body), here=0)


def build_act(ctx: Context, number: int) -> str:
    acts = ctx.acts
    if not 1 <= number <= len(acts):
        raise ToolError(f"没有第 {number} 幕，story.json 里只有 {len(acts)} 幕")
    act = acts[number - 1]
    body = []
    for warning in ctx.warnings:
        body.append(f'<p class="placeholder">注意：{esc(warning)}</p>')
    ids = [pid for pid in act.get("pages") or []]
    body.append(f'<p class="sub">{esc(act.get("name"))}（{esc(act.get("id"))}）· {len(ids)} 页，按阅读顺序排列。'
                f'岔子页是答错后才会看到的页。</p>')
    missing = []
    for pid in ids:
        page = ctx.pages.get(pid)
        if not isinstance(page, dict):
            body.append(f'<div class="card"><span class="pid">{esc(pid)}</span><span class="bad">story.json 的 pages 里没有这一页</span></div>')
            continue
        image = ctx.page_image(pid, "big")
        if image is None:
            path = f'pages/{page.get("act")}/{pid}.png'
            missing.append(pid)
            image = f'<div class="placeholder">缺页图：{esc(path)} 还没有生成。</div>'
        panels = []
        for panel in page.get("panels") or []:
            if isinstance(panel, dict):
                panels.append(f'<div class="panel"><div class="ph">{esc(panel.get("id"))}</div>{texts_html(ctx, panel.get("texts"))}</div>')
        nodes_here = [nid for nid in ctx.nodes if ctx.pages.get(pid, {}).get("next") == nid]
        node_blocks = []
        for nid in sorted(nodes_here):
            node = dict(ctx.nodes[nid])
            node["_entry"] = pid
            node_blocks.append(node_html(ctx, nid, node))
        body.append(
            f'<figure>{image}<figcaption><span class="pid">{esc(pid)}</span>{page_badges(ctx, pid)}'
            f'<span class="meta">版式 {esc(ctx.layout_name(page.get("layout")))} · 下一页 {esc(page.get("next"))}</span>'
            f'<div class="panels">{"".join(panels)}</div></figcaption></figure>'
        )
        body.extend(node_blocks)
    if missing:
        body.append(f'<p class="placeholder">这一幕还有 {len(missing)} 页的图没有生成：{esc("、".join(missing))}</p>')
    return document(f"第 {number} 幕 · {act.get('name')} · {ctx.story.get('title', '')}", "".join(body), here=number)


def build_final(ctx: Context, results: dict | None = None) -> str:
    root = ctx.root
    body = []
    exe = root / "Unity" / "Build" / "Mark8Comic" / "Mark8Comic.exe"
    project = root / "Unity" / "ProjectSettings" / "ProjectVersion.txt"
    version = project.read_text(encoding="utf-8").strip().splitlines()[0].split(":")[-1].strip() if project.is_file() else "2022.3.62f3c1"
    body.append("<h2>一、怎么打开和游玩</h2>")
    if (root / "out" / "Mark8Comic-win64.zip").is_file():
        body.append(
            '<div class="card"><p>下载 <a href="../out/Mark8Comic-win64.zip">Windows 64 位发行包</a>，'
            '解压整个文件夹，再双击里面的 <code>Mark8Comic.exe</code>。</p></div>')
    elif exe.is_file():
        body.append('<div class="card"><p>双击 <code>Unity/Build/Mark8Comic/Mark8Comic.exe</code> 开始游玩。</p></div>')
    else:
        body.append('<div class="card placeholder"><p><b>可执行版还没打出来。</b>用 Unity Hub 以 '
                    f'<code>{esc(version)}</code> 打开 <code>Unity/</code> 工程，打开场景 '
                    '<code>Assets/Scenes/Main.unity</code>，点 Play 运行。</p></div>')
    source = '<code>Unity/</code>'
    if (root / "out" / "Mark8Comic-unity.zip").is_file():
        source = '<a href="../out/Mark8Comic-unity.zip">Unity 源码包</a>（不含编辑器缓存）'
    body.append(
        f'<div class="card"><p>工程源码见 {source}。用 Unity Hub 以 <code>{esc(version)}</code> 打开工程，'
        '进入 <code>Assets/Scenes/Main.unity</code> 后点击 Play。</p>'
        '<p>你是一个 1974 年爱倒腾电脑的年轻人。从一本设计手册开始，凑元件、焊接、调试，'
        '最后用 Intel 8008 汇编让电传打字机打出 <code>HELLO WORLD</code>。</p>'
        '<p>Windows 版进度自动写入 <code>%USERPROFILE%/AppData/LocalLow/Mark8Comic/Mark8Comic/mark8comic/save.json</code>。'
        '再次启动会续读，也可以在菜单里重置。</p></div>'
    )

    body.append("<h2>二、操作说明</h2>")
    body.append(
        '<table class="keys"><tr><th>按键</th><th>作用</th></tr>'
        '<tr><td><kbd>→</kbd> 或 <kbd>Enter</kbd> 或 <kbd>Space</kbd></td><td>向后翻页，进入下一步</td></tr>'
        '<tr><td><kbd>←</kbd></td><td>向前翻回去</td></tr>'
        '<tr><td><kbd>1</kbd> <kbd>2</kbd> <kbd>3</kbd> <kbd>4</kbd></td><td>出现选项时，选对应的那一项（也可以用鼠标点）</td></tr>'
        '<tr><td><kbd>Esc</kbd></td><td>打开菜单，可访问章节、知识卡集等功能</td></tr>'
        '<tr><td><kbd>F5</kbd></td><td>在编程面板运行程序</td></tr>'
        '<tr><td><kbd>F11</kbd> 或 <kbd>Alt</kbd> + <kbd>Enter</kbd></td><td>在全屏与窗口之间切换</td></tr></table>'
        '<div class="card"><p><b>选错了怎么办：</b>没有死路，也没有数值。选错会先进一小段"在故事里出了岔子"的分镜，'
        '旁白点明原因，看完回到选项重选。</p>'
        '<p>第三幕搬回电传后，继续翻页会打开装机台。把 8008、1101 内存和前面板拖进对应位置，'
        '再把 Mark-8 串行输出拖到 TTY 输入。</p>'
        '<p>终章在稿纸上键入 8008 汇编，可以打开指令提示或指令练习。'
        '运行后，电传逐字打印输出。打出 <code>HELLO WORLD</code> 并停机即可继续，通关后解锁自由编写。</p>'
        '<p><b>知识卡：</b>翻到某些页会解锁，先看一句话版，点开看深入版；标"史实"的都有出处（见剧本审稿页的史实标注）。</p></div>'
    )

    if ctx.story:
        pages, nodes = ctx.pages, ctx.nodes
        panels = sum(len(p.get("panels") or []) for p in pages.values() if isinstance(p, dict))
        cards = sum(1 for c in ctx.cards.values() if isinstance(c, dict))
        body.append(
            f'<h2>三、内容规模</h2><p>{len(ctx.acts)} 幕，{len(pages)} 页，{panels} 格，{len(nodes)} 个互动节点，'
            f'{cards} 张知识卡。终章的程序在 <code>program/program.json</code>。</p>'
        )
        if (root / "out" / "branch-map.png").is_file() and (root / "out" / "sources.md").is_file():
            body.append('<p><a href="../out/branch-map.png">分支图</a> · <a href="../out/sources.md">史实出处清单</a></p>')
    for warning in ctx.warnings:
        body.append(f'<p class="placeholder">注意：{esc(warning)}</p>')

    body.append("<h2>四、测试结论</h2>")
    if results is None:
        body.append('<p>本页生成时未附验收记录。</p>')
    else:
        if not isinstance(results, dict) or not isinstance(results.get("summary"), str):
            raise ToolError("验收记录必须包含 summary")
        checks = results.get("checks")
        fields = ("title", "command", "result")
        if not isinstance(checks, list) or not checks or any(
            not isinstance(check, dict) or any(not isinstance(check.get(field), str) for field in fields)
            for check in checks
        ):
            raise ToolError("验收记录的 checks 必须包含 title、command 和 result")
        body.append(f'<p>{esc(results["summary"])}</p>')
        body.append('<table class="results"><thead><tr><th>项目</th><th>检查方式</th><th>结果</th></tr></thead><tbody>')
        for check in checks:
            title, command, result = (esc(check[field]) for field in fields)
            body.append(f'<tr><th scope="row">{title}</th><td><code>{command}</code></td><td>{result}</td></tr>')
        body.append('</tbody></table>')

    body.append("<h2>五、目录与常用命令</h2>")
    body.append(
        '<table><tr><th>位置</th><th>内容</th></tr>'
        '<tr><td><code>docs/</code></td><td>brief.md（制作约定）、json-schemas.md（五个 JSON 的结构）</td></tr>'
        '<tr><td><code>story/</code>、<code>program/</code>、<code>research/</code>、<code>style/</code></td><td>剧本、终章程序、史实、画风和素材</td></tr>'
        '<tr><td><code>pages/</code></td><td>页图 act1..act4/pNN.png，生成它们的脚本在 pages/src/</td></tr>'
        '<tr><td><code>sfx/</code></td><td>音效 wav 和 sfx.json</td></tr>'
        '<tr><td><code>review/</code></td><td>这六页审稿页</td></tr>'
        '<tr><td><code>Unity/</code></td><td>Unity 工程根；<code>core.tests/</code> 是 dotnet 测试工程</td></tr>'
        '<tr><td><code>out/</code></td><td>zip、分支图、出处清单</td></tr>'
        '<tr><td><code>tools/</code></td><td>画图库 pixelkit.py、各检查脚本、导出和打包脚本</td></tr></table>'
        '<p class="meta">修改剧本中的画面后，运行 <code>zcode-python -B -X utf8 tools/render_pages.py p03</code>，再运行 '
        '<code>zcode-python -B -X utf8 tools/check_page.py pages/act1/p03.png --page p03</code>。'
        '全部素材导进 Unity：<code>zcode-python -B -X utf8 tools/export_unity.py</code>。</p>'
    )
    return document("验收说明：怎么打开和游玩", "".join(body), here=5)


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="生成审稿页")
    parser.add_argument("mode", choices=["script", "act", "final"])
    parser.add_argument("number", nargs="?", type=int, help="act 的幕号 1 到 4")
    parser.add_argument("--root", default=None, help="工程根目录，默认自动推断")
    parser.add_argument("--out", default=None, help="审稿页的输出路径（默认按约定放 review/）")
    parser.add_argument("--results", help="验收记录 JSON 的路径，仅用于 final")
    args = parser.parse_args(argv)
    if args.results and args.mode != "final":
        parser.error("--results 仅用于 final")
    root = Path(args.root).resolve() if args.root else find_root()
    try:
        if args.mode == "act" and args.number is None:
            raise ToolError("act 要带幕号，比如：build_review.py act 2")
        ctx = Context(root, need_story=args.mode != "final")
        if args.mode == "script":
            target = root / "review" / "01-script.html"
            html = build_script(ctx)
        elif args.mode == "act":
            target = root / "review" / f"{args.number + 1:02d}-act{args.number}.html"
            html = build_act(ctx, args.number)
        else:
            target = root / "review" / "06-final.html"
            results = read_json(out_path(args.results, root)) if args.results else None
            html = build_final(ctx, results)
        if args.out:
            target = out_path(args.out, root)
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(html, encoding="utf-8")
    except (ToolError, OSError) as exc:
        print(f"问题：生成审稿页失败：{exc}")
        return 1
    size = target.stat().st_size
    print(f"结论：生成了 {rel(target, root)}（{size / 1024:.0f} KB）" + (f"；提示：{'; '.join(ctx.warnings)}" if ctx.warnings else ""))
    print(rel(target, root))
    return 0


if __name__ == "__main__":
    sys.exit(main())
