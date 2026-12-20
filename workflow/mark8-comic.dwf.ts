// 《Mark-8：从一本手册到 HELLO WORLD》交互式像素漫画：制作首个可玩版本
// 约定见 docs/brief.md，数据结构见 docs/json-schemas.md。用户不在线，全程不等待任何人。

interface ResearchOut {
  /** 写出的事实文件（工作区相对路径） */
  factsPath: string;
  /** 笔记文件（工作区相对路径）：按问题整理的结论、出处链接、原文摘句 */
  notesPath: string;
  /** 写进事实文件的全部事实 id */
  factIds: string[];
  /** 没查清的问题，每条一句话说明卡在哪 */
  unresolved: string[];
}
interface FactVerdict {
  /** 事实 id */
  factId: string;
  /** 只凭出处能否确认这条陈述 */
  holds: boolean;
  /** 一句话：确认的依据，或不成立的原因 */
  note: string;
}
interface ConfirmOut {
  /** 对交给你的每一条事实的复核结论，一条不漏 */
  verdicts: FactVerdict[];
}
interface FactsOut {
  /** 合并后的事实文件路径 */
  path: string;
  /** status 为 verified 的条数 */
  verifiedCount: number;
  /** status 为 disputed 的事实 id */
  disputedIds: string[];
}
interface ToolsOut {
  /** 画图库用法说明（markdown）路径 */
  guidePath: string;
  /** 已写好并自测通过的脚本，每项一句话说明命令行用法 */
  checks: string[];
  /** 还没做或自测没过的部分，每项一句话 */
  missing: string[];
}
interface StyleOut {
  /** style.json 路径 */
  stylePath: string;
  /** 给画师看的画风说明（markdown）路径 */
  guidePath: string;
  /** 设定图、样张或新画素材的路径，工作区相对 */
  sheets: string[];
}
interface LookReviewOut {
  approved: boolean;
  /** 必须修改的问题，每条指明文件和位置 */
  issues: string[];
}
interface CoreOut {
  /** 核心代码目录（工作区相对） */
  coreDir: string;
  /** 测试工程文件路径，供 dotnet run --project 使用 */
  testProject: string;
  /** 已完成并自测通过的部分 */
  done: string[];
  /** 没做完或自测没过的部分 */
  notDone: string[];
}
interface IsaReviewOut {
  approved: boolean;
  /** 必须修改的问题，每条指明文件、指令或用例 */
  issues: string[];
}
interface ProgramOut {
  /** program.json 路径 */
  path: string;
  /** 终章程序的槽位数 */
  slots: number;
  /** 全部选对时模拟器驱动的电传实际打出的内容 */
  actualOutput: string;
}
interface ProposalOut {
  /** 提案名 */
  title: string;
  /** 一句话立意 */
  logline: string;
  /** 四幕各两三句梗概，依次为起、承、转、合 */
  acts: string[];
  /** 配角清单及各自在剧情里的作用 */
  cast: string[];
  /** 每个互动节点：类型、考什么、选错的岔子是什么 */
  nodes: string[];
}
interface PickOut {
  /** 选中提案的序号，从 0 开始 */
  index: number;
  /** 选它的理由 */
  reason: string;
}
interface ScriptOut {
  /** story.json 路径 */
  storyPath: string;
  /** 页数、格数、节点数 */
  pageCount: number;
  panelCount: number;
  nodeCount: number;
}
interface ScriptReviewOut {
  approved: boolean;
  /** 必须修改的问题，每条指明页、节点或卡片的 id */
  issues: string[];
}
interface FixOut {
  /** 改了什么，一两句 */
  summary: string;
}
interface PageOut {
  /** 本页分镜图路径，工作区相对 */
  png: string;
  /** 生成这张图的绘图脚本路径 */
  script: string;
}
interface PageReviewOut {
  approved: boolean;
  /** 必须修改的问题，每条指明格号 */
  issues: string[];
}
interface ActReviewOut {
  approved: boolean;
  /** 跨页的不一致，每条指明页号 */
  issues: string[];
}
interface RoutingOut {
  /** 把每条意见落到页上；不属于任何一页的整幕问题，pageId 填 act */
  items: {
    /** 页 id，如 p07；整幕问题填 act */
    pageId: string;
    /** 意见原话 */
    comment: string;
  }[];
}
interface WidgetSprite {
  /** 文件名，不含扩展名 */
  name: string;
  width: number;
  height: number;
  /** 画面内容描述 */
  description: string;
}
interface UnityBaseOut {
  /** Unity 工程根目录，工作区相对 */
  projectRoot: string;
  /** 已完成并编译通过的部分 */
  done: string[];
  /** 等后续内容的部分 */
  pending: string[];
  /** 界面小组件需要的贴图 */
  sprites: WidgetSprite[];
}
interface EngineOut {
  /** 已完成并测试通过的部分 */
  done: string[];
  /** 没做完的部分 */
  notDone: string[];
}
interface SfxOut {
  /** sfx.json 路径 */
  manifest: string;
  /** 生成的 wav 路径 */
  files: string[];
}
interface SpriteOut {
  /** 已画好的贴图路径，工作区相对 */
  paths: string[];
}
interface UiReviewOut {
  approved: boolean;
  /** 必须修改的问题，每条指明截图文件和位置 */
  issues: string[];
}
interface Finding {
  /** 工作区相对路径 */
  where: string;
  /** 一句话：问题是什么 */
  what: string;
  /** 依据：命令和输出，或读到的文件 */
  evidence: string;
  /** 是否经过独立复核或命令确认；这里都是未经复核的遗留项 */
  status: "verified" | "unconfirmed";
  /** 重要性 */
  severity: "low" | "medium" | "high";
}
interface WorkflowReport {
  /** 两三句话：交出了什么、状态如何 */
  conclusion: string;
  findings: Finding[];
  /** 做过哪些检查、怎么做的 */
  verified: string[];
  /** 没查或没查成的部分及原因 */
  notCovered: string[];
}
interface StoryJson {
  schemaVersion: number;
  acts: { id: string; name: string; pages: string[] }[];
  pages: Record<string, { act: string }>;
}
interface PageWorker {
  id: string;
  act: string;
  actName: string;
  artist: Agent;
  reviewer: Agent;
}

// ---------- 固定文本 ----------
const NO_WAIT =
  "用户现在不在线。拿不准的事按 docs/brief.md 的默认处理，并在返回结果里写明你的决定。" +
  "不要提问，不要等待任何人。没做过的检查不要报告为做过。";
const ARTIST = "你是像素漫画的画师，用 Python 的 Pillow 画画，习惯把画面拆成素材加拼装。" + NO_WAIT;
const PAGE_REVIEWER = "你是像素漫画的审图员，只看图对照剧本挑毛病，不写代码，不改任何文件。" + NO_WAIT;
const FIX_GATE = (title: string, r: WorldRunResult): string =>
  `${title}没通过。包装脚本的结论：\n${gateLine(r)}\n完整日志在它给出的路径里，用 Read 工具读。` +
  "找到原因并修好。可以改 Unity/ 下的文件，但不要改 ThirdParty/BookPageCurl 里的库代码，" +
  "也不要为了让检查通过而删测试或放宽断言。返回改了什么。";
const FACTS_CHECK = [
  "import json, sys",
  "d = json.load(open(sys.argv[1], encoding='utf-8'))",
  "facts = d.get('facts', [])",
  "bad = []",
  "if d.get('schemaVersion') != 1: bad.append('schemaVersion')",
  "ids = [f.get('id') for f in facts]",
  "if len(ids) != len(set(ids)): bad.append('duplicate ids')",
  "for f in facts:",
  "    st = f.get('status')",
  "    if st not in ('verified', 'disputed'): bad.append(str(f.get('id')) + ': status')",
  "    if not f.get('claim'): bad.append(str(f.get('id')) + ': claim')",
  "    if st == 'verified':",
  "        src = f.get('sources') or []",
  "        if not src: bad.append(str(f.get('id')) + ': verified without source')",
  "        for s in src:",
  "            if not (str(s.get('url', '')).startswith('http') and s.get('quote')):",
  "                bad.append(str(f.get('id')) + ': source needs url and quote')",
  "v = [f['id'] for f in facts if f['status'] == 'verified']",
  "x = [f['id'] for f in facts if f['status'] == 'disputed']",
  "print('facts:', len(facts), 'verified:', len(v), 'disputed:', x)",
  "for b in bad: print('PROBLEM', b)",
  "sys.exit(1 if bad else 0)",
].join("\n");

// ---------- 小工具 ----------
function tail(text: string, chars: number): string {
  return text.length > chars ? "…（只保留末尾）\n" + text.slice(text.length - chars) : text;
}
function outputOf(r: WorldRunResult): string {
  return tail(`${r.stdout}\n${r.stderr}`, 3500);
}
function gateLine(r: WorldRunResult): string {
  const lines = `${r.stdout}\n${r.stderr}`.split("\n").filter((line) => line.startsWith("GATE"));
  return lines.length > 0 ? lines.join("\n") : `退出码 ${r.exitCode}，输出里没有 GATE 结论行`;
}
function runPy(args: string[], timeoutMs = 900_000): Promise<WorldRunResult> {
  return world.run("zcode-python", ["-B", "-X", "utf8", ...args], { timeoutMs, output: { tail: 16_384 } });
}
function runGate(mode: "compile" | "tests" | "playmode" | "build", extra: string[] = []): Promise<WorldRunResult> {
  return world.run(
    "powershell",
    ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "tools/unity_gate.ps1", "-ProjectPath", "Unity", "-Mode", mode, ...extra],
    { timeoutMs: 1_800_000, output: { tail: 16_384 } },
  );
}
function runDotnet(testProject: string): Promise<WorldRunResult> {
  return world.run("dotnet", ["run", "--project", testProject, "--no-launch-profile"], {
    timeoutMs: 1_200_000,
    output: { tail: 16_384 },
  });
}
const openIssues: Finding[] = [];
function note(where: string, what: string, evidence: string, severity: "low" | "medium" | "high" = "medium"): void {
  const finding: Finding = { where, what, evidence, status: "unconfirmed", severity };
  openIssues.push(finding);
  report(finding);
}
function pageStatus(w: PageWorker, status: string, text: string): void {
  report({ pageId: w.id, title: `${w.actName}·${w.id}`, act: w.actName, status, note: text }, "pages");
}

