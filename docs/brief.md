# 《Mark-8：从一本手册到 HELLO WORLD》制作约定

所有子代理开工前先读完本文，再读 `docs/json-schemas.md`。本文没写的事按下文的默认处理。

## 0. 本次运行的方式

- 用户不在线。全程不要提问，不要等待任何人。拿不准的按本文默认办，并在返回结果里写明你的决定。
- 目标是明早交出一个**可玩的第一个版本**。可玩优先于完美：宁可某一格画得一般，也不能让整个版本交不出来。
- 不要调用任何 AI 生图、生视频、生 3D 的工具，它们按次计费。画面一律用 Python 的 Pillow 画。
- 报告里不许写没做过的检查。没做、没过、没查清的，如实写出来。

## 1. 交付物（按优先级）

1. Windows 可执行版：`Unity/Build/Mark8Comic/` 里的 `Mark8Comic.exe`，双击能玩。
2. Unity 工程源码：`Unity/`，不含 Library 缓存。
3. 审稿页：`review/01-script.html`（剧本）、`review/02-act1.html` 到 `05-act4.html`（四幕）、`review/06-final.html`（验收说明）。
4. 分支图 `out/branch-map.png`，史实出处清单 `out/sources.md`。

## 2. 故事

- **主角**是玩家本人。旁白和选项用"你"称呼，没有名字。设定是 1974 年美国一个爱倒腾电脑的年轻人，性别不设定。外形是一个固定的 Q 版形象。
- **泰特斯**只以设计手册作者的身份在文字里出现。其他真实人物不出现真名。
- **四幕**对应起承转合，各幕的 `name` 依次是"起""承""转""合"：
  - 起：1974 年夏天，你在报摊看到《Radio-Electronics》的封面专题，寄钱买来泰特斯的设计手册，下定决心复现一台 Mark-8。
  - 承：按清单凑元件。钱不够、货难找，要去各种渠道想办法。"loose kit"就是这个意思：手册只给图纸，元件自己凑。
  - 转：焊接、调试。板子通电却没反应，逐项排查，最后把一台二手电传打字机接到串行接口上。
  - 合：用 Intel 8008 汇编写程序，让电传在纸上打出 `HELLO WORLD`。
  - 尾声：随一路的选择（marks）变化。
- **分支**：单主线，选项汇合，一个结局。剧情类选项通向一小段支线再汇回来。
- **选错的后果**：软反馈。进入一格"在故事里出了岔子"的分镜，旁白点明原因，然后回到选项重选。没有死路，没有数值。
- **规模**：总格数 45 到 60，互动节点 8 到 10 个，每幕至少一个，终章那个是 `code` 类型。
- **基调**：怀旧、带点幽默的成长故事。难处落在钱和信心上。

## 3. 知识与史实

- **读者**零基础。从"寄存器、指令、端口是什么"讲起。知识卡分两层：`short` 是主线必读的一句话，`long` 是可点开的深入版。
- **史实尺度**：年代、价格、元件、引脚、指令、接口一律按 1974 年的真实情况写。查不到的宁可模糊带过，不编。
- 每张知识卡标 `tag`：`史实` 或 `演绎`。标"史实"的卡片只能引用 `research/facts.json` 里 `status` 为 `verified` 的事实。`disputed` 的条目不得进入台词、旁白和知识卡。
- 泰特斯公开的事迹按史实写。他的第一个程序是把寄存器加一再送到输出端口，所以"主角打出 HELLO WORLD"属于虚构人物的事，不需要声明。
- `HELLO WORLD` 大写，11 个字符，没有逗号和感叹号。那类电传打字机只能打大写。

## 4. 美术

- **画风**：限色像素画，Q 版人物。调色板不超过 32 色，70 年代的暖色（米黄、棕、橙、墨绿）。人物大头小身体，表情夸张。
- **画布**：每页 360×480 逻辑像素，比例 3:4，导出放大 2 倍成 720×960。每页 1 到 4 格，格的排布由 `style.json` 的 `layouts` 决定。
- **文字画进图里**。对白、旁白、音效字都由 Pillow 画。字体用系统自带的：对白和旁白用宋体 12 像素，代码和电传用新宋体 12 像素，音效字用黑体。
- **文字必须画在调色板模式（P）的图上**，这样是纯点阵。画在灰度或 RGB 图上会带抗锯齿，检查脚本会拒收。
- 页图保存为 P 模式 PNG，颜色只能来自 `style.json` 的 `palette`。
- 画面内容靠"素材库加拼装"：角色、场景、道具先由美术指导带人画成素材图（设定图），每页的画师用 `tools/pixelkit.py` 把素材按剧本拼出来，再画气泡和文字。不要在每页从零画人物。
- 页图的路径按 id 约定：`pages/act1/p03.png`；生成它的绘图脚本在 `pages/src/act1/p03.py`。页图只能由脚本生成，不许手工改 PNG。

## 5. Unity 工程（规约）