artifact.board("pages", {
  title: "分镜页进度",
  key: "pageId",
  status: "status",
  columns: ["绘制中", "画完待审图", "审图通过", "需修改"],
  cardTitle: "title",
  detail: [{ field: "act", label: "幕" }, { field: "note", label: "备注" }],
});

// ---------- 长期的几位 ----------
const toolsmith = agent("出图工具匠", "你是熟手的 Python 工具作者，写出来的脚本别人要天天用，接口必须稳定。" + NO_WAIT);
const artDirector = agent("美术指导", "你是像素漫画的美术指导，定画风、带人出设定，标准是画风统一、字能看清。" + NO_WAIT);
const lookReviewer = agent("画风审图员", "你是像素漫画的主编审稿人，只看图挑毛病，不写代码。" + NO_WAIT);
const integrator = agent("集成工程师", "你是 Unity 集成工程师，负责让整个工程编译、过测试、能打包。" + NO_WAIT);

let pageWorkers: PageWorker[] = [];
let story: StoryJson = { schemaVersion: 1, acts: [], pages: {} };
const verified: string[] = [];
const notCovered: string[] = [];

// ---------- 第一段：考据、画风与工具、Unity 骨架，三件事同时进行 ----------
const researchTrack = future(async () => {
  phase("考据 Mark-8 与 8008 的史实并逐条复核");
  const topics = [
    {
      id: "mark8_hardware",
      name: "Mark-8 硬件",
      brief:
        "1. 1974 年 7 月《Radio-Electronics》那个专题的准确标题、期号、页码；泰特斯当时的身份。\n" +
        "2. 5 美元的图册到底包含什么；电路板套装的真实价格和出售方式（现在有“约 5 美元”和“50 美元一套”两种说法，要用原始出处定夺）；大约卖出了多少。\n" +
        "3. 一台 Mark-8 需要要哪些元件：CPU、内存芯片的型号、数量和容量，其余集成电路，电源，前面板，接口板；1974 年各自的典型价格和购买渠道；整机总成本的可信估计。\n" +
        "4. 电路板有几块、各管什么；前面板的开关和指示灯；时钟频率；内存容量和可扩展性。\n" +
        "5. 组装一台通常要什么工具、经过哪些步骤（焊接、绕接），最常见的故障是什么。",
      start:
        "en.wikipedia.org/wiki/Mark-8；oldcomputermuseum.com 的 Mark-8 Minicomputer 页；bytecollector.com/m8_docs.htm；" +
        "ciphersbyritter.com/MARK8/MARK8.HTM；Computer History Museum 的时间线页；worldradiohistory.com 上 1974 年 7 月的 Radio-Electronics 扫描件。",
    },
    {
      id: "cpu_8008_tty",
      name: "8008 与电传",
      brief:
        "1. Intel 8008 指令集全表：助记符、操作数形式、操作码（二进制或十六进制）、字节数、周期数、影响的标志。以 Intel 的手册为准。\n" +
        "2. 寄存器，标志 C、P、S、Z，14 位程序计数器，8 级栈，复位后从哪个地址开始；输入输出端口的数量和端口号编码。\n" +
        "3. Mark-8 的电传接口：接在哪个输出端口和输入端口的哪一位，电平含义，20 mA 电流环，110 波特，11 位帧的组成，位序；Mark-8 的时钟频率；一个电传输出子程序怎样用定时循环逐位发出（给出有出处的子程序清单或等价描述，说明每一位要多少个机器周期）。\n" +
        "4. 1974 年的爱好者怎样得到汇编器：手工汇编的流程（查操作码表、算地址偏移）、分时服务；Mark-8 用户组，最早的面向爱好者的 8008 汇编器。\n" +
        "5. “HELLO WORLD”这句话在 1974 年年中之前的出处。",
      start:
        "bitsavers.org/components/intel/MCS8/ 下的 Intel 手册；en.wikichip.org 的 Intel 8008 页面；en.wikipedia.org/wiki/Intel_8008；" +
        "bytecollector.com/m8_docs.htm（有 Machine Language Programming for the 8008 和一个文本输出子程序）；" +
        "Computer History Museum 档案里的 Mark-8/8008 User Group 通讯；en.wikipedia.org/wiki/Teletype_Model_33。",
    },
    {
      id: "hobbyist_1974",
      name: "1974 年的爱好者",
      brief:
        "1. 1974 年一个美国电脑爱好者怎样得到电传打字机：二手 ASR-33、KSR-33 的典型价格，租赁，学校处理品；纸带阅读器和穿孔器怎么用。\n" +
        "2. 买元件的渠道：杂志上的邮购广告、处理品商店、俱乐部内部的转让；1974 年 Intel 8008 的零售价。\n" +
        "3. 1974 年爱好者的典型画像：职业、可支配收入的量级、常看的杂志和参加的俱乐部。\n" +
        "4. Mark-8 之后的走向：《Popular Electronics》1975 年 1 月的 Altair 8800；只用于尾声，要准确。\n" +
        "5. 泰特斯本人的公开事实，只收可核实的：之后的经历和职业。",
      start:
        "en.wikipedia.org/wiki/Altair_8800；en.wikipedia.org/wiki/Homebrew_Computer_Club；en.wikipedia.org/wiki/Byte_(magazine)；" +
        "en.wikipedia.org/wiki/Teletype_Model_33；oldcomputermuseum.com 的 Mark-8 页；ciphersbyritter.com/MARK8/MARK8.HTM；" +
        "Virginia Tech 1998 年的文章 Pioneers in microprocessor technology。",
    },
  ];
  const found = await Promise.all(
    topics.map(async (t) => {
      const research = await agent(`考据员·${t.name}`, "你是技术史考据员，习惯打开原始出处核对，不把二手转述当定论。" + NO_WAIT)
        .ask<ResearchOut>(
          `先读 docs/brief.md（第 0、2、3、8 节）和 docs/json-schemas.md 第 3 节。你负责的主题是「${t.name}」，写出的事实 topic 一律填「${t.id}」。\n\n` +
          `要查清的问题：\n${t.brief}\n\n` +
          `做法：\n- 从这些线索起步：${t.start}\n` +
          "- 网页打不开或超时就换工具（webReader 通常可行），再换别的出处。PDF 可以用 curl 下载到新建的空目录 research/downloads/" +
          t.id + "/ 里，再用 Read 工具按页读。\n" +
          "- 每条事实只说一件可核对的事，附出处链接和原文摘句。遇到两种说法，写进 note 并把 status 填成 disputed。\n" +
          "- 控制规模：检索和抓取合计不超过 45 次。到这个数还没查清的写进 unresolved，不要硬凑。\n" +
          `- 把结论和推理写进笔记 research/notes-${t.id}.md，把事实写进 research/facts-${t.id}.json（格式见 schema）。\n\n` +
          "返回两个文件的路径、写出的事实 id、没查清的问题。",
        );
      const confirm = await agent(`史实复核员·${t.name}`, "你是史实复核员，只读不写，只凭出处下结论。" + NO_WAIT).ask<ConfirmOut>(
        `读 ${research.notesPath} 和 ${research.factsPath}。对其中每一条 status 为 verified 的事实，自己打开它引用的出处` +
        "（同样可以用 webReader，或下载 PDF 后用 Read 读），核对原文摘句是否真的支持这条陈述。不要凭印象，不要修改任何文件。" +
        "逐条返回 factId、holds、一句话依据，一条不漏。",
      );
      for (const problem of research.unresolved) {
        note(`research/notes-${t.id}.md`, `${t.name}：没能查清的问题`, problem);
      }
      return { id: t.id, research, verdicts: confirm.verdicts };
    }),
  );
  const allVerdicts: FactVerdict[] = [];
  for (const item of found) for (const verdict of item.verdicts) allVerdicts.push(verdict);
  const files = found.map((item) => item.research.factsPath).join("、");
  const notes = found.map((item) => item.research.notesPath).join("、");
  const facts = await agent("考据主编", "你是考据团队的负责人，对事实库的准确性负责。" + NO_WAIT).ask<FactsOut>(
    `把这几份事实文件合并成一个 research/facts.json：${files}。格式见 docs/json-schemas.md 第 3 节。\n` +
    "规则：\n- id 保持不变。重复的事实只留一条，把两边的出处合在一起。\n" +
    `- 这是复核员的逐条结论：${JSON.stringify(allVerdicts)}。holds 为 false 的，status 改成 disputed，note 里写复核员给的原因。复核员没有提到的事实，status 也改成 disputed，note 写“未经复核”。\n` +
    "- 另写一份 research/facts.md，按主题列出每条事实、状态和出处，给编剧和审读员读。\n" +
    "返回合并后的路径、已核实的条数、有争议的 id。",
  );
  const gate = await world.run("zcode-python", ["-B", "-X", "utf8", "-c", FACTS_CHECK, "research/facts.json"], {
    timeoutMs: 120_000,
  });
  if (gate.exitCode !== 0) {
    note("research/facts.json", "事实库没通过结构检查", outputOf(gate));
  } else {
    verified.push(`zcode-python -c 事实库结构检查：${gate.stdout.trim()}`);
  }
  log(`事实库：已核实 ${facts.verifiedCount} 条，有争议 ${facts.disputedIds.length} 条`);
  return { facts, notes: notes };
});

const styleTrack = future(async () => {
  phase("定下画风、字体和出图工具");
  let tools = await toolsmith.ask<ToolsOut>(
    "先读 docs/brief.md（第 0、4、8、9、10 节）和 docs/json-schemas.md 全文。你为这部漫画写 Python 工具，全部放在 tools/ 下，" +
    "用 zcode-python -B -X utf8 运行，只依赖 Pillow、numpy 和标准库。不要改 docs/。\n\n" +
    "要交付的东西和命令行约定：\n" +
    "1. tools/pixelkit.py，画图库：加载 style.json；新建 P 模式的页面并装好调色板；按版式给出每格的矩形；把素材图按坐标贴到页上（可水平翻转、整数倍放大）；" +
    "画对白气泡、旁白框、音效字；画点阵文字（必须画在 P 模式的图上）并自动换行；画格线、网点、速度线；保存页图。再写一份 tools/pixelkit.md，用例子讲清每个函数怎么用。\n" +
    "2. tools/check_style.py style/style.json：调色板不超过 32 色、index 连续；字体文件存在；版式的格互不重叠且都在画布内；词表非空。问题逐条打印，有问题退出码 1。\n" +
    "3. tools/check_page.py 页图路径 --page 页id：P 模式；尺寸等于画布；颜色都在调色板里；每一格都不是空白。问题逐条打印，有问题退出码 1。\n" +
    "4. tools/check_facts.py research/facts.json：按 schema 第 3 节检查。\n" +
    "5. tools/check_program.py program/program.json：按 schema 第 4 节检查。\n" +
    "6. tools/check_story.py story/story.json：按 schema 第 1 节的全部语义与不变量检查，同时读 style/style.json、research/facts.json、program/program.json 核对引用。错误信息要指明页、格、节点的 id。\n" +
    "7. tools/check_assets.py：核对几个 json 里提到的文件都存在、页图齐全。缺页只报告，不因此退出码 1。\n" +
    "8. tools/build_review.py script，或 act 序号，或 final：生成图片内嵌的自包含 HTML 审稿页。script 生成 review/01-script.html（四幕梗概、逐页的分镜与台词、节点与选项、知识卡、史实标注）；" +
    "act 生成 review/0(序号加1)-act序号.html（本幕每页的图，图下附该页的台词和节点）；final 生成 review/06-final.html（怎么打开和游玩、操作说明、测试结论的占位）。把生成的路径打印在最后一行。\n" +
    "9. tools/build_sources.py：从 research/facts.json 生成 out/sources.md。tools/branch_map.py：从 story.json 画分支图 out/branch-map.png。\n" +
    "10. tools/synth_sfx.py：用 numpy 合成 docs/json-schemas.md 第 5 节列的 7 种音效，写到 sfx/，并生成 sfx/sfx.json。tools/check_sfx.py：检查 44.1 kHz、16 位、单声道，时长 0.1 到 3 秒，不是静音，峰值不超过 -1 dBFS。\n" +
    "11. tools/export_unity.py：把 pages/ 下的页图按 style.json 的 exportScale 用最近邻放大，转成 RGB PNG 放到 Unity/Assets/Resources/Pages/；生成一张纸背面的贴图 page_back；" +
    "把 story.json、program.json、sfx.json 复制到 Unity/Assets/StreamingAssets/；把 wav 复制到 Unity/Assets/Resources/Sfx/。缺的页生成一张写着“此页待补”的占位图，并在输出里列出缺了哪些。\n" +
    "12. tools/unity_gate.ps1：把 unity-probe/tools/unity_gate.ps1 原样复制过来。\n" +
    "13. tools/make_zip.py unity 或 build：前者把 Unity/ 下除 Library、Temp、Logs、obj、Build、UserSettings 以外的内容打成 out/Mark8Comic-unity.zip；后者把 Unity/Build/Mark8Comic 打成 out/Mark8Comic-win64.zip。\n\n" +
    "自测：每写完一个脚本，用临时造的样例文件跑通“通过”和“不通过”两种情况，再删掉样例。" +
    "返回 pixelkit.md 的路径、每个脚本的用法一句话、没做完的部分。",
  );
  for (let round = 0; round < 2 && tools.missing.length > 0; round++) {
    tools = await toolsmith.ask<ToolsOut>(
      `这些部分还没做好或自测没过：${JSON.stringify(tools.missing)}。请补完并自测，再返回完整的清单。`,
    );
  }
  if (tools.missing.length > 0) note("tools/", "出图工具还有没做完的部分", JSON.stringify(tools.missing));
  let style = await artDirector.ask<StyleOut>(
    `先读 docs/brief.md（第 0、2、4、11 节）和 docs/json-schemas.md 第 2 节，再读 ${tools.guidePath}。\n\n` +
    "你是这部漫画的美术指导。交付：\n" +
    "1. style/style.json，按 schema 第 2 节：调色板不超过 32 色、70 年代的暖色；字体按 brief 第 4 节；版式至少 6 种（封面页、整页大格、横二格、横三格、横四格、一大加二小），格用逻辑像素、互不重叠、四周留 8 像素以上的边距；limits 按 brief 第 11 节；景别 5 种。\n" +
    "2. style/STYLE.md，给画师和审图员看的画风说明：比例、用色规则、光源方向、线条粗细、气泡和旁白的样式、文字排法、常见错误，附 pixelkit 的最短可用示例。\n" +
    "3. 主角的设定图 style/cast/player.png：Q 版，固定外形，性别不设定。正面、侧面、背面三个朝向，每个朝向至少 6 种姿势（站、坐、蹲、指、举物、弯腰）和 8 种表情（平静、好奇、专注、为难、惊喜、得意、懊恼、疲惫），用网格排布，" +
    "把每个小图在设定图里的行列坐标写进 style.json 里这个角色的条目。\n" +
    "4. 三张样张 style/samples/：一页有两格对白和一格旁白，一页是元件特写加音效字，一页是整页大格。只用主角和简单背景，目的是检验画风、字体和排法。\n" +
    "全部用 Pillow 画，由脚本生成（脚本放 style/src/），不许手工改图。素材图和样张都是 P 模式，只用调色板里的颜色。" +
    "画完自己用 Read 工具打开看，文字必须清晰可读，并用 tools/check_style.py 自检。" +
    "返回 style.json 的路径、STYLE.md 的路径、设定图和样张的路径。",
  );
  const sheetJobs = await Promise.all([
    agent("像素画师·道具", "你是像素画师，擅长画一眼认得出的物件。" + NO_WAIT).ask<StyleOut>(
      `先读 docs/brief.md 第 2、4 节、style/STYLE.md、${tools.guidePath}。按剧本一定会用到的道具，各画一张素材图放到 style/props/，` +
      "登记在 style/props.json（数组和 schema 第 2 节的 props 条目同构）：设计手册（封面印着 Mark-8）、Intel 8008 芯片（18 脚双列直插，白瓷黑盖）、" +
      "两块不同的 Mark-8 电路板、电传打字机（ASR-33 的样子：键盘、打印头、纸带）、前面板（拨动开关和指示灯）、电烙铁、焊锡卷、尖嘴钳、万用表、分格的零件盒、纸带、" +
      "1974 年 7 月的《Radio-Electronics》杂志、铅笔和方格纸。由脚本生成（脚本放 style/src/props.py），P 模式，只用调色板的颜色。" +
      "画完用 Read 工具看，认不出是什么的就重画。不要改 style/style.json。返回画好的图的路径。",
    ),
    agent("像素画师·场景", "你是像素画师，擅长画有年代感的室内和街景。" + NO_WAIT).ask<StyleOut>(
      `先读 docs/brief.md 第 2、4 节、style/STYLE.md、${tools.guidePath}。按剧本一定会用到的场景，各画一张 480×640 的背景图放到 style/scenes/，` +
      "登记在 style/scenes.json（数组和 schema 第 2 节的 scenes 条目同构）：黄昏的报摊街边、主角的卧室书桌（夜晚，台灯）、电子零件市场内景、无线电俱乐部活动室、" +
      "焊接视角的工作台特写、堆满处理品的店铺、清晨的卧室。背景里不要出现人物，给人物留出站位。由脚本生成（脚本放 style/src/scenes.py），P 模式，只用调色板的颜色。" +
      "画完用 Read 工具看。不要改 style/style.json。返回画好的图的路径。",
    ),
  ]);
  const allSheets: string[] = [...style.sheets, ...sheetJobs[0].sheets, ...sheetJobs[1].sheets];
  let look = await lookReviewer.ask<LookReviewOut>(
    `用 Read 工具逐张打开这些图：${JSON.stringify(allSheets)}。\n` +
    "对照 docs/brief.md 第 4 节检查：是不是限色像素画、Q 版比例；调色板协不协调、像不像 70 年代的暖色；样张上的中文清不清楚、是不是点阵、有没有溢出气泡；" +
    "设定图里的姿势和表情能不能分辨，各个朝向是不是同一个角色；道具认不认得出，芯片是不是 18 脚双列直插；背景有没有给人物留位置。" +
    "只报必须改的问题，每条指明文件和图上的位置。不要修改任何文件。",
  );
  for (let round = 0; round < 2 && !look.approved; round++) {
    await artDirector.ask<FixOut>(
      `审图员认为样张和设定图有这些必须改的问题：${JSON.stringify(look.issues)}。请协调修改（道具和场景的素材脚本在 style/src/props.py 和 style/src/scenes.py，你可以直接改），文件路径保持不变。`,
    );
    look = await lookReviewer.ask<LookReviewOut>(
      "美术指导已按你的意见修改，文件路径不变。请重新打开这些图复查：原来提的问题是否解决，有没有改出新问题。只报仍然存在或新出现的问题。",
    );
  }
  if (!look.approved) note("style/", "画风样张或设定图复审后仍有问题", JSON.stringify(look.issues));
  return { stylePath: style.stylePath, guidePath: tools.guidePath };
});