- **版本**：Unity 2022.3.62f3c1，内置渲染管线，包 `com.unity.ugui` 1.0.0、`com.unity.nuget.newtonsoft-json` 3.0.2、`com.unity.test-framework` 1.1.33。JSON 一律用 Newtonsoft 解析。
- **工程根**是 `Unity/`。
- **`ComicPageManager`** 基于 UGUI：记着当前幕、当前页，负责上一页、下一页、跳转，卷页动画交给 `TurnPageBook`。
- **每种交互对外抛一个 C# 事件**。音效、存档、界面小组件只订阅这些事件，互不直接调用：

| 事件 | 何时触发 |
|---|---|
| `PageTurnStarted(int from, int to)` | 卷页动画开始 |
| `PageTurnEnded(int page)` | 卷页动画结束，新页已显示 |
| `ChoicePresented(string nodeId)` | 出现选项 |
| `OptionChosen(string nodeId, string optionId, bool correct)` | 玩家选定一个选项；剧情类选项一律传 true |
| `FeedbackShown(string nodeId, string optionId)` | 开始播放选错后的岔子页 |
| `KnowledgeCardUnlocked(string cardId)` | 解锁一张知识卡 |
| `ActStarted(string actId)` | 进入一幕 |
| `CodeSlotChosen(string slotId, string optionId, bool correct)` | 终章为一个槽位选定了一行 |
| `ProgramRunStarted()` | 终章开始运行程序 |
| `TeletypeCharPrinted(char c)` | 电传打出一个字符 |
| `ProgramRunFinished(string output, bool success)` | 程序运行结束 |
| `EndingReached(string pageId, string epilogueMark)` | 到达结局 |
| `FreeModeUnlocked()` | 通关后解锁自由编写 |
| `SaveCompleted(string path)`、`LoadCompleted(string path)` | 存档、读档完成 |
| `ButtonClicked(string widgetId)` | 任意按钮被点击 |

- **小组件**各自单一职责，只暴露必要的事件和刷新方法：选项面板、知识卡弹层、章节选择、菜单、电传纸带面板、终章编程面板。
- **不依赖 UnityEngine 的逻辑**放进 `Unity/Assets/Scripts/Core/`（程序集 `Mark8Comic.Core`）：8008 模拟器、汇编器、剧本的分支逻辑、存档模型。它们能在 Unity 之外用 dotnet 测试。
- **输入**：键盘和鼠标，不做触屏。左右方向键翻页，数字键 1 到 4 选选项，回车或空格进入下一步，Esc 打开菜单。
- **存档**：JSON 写到 `Application.persistentDataPath/mark8comic/save.json`，启动时自动续读，菜单里可重置。
- **固定文字**（按钮、标题、知识卡、章节名）由 Pillow 画成图。运行时才产生的文字只有汇编代码和电传输出，用系统等宽字体的动态字体。
- **窗口**：1920×1080 参考分辨率，可缩放。页面居中，两侧放界面（章节、知识卡集、菜单）。页面贴图导入时用点采样、不要压缩、不要缩放。

## 6. 卷页组件（第三方，LGPL-3.0）

- 组件是 Dandarawy 的 UnityBookPageCurl，已下载并验证过，放在探针工程里：`unity-probe/Assets/ThirdParty/BookPageCurl/`（脚本、阴影图、`BookPageCurl.asmdef`、许可证）和 `unity-probe/Assets/Resources/Book.prefab`。原件在 `downloads/UnityBookPageCurl/`。
- **库的代码一行不改。** 把它整个目录连同 `LICENSE.txt` 复制到 `Unity/Assets/ThirdParty/BookPageCurl/`，保持独立的程序集 `BookPageCurl`。我们自己的代码不放进那个目录。
- **单页模式**的接法已经验证过，参照 `unity-probe/Assets/Probe/Comic/TurnPageBookProbe.cs` 和 `unity-probe/Assets/Probe/Tests/PlayMode/`：
  - 漫画页始终是书本的右页，左半边用 `RectMask2D` 藏在视口外。
  - 把书本自己的页码固定在一个锚点上，每次翻页前由适配层换入前后几页的贴图。这样向前、向后翻都可用，跳到任意页只需换图。
  - 翻页结束的事件用书本的 `OnFlip`，开始事件由适配层自己抛。
  - 书本的 `Start()` 要到下一帧才初始化卷页的几何量，实例化之后不要在同一帧触发翻页。
- 正式工程里把这个接法写成 `TurnPageBook` 适配类，页面管理器只跟它打交道。

## 7. 终章的 8008 模拟器

- `Core` 里实现 Intel 8008 的完整指令集，按指令周期计数；带内存、8 个输入端口、8 个输出端口。
- 电传是一个按周期时间解码的串行接收模型：监测输出端口上指定的那一位，按 `program.json` 的 `target`（波特率、端口、位、空闲电平）解出字符，累积成输出。
- 汇编器支持 Intel 8008 手册里的全部助记符、标号、`ORG`、`EQU`、`DB`、`DW`。
- 终章的程序在 `program/program.json` 里按槽位组织。核心测试必须证明：全部选对时打出 `HELLO WORLD`；任何一个槽位换成错误选项都打不出。
- 玩家通关后解锁自由编写：一个文本框加运行按钮，代码交给汇编器和模拟器，结果打在电传面板上。