const unityBaseTrack = future(async () => {
  const style = await styleTrack;
  phase("搭 Unity 工程骨架并接入开源卷页组件");
  const builder = agent("Unity 工程搭建员", "你是 Unity 工程师，搭的骨架别人要往上盖，边界必须清楚。" + NO_WAIT);
  let base = await builder.ask<UnityBaseOut>(
    `先读 docs/brief.md（第 0、1、5、6、8、9 节）。参考 unity-probe/ 里已经跑通的文件，那是只读的。\n` +
    `页面的逻辑尺寸在 ${style.stylePath} 的 canvas 里。\n` +
    "在 Unity/ 下从零搭工程：\n" +
    "1. Packages/manifest.json 只列 brief 第 5 节的三个包和必需的内置模块（ui、imgui、audio、imageconversion、jsonserialize、animation）。ProjectSettings/ProjectVersion.txt 写 2022.3.62f3c1。\n" +
    "2. 第三方卷页组件：把 unity-probe/Assets/ThirdParty/BookPageCurl/ 整个目录和 unity-probe/Assets/Resources/Book.prefab 复制过来，路径不变，许可证一并带上。\n" +
    "3. 程序集：Assets/Scripts/Core（Mark8Comic.Core，不引用 UnityEngine）、Assets/Scripts/Runtime（Mark8Comic.Runtime，引用 Core、BookPageCurl、UnityEngine.UI）、" +
    "Assets/Scripts/Editor（Mark8Comic.Editor）、Assets/Tests/EditMode 和 Assets/Tests/PlayMode（测试程序集定义参照 unity-probe 里改好的那两份）。Newtonsoft 的包默认自动引用。\n" +
    "4. TurnPageBook 适配类，参照 unity-probe/Assets/Probe/Comic/TurnPageBookProbe.cs 改成正式版。对外只暴露 CurrentIndex、IsTurning、SetPages、NextPage、PrevPage、JumpTo、Show，" +
    "以及 TurnStarted、TurnEnded 两个事件。贴图在运行时换入。\n" +
    "5. 单页版式：1920×1080 的 Canvas，页面显示区居中，宽高比 3:4、高度约占 90%，用 RectMask2D 把书本的左半边裁掉。两侧留出放章节、知识卡集和菜单的空容器。" +
    "页图从 Resources/Pages/ 按 id 加载，现在先在代码里造三张纯色测试页。\n" +
    "6. 输入骨架：左右方向键、回车、空格、数字键 1 到 4、Esc 的监听，先只打日志。不做触屏。\n" +
    "7. 启动场景 Assets/Scenes/Main.unity，由编辑器脚本生成。\n" +
    "8. PlayMode 测试：单页模式下向后翻、向前翻、跳页；外加 Mark8Comic.Tests.PlayMode.PageTurnCaptureTests.CaptureTurn，带画面截取一次完整翻页的若干帧到 Unity/Logs/capture/" +
    "（参照 unity-probe 的截图测试；注意书本的 Start 要到下一帧才初始化，不能实例化后同一帧就翻页）。\n" +
    "9. 在 Runtime 里写 ComicPageManager 的骨架和 brief 第 5 节列的全部事件（先只有声明和触发它们的占位方法），实现留给后面的人。再列出界面小组件需要的贴图清单。\n" +
    "10. Editor 里写 BuildScript.BuildWindows64：打包到 Unity/Build/Mark8Comic/，成功后用 Debug.Log 输出一行 MARK8_BUILD_OK。\n" +
    "用 tools/unity_gate.ps1 的 compile 和 playmode 关卡自测，两个都通过再返回。不要改 docs/、tools/ 和 unity-probe/。",
  );
  for (let round = 0; round < 4; round++) {
    const gate = await runGate("compile");
    if (gate.exitCode === 0) break;
    base = await builder.ask<UnityBaseOut>(
      `编译没通过。包装脚本的结论：\n${gateLine(gate)}\n完整日志在它给出的路径里，用 Read 工具读。修到编译通过，再返回完整的结果。`,
    );
  }
  phase("试翻一页并请独立的人看卷页效果");
  const curlReviewer = agent("卷页审图员", "你是动画审稿人，专看翻页的手感对不对。" + NO_WAIT);
  let shots = await runGate("playmode", ["-Graphics", "-TestFilter", "Mark8Comic.Tests.PlayMode.PageTurnCaptureTests.CaptureTurn"]);
  let curl = await curlReviewer.ask<UiReviewOut>(
    "用 Read 工具按文件名顺序打开 Unity/Logs/capture/ 下的全部截图（如果没有截图，就说明带画面的测试没跑成）。" +
    "这是一次向后翻页的连续画面，屏幕上只应看到漫画页那一半。检查：翻页是不是从右下角掀起的纸面卷曲，有没有露出书本的左半边；" +
    "纸的背面有没有穿帮；翻页前后看到的页对不对得上；像素图有没有被模糊。只报必须改的问题，每条指明截图文件和位置。不要修改任何文件。",
  );
  for (let round = 0; round < 2 && (shots.exitCode !== 0 || !curl.approved); round++) {
    await builder.ask<FixOut>(
      `卷页这一关没过。带画面的测试结果：${shots.exitCode === 0 ? "通过" : "失败"}；审图意见：${JSON.stringify(curl.issues)}。` +
        "请修好单页版式、卷页适配层或截图测试，文件位置不变。",
    );
    shots = await runGate("playmode", ["-Graphics", "-TestFilter", "Mark8Comic.Tests.PlayMode.PageTurnCaptureTests.CaptureTurn"]);
    curl = await curlReviewer.ask<UiReviewOut>("工程搭建员已修改并重新截了图，截图目录不变。请复查：原来的问题是否解决，有没有新问题。");
  }
  if (shots.exitCode === 0 && curl.approved) verified.push("带画面的 PlayMode 测试截取了一次完整翻页，审图员看过截图");
  else note("Unity/Logs/capture", "卷页效果没过审", JSON.stringify(curl.issues));
  return base;
});

await Promise.all([researchTrack, styleTrack, unityBaseTrack]);

// ---------- 第二段：模拟器、剧本、绘制、Unity 界面 ----------
const programTrack = future(async () => {
  const research = await researchTrack;
  phase("制作 8008 模拟器、汇编器和终章程序");
  const emulator = agent("模拟器工程师", "你写过的 CPU 模拟器讲周期精确，测试写得比代码还细。" + NO_WAIT);
  let core = await emulator.ask<CoreOut>(
    `先读 docs/brief.md（第 0、3、7、8、9 节）和 docs/json-schemas.md 第 4 节。史实在 ${research.facts.path}，笔记在 ${research.notes}；` +
    "其中主题为 cpu_8008_tty 的条目讲 Mark-8 的电传接口、时钟和端口。没核实的数据不要写成定论，留给 program.json 的 target 参数化。\n" +
    "在 Unity/Assets/Scripts/Core/ 下实现，不引用 UnityEngine：\n" +
    "1. Intel8008/Cpu8008.cs：完整的 8008 指令集。寄存器 A、B、C、D、E、H、L，标志 C、P、S、Z，14 位程序计数器，8 级栈，复位后从 0 号地址开始。每执行一条指令返回它消耗的周期数，周期数按 Intel 手册。\n" +
    "2. Intel8008/Machine.cs：最多 16 KB 内存，8 个输入端口、8 个输出端口，累计周期数。每次写输出端口，把端口、值、当时的周期数交给订阅者。\n" +
    "3. Intel8008/Teletype.cs：串行接收模型。监测指定端口的指定位，空闲电平和波特率由构造参数给出；按周期数换算时间，检测到起始位后在每一位的中点采样，" +
    "按 1 个起始位、8 个数据位、2 个停止位解出字符，累积到 Output；帧错误要记录。\n" +
    "4. 测试工程 core.tests/Mark8Comic.Core.Tests.csproj：net10.0 的控制台程序，把 Unity/Assets/Scripts/Core 下的全部 .cs 编译进来，不引用任何 NuGet 包。" +
    "约定一个 CoreTestAttribute，Program.cs 用反射找出全部标了它的测试方法逐个运行，有失败就退出码非 0。别人以后只往 core.tests 里加文件，不改 Program.cs。\n" +
    "5. 测试：每类指令至少一个用例，结果和周期数都要断言；Teletype 用手工构造的位流验证；再做一个端到端用例，把一串字符按 110 波特逐位写到端口上，由 Teletype 解回来。\n" +
    "用 dotnet run --project core.tests/Mark8Comic.Core.Tests.csproj 自测。返回 coreDir、testProject、done、notDone。",
  );
  let tests = await runDotnet(core.testProject);
  for (let round = 0; round < 2 && tests.exitCode !== 0; round++) {
    core = await emulator.ask<CoreOut>(`核心测试没通过，输出如下：\n${outputOf(tests)}\n请修到通过。`);
    tests = await runDotnet(core.testProject);
  }
  const assembler = agent("汇编器工程师", "你写过多个交叉汇编器，对操作码表较真。" + NO_WAIT);
  let asm = await assembler.ask<CoreOut>(
    `在 Unity/Assets/Scripts/Core/Assembler/Assembler8008.cs 里实现 Intel 8008 汇编器，不引用 UnityEngine：全部助记符和操作数形式、标号（支持前向引用）、ORG、EQU、DB、DW，` +
    "十进制、十六进制、八进制和字符字面量，注释。输入是逐行源码，输出是字节、起始地址和一份带地址的清单；有错误时逐条报告行号和原因。" +
    "测试工程已经有了：${core.testProject}。往 core.tests 里加用例：每条指令的编码对照 Intel 8008 手册的操作码表（表写进测试里并注明出处），标号的前向和后向引用各一例。" +
    "用 dotnet run --project ${core.testProject} 自测。只加文件，不改别人的文件。返回 coreDir、testProject、done、notDone。",
  );
  tests = await runDotnet(core.testProject);
  for (let round = 0; round < 2 && tests.exitCode !== 0; round++) {
    asm = await assembler.ask<CoreOut>(`核心测试没通过，输出如下：\n${outputOf(tests)}\n属于汇编器的部分请修到通过。`);
    tests = await runDotnet(core.testProject);
  }
  const isaReviewer = agent("指令集核对员", "你核对指令集时只认 Intel 的手册，逐项对照，不凭记忆。" + NO_WAIT);
  let isa = await isaReviewer.ask<IsaReviewOut>(
    `权威依据是 Intel 8008 的手册。${research.notes} 和 ${research.facts.path} 里有用处的链接；都打不开就自己找一份 Intel 的手册或同等可靠的资料，并注明是哪一份。\n` +
    "核对两件事：\n1. Unity/Assets/Scripts/Core/Intel8008/ 的指令解码与执行：操作码、操作数、影响的标志、周期数，逐类和手册对照。\n" +
    `2. Unity/Assets/Scripts/Core/Assembler/ 的编码表，以及 core.tests 里那张表。自己跑一遍 dotnet run --project ${core.testProject}。\n` +
    "只报必须改的错，每条指明文件、指令或用例，以及手册上的正确值。不要修改文件。",
  );
  for (let round = 0; round < 2 && !isa.approved; round++) {
    const issues = JSON.stringify(isa.issues);
    await emulator.ask<FixOut>(`指令集核对员发现以下问题，其中属于模拟器的请修，并保持核心测试通过：${issues}`);
    await assembler.ask<FixOut>(`指令集核对员发现以下问题，其中属于汇编器的请修，并保持核心测试通过：${issues}`);
    tests = await runDotnet(core.testProject);
    isa = await isaReviewer.ask<IsaReviewOut>("两位工程师已按你的意见修改。请复查：原来提的问题是否解决，有没有改出新问题。");
  }
  if (isa.approved) verified.push("指令集核对员对照 Intel 8008 手册复核了模拟器和汇编器");
  else note("Unity/Assets/Scripts/Core", "指令集复核后仍有问题", JSON.stringify(isa.issues), "high");
  const designer = agent("终章程序设计师", "你懂 8008 汇编，也懂怎样把一个程序拆成让新手一步步拼出来的槽位。" + NO_WAIT);
  let program = await designer.ask<ProgramOut>(
    `先读 docs/json-schemas.md 第 4 节和 docs/brief.md（第 2、3、7 节）。终章要让玩家逐行拼出一个程序，在 Mark-8 上让电传打出 HELLO WORLD。\n` +
    "1. 写 program/program.json：target 用 research/facts.json 里已核实的数值，没核实的取合理值并在条目里说明；given 里放电传输出子程序和必要的初始化，写清为什么已经给好；" +
    "slots 设计 6 到 10 个，由易到难：装累加器、取字符的地址、调用输出子程序、循环、判断结束、停机。每个槽位一个正确选项，外加 1 到 2 个有教学价值的错误选项，why 里写电传上会看到什么。\n" +
    `2. 在 core.tests 里加一个用例文件：从工程目录向上找到 program/program.json，把 given 和各槽位的选项交给汇编器；全部选对时运行模拟器，断言 Teletype 的 Output 等于 successOutput；` +
    "再逐个槽位换成错误选项，断言 Output 不等于 successOutput。\n" +
    `3. 用 dotnet run --project ${core.testProject} 跑通。跑不通就调整槽位的划分或选项，不要为了让用例通过去改模拟器。\n` +
    "返回 program.json 的路径、槽位数、全选对时电传实际打出的内容。",
  );
  tests = await runDotnet(core.testProject);
  for (let round = 0; round < 2 && tests.exitCode !== 0; round++) {
    program = await designer.ask<ProgramOut>(`终章程序的用例没通过，输出如下：\n${outputOf(tests)}\n请调整 program.json 或用例，直到通过。`);
    tests = await runDotnet(core.testProject);
  }
  if (tests.exitCode === 0) verified.push("dotnet 核心测试：全选对时模拟器驱动的电传打出 HELLO WORLD，任一槽位选错都打不出");
  else note("program/program.json", "终章程序的模拟器用例没通过", outputOf(tests), "high");
  return { testProject: core.testProject, program };
});

const scriptTrack = future(async () => {
  const style = await styleTrack;
  await Promise.all([researchTrack, programTrack]);
  phase("写分镜剧本并请没看过的人审读");
  const proposals = await Promise.all(
    [1, 2, 3].map((k) =>
      agent(`编剧提案·${k}`, "你是交互叙事编剧，擅长把技术知识揉进有起伏的故事里。" + NO_WAIT).ask<ProposalOut>(
        `先读 docs/brief.md（第 0、2、3、11 节）、${style.guidePath}（版式、景别、表情、姿势的词表）、research/facts.md 和 program/program.json。\n` +
        "为这部交互式漫画提一个分镜剧本方案。故事骨架、主角、规模都在 brief 里，不能改。你可以发挥的是：每幕的具体桥段，配角（不超过 3 个，都有名字和作用），" +
        "8 到 10 个互动节点各自考什么，选错后的岔子，知识卡的选题。\n" +
        "要求：起承转合完整；第四幕的高潮是终章的编程节点，全剧只有这一个 code 类型的节点，内容来自 program.json 的槽位；每个节点的正确答案都能在 facts.md 里找到依据；零基础的读者读得下去。" +
        "返回提案名、一句话立意、四幕梗概、配角清单、每个节点的说明。",
      ),
    ),
  );
  const pick = await agent("剧本主编", "你是剧本主编，判断力来自读者视角。" + NO_WAIT).ask<PickOut>(
    `读 docs/brief.md 第 2、3 节，再读这三份提案：${JSON.stringify(proposals)}。\n` +
    "选一份最适合做成“零基础读者能读完、起承转合完整、每个节点都考在点子上”的方案。标准是：知识讲得准而且顺，岔子页有戏剧性，配角少而有用，终章的编程节点铺垫得足。返回选中的序号和理由。",
  );
  const chosen = pick.index >= 0 && pick.index < proposals.length ? proposals[pick.index] : proposals[0];
  log(`剧本采用提案「${chosen.title}」`);
  const writer = agent("编剧", "你是这部漫画的编剧，写的分镜别人照着就能画。" + NO_WAIT);
  let script = await writer.ask<ScriptOut>(
    `你负责写这部漫画的完整分镜剧本。采用的是这份方案：${JSON.stringify(chosen)}。主编的理由：${pick.reason}。\n` +
    "先读 docs/brief.md 全文、docs/json-schemas.md 第 1 节、research/facts.md、style/STYLE.md、program/program.json。\n" +
    "写出 story/story.json：逐页、逐格的分镜。每一格的 picture 是给画师的两三句画面描述（构图、谁在做什么、视线里有什么）；texts 是原样画进图里的对白、旁白、音效字。节点、知识卡、结局、尾声都按 schema。\n" +
    "硬性要求：brief 第 2、3、11 节的全部约束；标“史实”的知识卡只能引用 status 为 verified 的事实；台词和旁白里出现的每个数字、型号、价格都要能在 facts.md 里找到依据；" +
    "终章的内容和 program.json 的槽位一一对应。\n" +
    "写完运行 zcode-python -B -X utf8 tools/check_story.py story/story.json，把报出的问题全部改掉。返回 story.json 的路径和页数、格数、节点数。",
  );
  let gate = await runPy(["tools/check_story.py", "story/story.json"]);
  for (let round = 0; round < 4 && gate.exitCode !== 0; round++) {
    script = await writer.ask<ScriptOut>(`剧本的自动检查没通过：\n${outputOf(gate)}\n请改到通过，再返回完整的结果。`);
    gate = await runPy(["tools/check_story.py", "story/story.json"]);
  }
  if (gate.exitCode === 0) verified.push(`zcode-python tools/check_story.py：剧本结构检查通过（${script.pageCount} 页，${script.panelCount} 格，${script.nodeCount} 个节点）`);
  else note("story/story.json", "剧本没通过结构检查", outputOf(gate), "high");
  const reviewer = agent("剧本审读员", "你是剧本审读员，挑毛病不手软。" + NO_WAIT);
  let review = await reviewer.ask<ScriptReviewOut>(
    "你没有参与写作，只读不改。读 story/story.json、docs/brief.md（第 2、3、11 节）、research/facts.md、program/program.json、style/STYLE.md。逐项挑毛病：\n" +
    "- 起承转合是否完整，第四幕的高潮是不是编程节点、铺垫够不够。\n" +
    "- 每个节点：选项是不是真有区别（剧情类）或真有对错（知识类）；正确答案对照 facts.md 对不对；岔子页讲没讲清为什么错、能不能回到选项。\n" +
    "- 零基础读者：术语第一次出现前有没有解释；知识卡的 short 是否一句话讲明白，long 是否讲透。\n" +
    "- 所有数字、型号、价格有没有依据；有没有用到 disputed 的事实。\n" +
    "- 画面描述可不可画：用到的角色、场景、道具在 style/style.json、style/props.json、style/scenes.json 里有没有（没有的列出来，美术会补）；一格里有没有塞太多东西或太多字。\n" +
    "- 对白长度是否在 limits 内。\n只报必须改的问题，每条指明页、格、节点或卡片的 id。",
  );
  for (let round = 0; round < 3 && !review.approved; round++) {
    await writer.ask<FixOut>(
      `审读员对剧本提出以下必须改的问题：${JSON.stringify(review.issues)}。逐条解决后，重新运行 tools/check_story.py 保证仍然通过。`,
    );
    gate = await runPy(["tools/check_story.py", "story/story.json"]);
    if (gate.exitCode !== 0) await writer.ask<FixOut>(`改动后结构检查没过：\n${outputOf(gate)}\n请修到通过。`);
    review = await reviewer.ask<ScriptReviewOut>("编剧已按你的意见修改了 story.json。请复查：原来提的问题是否解决，有没有改出新问题。");
  }
  if (!review.approved) note("story/story.json", "剧本审读后仍有问题", JSON.stringify(review.issues));
  const fresh = await agent("独立评审员·剧本", "你是独立评审员，之前没人跟你说过这个剧本的事。" + NO_WAIT).ask<ScriptReviewOut>(
    "用 docs/brief.md 第 2、3 节作标准，通读 story/story.json，然后回答：一个零基础的读者从头读到结局，哪里会看不懂，哪里会觉得假，哪里会卡住？只报必须改的问题，每条指明 id。不要修改文件。",
  );
  let final = fresh;
  for (let round = 0; round < 2 && !final.approved; round++) {
    await writer.ask<FixOut>(
      `独立评审员读了剧本，提出这些必须改的问题：${JSON.stringify(final.issues)}。逐条解决后，重新运行 tools/check_story.py 保证仍然通过。`,
    );
    final = await agent(`独立评审员·剧本·复查${round + 1}`, "你是独立评审员，之前没人跟你说过这个剧本的事。" + NO_WAIT).ask<ScriptReviewOut>(
      "用 docs/brief.md 第 2、3 节作标准，通读 story/story.json。编剧按上一轮意见改过了。现在还有哪里会让零基础读者看不懂、觉得假、卡住？只报必须改的问题，每条指明 id。不要修改文件。",
    );
  }
  if (!final.approved) note("story/story.json", "独立评审后剧本仍有问题", JSON.stringify(final.issues));
  const built = await runPy(["tools/build_review.py", "script"]);
  try {
    await artifact.file("review-script", "review/01-script.html", { title: "审稿页：分镜剧本" });
  } catch (error) {
    note("review/01-script.html", "剧本审稿页没能发布", `${built.exitCode}：${String(error)}`);
  }
  const loaded = JSON.parse(await files.read("story/story.json")) as StoryJson;
  log(`剧本：${loaded.acts.length} 幕，共 ${script.panelCount} 格，${script.nodeCount} 个互动节点`);
  return { story: loaded };
});