## 8. 目录结构

```
docs/        brief.md，json-schemas.md
research/    facts.json，facts.md，notes-*.md
style/       style.json，STYLE.md，cast/，scenes/，props/，samples/
tools/       pixelkit.py 和各检查、导出脚本
story/       story.json
program/     program.json
pages/       act1..act4/pNN.png，src/act1..act4/pNN.py
sfx/         *.wav，sfx.json
review/      01..06-*.html
Unity/       Unity 工程根
core.tests/  dotnet 控制台测试工程
out/         zip、分支图、出处清单
```

## 9. 命令与环境

- Python 一律用 `zcode-python -B -X utf8 脚本 参数`。它是 ZCode 自带的 Python，有 Pillow 13.0.0 和 numpy 2.5.4。系统默认的 Python 没有这两个库，不要用。
- Unity 的无人值守步骤一律走包装脚本，不要直接调 Unity.exe：

  `powershell -NoProfile -ExecutionPolicy Bypass -File tools/unity_gate.ps1 -ProjectPath Unity -Mode compile|tests|playmode|build`

  可选参数：`-Graphics`（需要画面时）、`-TestFilter 全名`、`-BuildMethod 全名 -BuildMarker 标记`。退出码 0 表示通过；输出里有 `GATE` 开头的结论行、日志路径和编译错误行。Unity 2022.3 跑完测试不一定自己退出，包装脚本会在结果文件落盘后结束它。
- 核心测试：`dotnet run --project core.tests/Mark8Comic.Core.Tests.csproj`。退出码非 0 表示有用例失败。
- 探针工程 `unity-probe/` 是已经跑通的参考，只读，不要改它。

## 10. 质量关卡

- **命令能判的用命令判**：调色板、尺寸、文字是否点阵、剧本的图是否连通、模拟器的输出、Unity 的编译和测试。每样都有检查脚本。
- **命令判不了的换人看**：画师不审自己画的页，由另一个没看过绘制过程的审图员对照剧本和设定图检查。编剧不审自己写的剧本。
- 审的人只报必须改的问题，每条指明文件、页、格。改的人改完，审的人复查。
- 审图员用 Read 工具打开 PNG 看图。没有 Photoshop 式的修改，所有修改都回到绘图脚本。

## 11. 文风

- 界面、对白、旁白、审稿页全部用中文。术语和汇编指令保留英文：Mark-8、Intel 8008、TTY、`MVI`、`OUT`。
- 对白短句，一行不超过 16 个字，一个气泡不超过 3 行。
- 知识卡的 `short` 不超过 40 字。

## 12. 分工与目录归属

几个人同时在工作，各管各的目录，不要改别人的：

| 谁 | 可以写 |
|---|---|
| 模拟器工程师 | `Unity/Assets/Scripts/Core/Intel8008/`、`Core/Assembler/`、`Core/Runtime8008/`、`core.tests/Cpu/`、`program/`、`research/isa8008.md` |
| Unity 工程师 | `Unity/` 下除 `Assets/Scripts/Core/Intel8008`、`Core/Assembler`、`Core/Runtime8008` 和 `Assets/ThirdParty/` 以外的全部；`core.tests/Story/` |
| 编剧 | `story/story.json`、`story/` 下的说明 |
| 场景画师 | `style/scenes/`、`style/src/scenes.py` |
| 道具与界面画师 | `style/props/`、`style/ui/`、`style/src/props.py`、`style/src/ui.py`、`sfx/` |
| 主控 | `docs/`、`tools/`（另有交代时除外）、`style/cast/`、`style/style.json` |

核心代码的接口见 `docs/core-api.md`，演出数据见 `docs/staging.md`，界面贴图见 `docs/ui-sprites.md`。

## 13. Unity 里加载哪些文件、从哪里加载

| 内容 | 位置 | 加载方式 |
|---|---|---|
| 页图 | `Unity/Assets/Resources/Pages/p01.png`（720×960，导出脚本生成） | `Resources.Load<Sprite>("Pages/" + 页 id)` |
| 纸的背面 | `Unity/Assets/Resources/Pages/page_back.png` | `Resources.Load<Sprite>("Pages/page_back")` |
| 界面贴图 | `Unity/Assets/Resources/UI/<名字>.png` | `Resources.Load<Sprite>("UI/" + 名字)`，清单见 `docs/ui-sprites.md` |
| 音效 | `Unity/Assets/Resources/Sfx/<id>.wav` | `Resources.Load<AudioClip>("Sfx/" + id)` |
| 剧本 | `Unity/Assets/StreamingAssets/story.json` | `File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "story.json"))` |
| 程序 | `Unity/Assets/StreamingAssets/program.json` | 同上 |

页图和界面贴图导入时必须是：Sprite（Single）、Point 过滤、不压缩、不开 mipmap、不改尺寸。