function pageAsk(w: PageWorker): string {
  return (
    `你负责第 ${w.actName} 幕的 ${w.id} 页。先读 docs/brief.md 第 4 节、style/STYLE.md 全文（尤其是画师须知）、tools/pixelkit.md，再读 story/story.json 里的 ${w.id}。\n` +
    `用 style/ 下的设定图和 pixelkit 写绘图脚本 pages/src/${w.act}/${w.id}.py，运行它生成 pages/${w.act}/${w.id}.png：按版式排格，按每格的 picture 摆人物、场景、道具，再画气泡和文字。` +
    "文字必须原样使用 texts 里的内容，一个字都不改。\n" +
    `生成后自检：zcode-python -B -X utf8 tools/check_page.py pages/${w.act}/${w.id}.png --page ${w.id}，有问题就改到通过。然后用 Read 工具打开图，确认每格画的是不是剧本描述的内容，字清不清楚。\n` +
    "不要手工改 PNG，不要用调色板以外的颜色。返回页图的路径和绘图脚本的路径。"
  );
}
async function drawAndReview(w: PageWorker): Promise<void> {
  pageStatus(w, "绘制中", "");
  let out = await w.artist.ask<PageOut>(pageAsk(w));
  for (let round = 0; round < 2; round++) {
    const check = await runPy(["tools/check_page.py", out.png, "--page", w.id]);
    if (check.exitCode === 0) break;
    pageStatus(w, "需修改", "自动检查没过");
    out = await w.artist.ask<PageOut>(
      `页图的自动检查没通过：\n${outputOf(check)}\n请修改绘图脚本并重新生成，改到检查通过，再返回页图和脚本的路径。`,
    );
  }
  pageStatus(w, "画完待审图", "");
  let review = await w.reviewer.ask<PageReviewOut>(
    `用 Read 工具打开 ${out.png}，对照 story/story.json 里的 ${w.id}、style/STYLE.md 和 style/cast 里的设定图。逐项检查，只报必须改的：` +
    "格数和版式对不对；每格画的是不是 picture 描述的内容；人物是不是和设定图同一个角色（发型、衣着、配色），姿势和表情对不对；道具对不对（芯片是不是 18 脚双列直插，电传的样子）；" +
    "文字和 texts 是否逐字一致，清不清楚，有没有溢出气泡；有没有明显画坏的地方（穿模、悬空、遮住文字）。每条问题指明格号。",
  );
  for (let round = 0; round < 2 && !review.approved; round++) {
    pageStatus(w, "需修改", `审图意见 ${review.issues.length} 条`);
    await w.artist.ask<FixOut>(
      `审图员对 ${w.id} 提出以下必须修改的问题：${JSON.stringify(review.issues, null, 1)}。逐条解决：改绘图脚本，重新生成页图，并用 tools/check_page.py 自检。`,
    );
    const check = await runPy(["tools/check_page.py", out.png, "--page", w.id]);
    if (check.exitCode !== 0) await w.artist.ask<FixOut>(`改完后自动检查没过：\n${outputOf(check)}\n请修到通过。`);
    review = await w.reviewer.ask<PageReviewOut>(
      `画师已按你的意见修改了 ${w.id}，文件路径不变。请重新打开图复查：原来提的问题是否解决，有没有改出新问题。只报仍然存在或新出现的问题。`,
    );
  }
  pageStatus(w, review.approved ? "审图通过" : "需修改", review.approved ? "" : `复审后仍有 ${review.issues.length} 条意见`);
  if (!review.approved) note(`pages/${w.act}/${w.id}.png`, `${w.id} 复审后仍有审图意见`, JSON.stringify(review.issues));
}

const artTrack = future(async () => {
  const script = await scriptTrack;
  phase("补齐剧本需要的角色、场景和道具设定");
  const cast = await artDirector.ask<StyleOut>(
    "剧本已经定稿：story/story.json。先读 docs/brief.md 第 4 节，再通读剧本，列出它用到、但 style/style.json 里还没有的角色、场景、道具。" +
    "为它们补设定：配角每人一张设定图（按剧本的实际需要，至少正面和侧面、4 种表情）；缺的场景和道具各画一张。全部用脚本生成（style/src/ 下），P 模式，只用调色板。" +
    "把 style/props.json 和 style/scenes.json 合并进 style/style.json，再把新角色也登记进去；在 STYLE.md 里给每个新角色写一句辨识特征。画完用 Read 工具看。" +
    "返回新增或更新的设定图路径。",
  );
  let sheets = await lookReviewer.ask<LookReviewOut>(
    `用 Read 工具逐张打开这些新画的设定图：${JSON.stringify(cast.sheets)}，再对照 story/story.json。检查同一个角色是不是和主角区分得开、各朝向是不是同一个人、画风和主角的设定图是否一致。` +
    "只报必须改的问题，每条指明文件和位置。不要修改文件。",
  );
  for (let round = 0; round < 1 && !sheets.approved; round++) {
    await artDirector.ask<FixOut>(`审图员对新设定图提出这些问题：${JSON.stringify(sheets.issues)}。请修改，路径不变。`);
    sheets = await lookReviewer.ask<LookReviewOut>("美术指导已修改，路径不变。请复查。");
  }
  story = script.story;
  pageWorkers = [];
  for (const act of story.acts) {
    for (const id of act.pages) {
      pageWorkers.push({ id, act: act.id, actName: act.name, artist: agent(`画师·${id}`, ARTIST), reviewer: agent(`审图员·${id}`, PAGE_REVIEWER) });
    }
  }
  log(`开始绘制：共 ${pageWorkers.length} 页`);
  phase("试画第一页并把经验写进画风说明");
  const pilot = pageWorkers[0];
  let pilotProblems: string[] = [];
  try {
    await drawAndReview(pilot);
  } catch (error) {
    pilotProblems = [String(error)];
    note(`pages/${pilot.act}/${pilot.id}.png`, "试画第一页时出了错", String(error), "high");
  }
  await artDirector.ask<FixOut>(
    `第一页 ${pilot.id} 已经试画过。请打开 pages/${pilot.act}/${pilot.id}.png 和它的绘图脚本 pages/src/${pilot.act}/${pilot.id}.py，` +
    `把接下来十几位画师会踩的坑写进 style/STYLE.md 的“画师须知”：素材怎么取用、气泡摆在哪、字怎么排才不溢出、哪些格容易画坏、检查脚本常报什么。${pilotProblems.length > 0 ? `试画时出的错：${JSON.stringify(pilotProblems)}` : ""}`,
  );
  phase("并行绘制全部页面并逐页审图");
  await Promise.all(
    pageWorkers.slice(1).map(async (w) => {
      try {
        await drawAndReview(w);
      } catch (error) {
        pageStatus(w, "需修改", "绘制过程中断");
        note(`pages/${w.act}/${w.id}.png`, `${w.id} 绘制过程中断`, String(error), "high");
      }
    }),
  );
  phase("逐幕检查画风与情节是否连贯");
  for (let index = 0; index < story.acts.length; index++) {
    const act = story.acts[index];
    const workers = pageWorkers.filter((w) => w.act === act.id);
    if (workers.length === 0) continue;
    const paths = workers.map((w) => `pages/${w.act}/${w.id}.png`).join("、");
    const continuity = agent(`幕内审图员·${act.name}`, "你是漫画的连载审稿员，专看跨页的连贯。" + NO_WAIT);
    let verdict = await continuity.ask<ActReviewOut>(
      `按顺序用 Read 工具打开第 ${act.name} 幕的全部页图：${paths}。对照 story/story.json 里这一幕。看跨页的问题，只报必须改的：` +
      "同一个角色的外形和配色在各页是否一致；同一场景在不同页里对不对得上（时间、光线、摆放）；剧情动作能不能从上一页接下一页；阅读顺序清不清楚。每条指明页号。",
    );
    for (let round = 0; round < 2 && !verdict.approved; round++) {
      const routing = await continuity.ask<RoutingOut>(
        `把下面这些对第 ${act.name} 幕的修改意见逐条落到页上；不属于某一页的整幕问题，pageId 填 act。返回每条的 pageId 和原话。意见：${JSON.stringify(verdict.issues)}`,
      );
      const targets = routing.items.filter((item) => item.pageId !== "act");
      for (const item of targets) {
        const worker = pageWorkers.find((w) => w.id === item.pageId);
        if (worker !== undefined) {
          await worker.artist.ask<FixOut>(
            `本幕审图员的意见：${item.comment}\n请修改 pages/${worker.act}/${worker.id}.png 对应的绘图脚本并重新生成，用 tools/check_page.py 自检。`,
          );
        }
      }
      await Promise.all(
        targets.map(async (item) => {
          const worker = pageWorkers.find((w) => w.id === item.pageId);
          if (worker === undefined) return;
          const check = await runPy(["tools/check_page.py", `pages/${worker.act}/${worker.id}.png`, "--page", worker.id]);
          if (check.exitCode !== 0) await worker.artist.ask<FixOut>(`修改后自动检查没过：\n${outputOf(check)}\n请修到通过。`);
        }),
      );
      verdict = await continuity.ask<ActReviewOut>(`画师已按意见修改第 ${act.name} 幕，页图路径不变。请重新按顺序打开复查。只报仍然存在或新出现的问题。`);
    }
    if (!verdict.approved) note(`pages/${act.id}`, `第 ${act.name} 幕连贯性复审后仍有问题`, JSON.stringify(verdict.issues));
  }
  await runPy(["tools/build_review.py", "act", "1"]);
  await runPy(["tools/build_review.py", "act", "2"]);
  await runPy(["tools/build_review.py", "act", "3"]);
  await runPy(["tools/build_review.py", "act", "4"]);
});

const uiTrack = future(async () => {
  const base = await unityBaseTrack;
  await programTrack;
  await scriptTrack;
  phase("制作漫画页面管理器、界面小组件和音效");
  const engine = agent("剧情引擎工程师", "你写 UGUI 的流程代码，逻辑和界面分得干净。" + NO_WAIT);
  let eng = await engine.ask<EngineOut>(
    "先读 docs/brief.md（第 0、3、5、7、8、9 节）和 docs/json-schemas.md（第 1、6 节）。工程骨架、程序集和 TurnPageBook 已经搭好，见 Unity/Assets/Scripts/。" +
    "不要改 ThirdParty/，也不要改 Core/Intel8008 和 Core/Assembler。\n" +
    "1. Core/Story/：剧本的数据模型（和 story.json 一一对应）、分支逻辑 StoryFlow（给定当前页和选项算出下一页；处理岔子页回到节点、marks、知识卡解锁、尾声的选择）、存档模型。" +
    "JSON 到数据模型的转换放在 Runtime，用 Newtonsoft；Core 里不出现 JSON 库。\n" +
    "2. core.tests 里加分支逻辑的用例：读 story/story.json（剧本现在可能还没写完，等它出现；在此之前用一份按 schema 写的最小样例放在 core.tests/sample-story.json，" +
    "样例要覆盖剧情节点、知识节点的软反馈、code 节点和尾声），穷举全部路径，断言每条路径都到达结局、岔子页会回到节点。\n" +
    "3. Runtime/ComicPageManager：基于 UGUI 的页面管理器，实现 brief 第 5 节的全部事件，驱动 TurnPageBook 翻页，从 Resources/Pages/ 加载页图；进入节点时抛 ChoicePresented，把选项交给选项面板；" +
    "收到选项面板的选中后交给 StoryFlow 决定去向。\n" +
    "4. Runtime/SaveService：按 schema 第 6 节读写 JSON，路径是 Application.persistentDataPath/mark8comic/save.json。\n" +
    "5. 输入：brief 第 5 节的按键全部接上。界面先用最简单的占位（纯色的 UGUI 按钮）。\n" +
    "6. 把小组件要实现的接口定义好：选项面板、知识卡弹层、章节选择、菜单、结局页。每个接口只暴露必要的事件和刷新方法，写进 Unity/Assets/Scripts/Runtime/Widgets/README.md。\n" +
    "7. PlayMode 测试 Mark8Comic.Tests.PlayMode.ScreenCaptureTests.CaptureScreens：带画面把关键画面各截一张图到 Unity/Logs/screens/（标题、一页漫画、卷页到一半、选项面板、知识卡弹层）。" +
    "用 tools/unity_gate.ps1 的 compile、tests、playmode 关卡自测；EditMode 测试至少覆盖 StoryLoader 和 StoryFlow。返回 done 和 notDone。",
  );
  const sound = agent("音效师", "你用代码合成音效，靠波形和频谱的数字来调音。" + NO_WAIT);
  const painter = agent("界面画师", "你是像素画师，专画界面元素。" + NO_WAIT);
  const [sfx, sprites] = await Promise.all([
    sound.ask<SfxOut>(
      "先读 docs/brief.md 第 5 节和 docs/json-schemas.md 第 5 节。tools/synth_sfx.py 已经有了骨架，运行并调校它（可以改合成部分），用 numpy 合成 7 种音效：翻页、按钮点击、电传逐字打印、答错提示、答对提示、收集知识卡、通关。" +
      "每种写清合成的思路（比如翻页是带通滤波的噪声加短促的包络），用 tools/check_sfx.py 自检。sfx.json 的 event 字段填 brief 第 5 节的事件名。" +
      "返回 sfx.json 的路径和生成的文件列表。",
    ),
    painter.ask<SpriteOut>(
      `先读 docs/brief.md 第 4、5 节、style/STYLE.md、tools/pixelkit.md。界面小组件需要这些贴图：${JSON.stringify(base.sprites)}。` +
      "用 Pillow 按画风画出每一张，P 模式，只用调色板的颜色，按钮要有普通、悬停、按下三种状态各存一张，放到 Unity/Assets/Resources/UI/，由脚本生成（脚本放 style/src/ui.py）。" +
      "按钮上不画文字，文字由小组件用单独的贴图叠上去；标题和四个章节名（story.json 里 acts 的 name）要画成贴图。返回贴图的路径。",
    ),
  ]);
  let sfxGate = await runPy(["tools/check_sfx.py"]);
  for (let round = 0; round < 2 && sfxGate.exitCode !== 0; round++) {
    await sound.ask<FixOut>(`音效检查没过：\n${outputOf(sfxGate)}\n请修到通过。`);
    sfxGate = await runPy(["tools/check_sfx.py"]);
  }
  const widgets = await agent("界面小组件工程师", "你写 UGUI 的小组件，每个组件只做一件事。" + NO_WAIT).ask<EngineOut>(
    "先读 docs/brief.md 第 5 节和 Unity/Assets/Scripts/Runtime/Widgets/README.md（接口约定）。实现这些小组件，每个一个文件，放在 Runtime/Widgets/ 下，只暴露接口约定的事件和刷新方法：" +
    "选项面板（显示节点的问题和选项，数字键 1 到 4 等价于点击）、知识卡弹层（先显示 short，点开看 long，标出 tag）、章节选择（只列已经到达的幕）、菜单（继续、章节、重新开始、退出）、结局页（尾声文字）。" +
    "贴图在 Unity/Assets/Resources/UI/，固定文字用贴图，其余文字用系统动态字体。不要在小组件里做剧情逻辑。用 tools/unity_gate.ps1 的 compile 关卡自测。返回 done 和 notDone。",
  );
  eng = await engine.ask<EngineOut>(
    "小组件已经实现，见 Runtime/Widgets/。把它们接进 ComicPageManager 和主场景：选项面板的选中回到流程；知识卡解锁时弹出；章节选择和菜单。" +
    "新建 Runtime/AudioService，按 sfx/sfx.json 的 event 字段订阅对应的事件，播放 Resources/Sfx/ 下的 wav。" +
    "从 StreamingAssets 加载 story.json 和 program.json（文件可能还没有，找不到时要有兜底）。" +
    "补齐 PlayMode 测试：从首页走到一次选项，选错，看完岔子页回到选项，选对，各事件各触发一次。用 compile、tests、playmode 关卡自测。返回 done 和 notDone。",
  );
  phase("制作终章的编程面板");
  const panel = await agent("终章面板工程师", "你写教学用的编程界面，玩家拼错一行也要看得懂为什么。" + NO_WAIT).ask<EngineOut>(
    "先读 docs/brief.md 第 0、3、5、7 节、docs/json-schemas.md 第 4 节、program/program.json，以及 Core 里的汇编器和模拟器。实现终章的编程面板（Runtime/Widgets/ 下 CodePanel 和电传纸带面板 TtyPaperPanel）：" +
    "进入 code 节点后，逐个槽位显示目标（goal）和选项（asm 的源码行）；玩家选定一行就固定下来，并抛 CodeSlotChosen。全部选完后点运行：把 given 加各槽位选中的行交给汇编器，汇编失败就把出错的行显示出来；" +
    "汇编成功就在模拟器上运行，电传纸带面板按 Teletype 解出的顺序逐字打出，每打一个字抛 TeletypeCharPrinted。运行结束抛 ProgramRunFinished，输出等于 successOutput 才算通关，抛 FreeModeUnlocked 后进入 leadsTo。" +
    "通关后解锁自由编写：一个可编辑的文本框（系统等宽动态字体）、运行按钮，以及一个把正确答案填进去的按钮。汇编器或模拟器缺功能时可以改 Core 里对应的文件，但必须保持核心测试通过。" +
    "写 EditMode 测试：全选对时输出等于 successOutput。在 ScreenCaptureTests 里加终章编程面板和电传打出 HELLO WORLD 的截图。用 compile、tests、playmode 关卡自测。返回 done 和 notDone。",
  );
  const undone = [...eng.notDone, ...panel.notDone];
  if (undone.length > 0) note("Unity/Assets/Scripts", "Unity 界面有没做完的部分", JSON.stringify(undone));
});

await Promise.all([programTrack, scriptTrack, artTrack, uiTrack]);
const coreTests = (await programTrack).testProject;

// ---------- 第三段：集成、测试、打包 ----------
phase("把素材装进 Unity 工程并编译");
let exported = await runPy(["tools/export_unity.py"]);
for (let round = 0; round < 2 && exported.exitCode !== 0; round++) {
  await toolsmith.ask<FixOut>(`导出脚本 tools/export_unity.py 运行失败：\n${outputOf(exported)}\n请修好它。`);
  exported = await runPy(["tools/export_unity.py"]);
}
if (exported.exitCode === 0) verified.push(`zcode-python tools/export_unity.py：素材导出完成，${tail(exported.stdout, 300)}`);
else note("tools/export_unity.py", "素材没能导出进 Unity 工程", outputOf(exported), "high");
let compile = await runGate("compile");
for (let round = 0; round < 4 && compile.exitCode !== 0; round++) {
  await integrator.ask<FixOut>(FIX_GATE("Unity 工程编译", compile));
  compile = await runGate("compile");
}
if (compile.exitCode === 0) verified.push("powershell tools/unity_gate.ps1 -Mode compile：装完素材后 Unity 工程编译通过");
else notCovered.push("Unity 工程没能在四轮自动修复内编译通过，后面的关卡都会受影响");

phase("跑 Unity 里的自动测试");
let core = await runDotnet(coreTests);
let edit = await runGate("tests");
for (let round = 0; round < 4 && (edit.exitCode !== 0 || core.exitCode !== 0); round++) {
  await integrator.ask<FixOut>(`有测试没过。\n核心测试：\n${outputOf(core)}\nUnity 的 EditMode 测试：\n${gateLine(edit)}\n修到都通过。`);
  core = await runDotnet(coreTests);
  edit = await runGate("tests");
}
let play = await runGate("playmode");
for (let round = 0; round < 4 && play.exitCode !== 0; round++) {
  await integrator.ask<FixOut>(FIX_GATE("Unity 的 PlayMode 测试", play));
  play = await runGate("playmode");
}
const editOk = edit.exitCode === 0 && core.exitCode === 0;
if (editOk) verified.push("dotnet 核心测试和 Unity 的 EditMode 测试通过");
else notCovered.push("核心测试或 EditMode 测试没能全部通过");
if (play.exitCode === 0) verified.push("powershell tools/unity_gate.ps1 -Mode playmode：Unity 的 PlayMode 测试通过");
else notCovered.push("PlayMode 测试没能全部通过");

phase("截取画面并请独立的人审图");
const uiReviewer = agent("界面审图员", "你是游戏界面的审稿人，只看截图挑毛病，不改文件。" + NO_WAIT);
let screens = await runGate("playmode", ["-Graphics", "-TestFilter", "Mark8Comic.Tests.PlayMode.ScreenCaptureTests.CaptureScreens"]);
let ui = await uiReviewer.ask<UiReviewOut>(
  "用 Read 工具逐张打开 Unity/Logs/screens/ 下的截图（没有截图就说明带画面的测试没跑成），再对照 story/story.json 和 docs/brief.md 第 4、5 节。" +
  "只报必须改的问题：页面是否居中、比例是不是 3:4、有没有被裁切或变形；像素图有没有被模糊；文字清不清楚、有没有被挡住；选项面板有没有挡住当前页的关键内容；" +
  "卷页时有没有露出书本的左半边，纸的背面有没有穿帮；整体配色统不统一。每条指明截图文件和位置。",
);
for (let round = 0; round < 2 && (screens.exitCode !== 0 || !ui.approved); round++) {
  await integrator.ask<FixOut>(`界面这一关没过。截图测试的结论：\n${gateLine(screens)}\n审图意见：${JSON.stringify(ui.issues)}\n请修好界面或截图测试。`);
  screens = await runGate("playmode", ["-Graphics", "-TestFilter", "Mark8Comic.Tests.PlayMode.ScreenCaptureTests.CaptureScreens"]);
  ui = await uiReviewer.ask<UiReviewOut>("集成工程师已修改并重新截图，目录不变。请复查：原来的问题是否解决，有没有新问题。");
}
if (screens.exitCode === 0 && ui.approved) verified.push("关键画面截图经界面审图员看过");
else note("Unity/Logs/screens", "界面截图审图后仍有问题", JSON.stringify(ui.issues));

phase("打包 Windows 可执行版");
let build = await runGate("build", ["-BuildMethod", "Mark8Comic.Editor.BuildScript.BuildWindows64", "-BuildMarker", "MARK8_BUILD_OK"]);
for (let round = 0; round < 3 && build.exitCode !== 0; round++) {
  await integrator.ask<FixOut>(FIX_GATE("打包 Windows 可执行版", build));
  build = await runGate("build", ["-BuildMethod", "Mark8Comic.Editor.BuildScript.BuildWindows64", "-BuildMarker", "MARK8_BUILD_OK"]);
}
if (build.exitCode === 0) verified.push("powershell tools/unity_gate.ps1 -Mode build：Windows 可执行版打包成功，产物在 Unity/Build/Mark8Comic/");
else notCovered.push("Windows 可执行版没能打包成功，只能用 Unity 打开工程来玩");
const zipUnity = await runPy(["tools/make_zip.py", "unity"]);
const zipBuild = await runPy(["tools/make_zip.py", "build"]);
await runPy(["tools/build_review.py", "final"]);
await runPy(["tools/build_sources.py"]);
await runPy(["tools/branch_map.py"]);
try {
  await artifact.file("review-final", "review/06-final.html", { title: "验收说明：怎么打开和游玩" });
} catch (error) {
  note("review/06-final.html", "验收说明页没能发布", String(error));
}
if (zipBuild.exitCode === 0) {
  try {
    await artifact.file("win-build", "out/Mark8Comic-win64.zip", { title: "Windows 可执行版" });
  } catch (error) {
    note("out/Mark8Comic-win64.zip", "可执行版的压缩包没能作为卡片发布，请直接用 Unity/Build/Mark8Comic/Mark8Comic.exe", String(error), "low");
  }
}
try {
  await artifact.file("unity-project", "out/Mark8Comic-unity.zip", { title: "Unity 工程（不含缓存）", primary: true });
} catch (error) {
  note("out/Mark8Comic-unity.zip", "工程压缩包没能发布，工程在 Unity/ 目录", String(error), "low");
}
try {
  await artifact.file("branch-map", "out/branch-map.png", { title: "分支图" });
} catch (error) {
  note("out/branch-map.png", "分支图没能发布", String(error), "low");
}
try {
  await artifact.file("sources", "out/sources.md", { title: "史实出处清单" });
} catch (error) {
  note("out/sources.md", "出处清单没能发布", String(error), "low");
}
try {
  await artifact.file("review-act1", "review/02-act1.html", { title: "审稿页：第一幕（起）" });
} catch (error) {
  note("review/02-act1.html", "第一幕的审稿页没能发布", String(error), "low");
}
try {
  await artifact.file("review-act2", "review/03-act2.html", { title: "审稿页：第二幕（承）" });
} catch (error) {
  note("review/03-act2.html", "第二幕的审稿页没能发布", String(error), "low");
}
try {
  await artifact.file("review-act3", "review/04-act3.html", { title: "审稿页：第三幕（转）" });
} catch (error) {
  note("review/04-act3.html", "第三幕的审稿页没能发布", String(error), "low");
}
try {
  await artifact.file("review-act4", "review/05-act4.html", { title: "审稿页：第四幕（合）" });
} catch (error) {
  note("review/05-act4.html", "第四幕的审稿页没能发布", String(error), "low");
}

const result: WorkflowReport = {
  conclusion:
    `剧本 ${story.acts.length} 幕，共 ${pageWorkers.length} 页。` +
    (build.exitCode === 0 ? "Windows 可执行版已打好，在 Unity/Build/Mark8Comic/，双击 Mark8Comic.exe 即可玩。" : "可执行版没能打出来，请用 Unity 2022.3.62f3c1 打开 Unity/ 工程运行 Main 场景。") +
    `遗留 ${openIssues.length} 项未解决的问题，逐条列在 findings 里。`,
  findings: openIssues,
  verified,
  notCovered,
};
return result;
