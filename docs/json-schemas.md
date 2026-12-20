# 数据文件结构（五个 JSON）

所有子代理写这些文件前先读完本文。检查脚本按本文校验；本文没写的字段不要加。

## 通用约定

- 编码 UTF-8，无 BOM，两空格缩进，文件末尾换行。
- 每个文件顶层都有整数 `schemaVersion`，当前为 `1`。读取器遇到不认识的版本必须报错，不得猜测。
- id 一经使用不得复用。约定：

| 对象 | 格式 | 例 |
|---|---|---|
| 页 | `p` + 两位序号，全剧连续编号 | `p07` |
| 格 | 页 id + 小写字母 | `p07b` |
| 节点 | `n` + 两位序号 | `n03` |
| 选项 | 节点 id + 小写字母 | `n03a` |
| 知识卡 | `k` + 两位序号 | `k05` |
| 史实 | `F-` + 三位序号 | `F-012` |
| 角色、场景、道具、版式、景别 | 小写字母、数字、下划线 | `bedroom_night` |
| 音效 | 小写字母、数字、下划线 | `page_turn` |
| 槽位 | `s` + 序号 | `s3` |
| 槽位选项 | 槽位 id + 小写字母 | `s3a` |
| 玩家标记（marks） | 小写字母、数字、下划线 | `market` |

- 有顺序的内容用数组（格、选项、文字、尾声变体、幕）。只按 id 查找的内容用字典，键就是 id，值里不再重复 `id` 字段（`nodes` 例外，见下）。
- 图片和派生文件的路径不写进这些文件，按 id 约定生成。

## 1. `story/story.json`：剧本

```jsonc
{
  "schemaVersion": 1,
  "id": "mark8-hello-world",
  "title": "从一本手册到 HELLO WORLD",
  "lang": "zh-CN",
  "startPage": "p01",

  "acts": [                                   // 恰好四项，顺序即阅读顺序
    { "id": "act1", "name": "起", "pages": ["p01", "p02", "p03", "p04"] }
  ],

  "pages": {                                  // 字典，键为页 id
    "p04": {
      "act": "act1",
      "layout": "row3",                       // style.json 里 layouts 的 id
      "panels": [                             // 数量必须等于版式定义的格数
        {
          "id": "p04a",
          "shot": "medium",                   // style.json 里 shots 的取值
          "scene": "bedroom_night",           // style.json 里 scenes 的 id
          "cast": [ { "who": "player", "pose": "sit", "face": "focus" } ],
          "props": ["booklet", "8008_chip"],
          "picture": "这一格要给人看的内容：谁在做什么、情绪、镜头里的重点",
          "stage": { "zoom": 2, "cast": [ { "x": 180, "y": 470, "facing": "front", "scale": 2 } ],
                     "props": [ { "x": 220, "y": 330, "scale": 2 } ], "bubbles": ["tr"] },   // 可选，演出数据，见 docs/staging.md
          "texts": [                          // 原样画进图里
            { "kind": "caption", "text": "1974 年 7 月，深夜。" },
            { "kind": "dialogue", "who": "player", "text": "凑齐元件，我也能造一台。" },
            { "kind": "sfx", "text": "咔哒" }
          ]
        }
      ],
      "unlockCards": ["k01"],                 // 可选。翻到这页时解锁的知识卡
      "sfx": "paper_flip",                    // 可选。sfx.json 的 id
      "activity": "assembly",               // 可选。前进时先完成装机并连接 TTY
      "next": "n01"                           // 页 id、节点 id，或 "END"
    }
  },

  "nodes": {                                  // 字典，键为节点 id
    "n01": {
      "id": "n01",                            // 引擎订阅事件时需要，保留
      "act": "act1",
      "kind": "story",                        // story | knowledge | code
      "prompt": "先去哪儿凑元件？",
      "options": [
        { "id": "n01a", "label": "周末去电子零件市场", "leadsTo": "p05", "marks": ["market"] },
        { "id": "n01b", "label": "翻无线电俱乐部的通讯录", "leadsTo": "p07", "marks": ["club"] }
      ]
    },
    "n03": {
      "id": "n03", "act": "act2", "kind": "knowledge",
      "prompt": "Mark-8 的 CPU 是哪一片？",
      "card": "k02",                          // 可选。答对后解锁
      "options": [
        { "id": "n03a", "label": "Intel 8008", "correct": true, "leadsTo": "p16" },
        { "id": "n03b", "label": "Intel 8080", "correct": false,
          "feedback": { "pages": ["p16x"], "explain": "8080 是 1974 年 4 月才发布的后续产品。" } }
      ]
    },
    "n09": {
      "id": "n09", "act": "act4", "kind": "code",
      "prompt": "让电传打字机打出 HELLO WORLD",
      "programRef": "hello_world",            // program.json 的 id；code 节点没有 options
      "typeProgram": true,                   // 可选。键入主程序，保留槽位练习
      "leadsTo": "p50"                         // 通关后进入的页
    }
  },

  "cards": {                                  // 字典，键为知识卡 id
    "k01": {
      "title": "Mark-8 设计手册",
      "short": "一句话版，不超过 40 字。",
      "long": ["深入版第一段。", "深入版第二段。"],
      "tag": "史实",                          // 史实 | 演绎
      "facts": ["F-001", "F-002"]             // tag 为"史实"时必填，且只能引用 status 为 verified 的条目
    }
  },

  "ending": {
    "page": "p52",                            // 结局页，该页的 next 必须是 "END"
    "epilogue": {
      "default": "默认尾声。",
      "variants": [                           // 按顺序，第一个命中的生效
        { "mark": "market", "text": "零件市场的老板后来成了常客。" }
      ]
    }
  }
}
```

### 语义与不变量

检查脚本逐条验证：

1. 所有 id 唯一；所有引用（`act`、`scene`、`who`、`pose`、`face`、`props`、`layout`、`shot`、`next`、`leadsTo`、`feedback.pages`、`unlockCards`、`card`、`facts`、`sfx`、`programRef`）都能解析。
2. `acts` 恰好四项；`startPage` 属于第一幕；每页恰好属于 `acts` 里列出的那一幕。
3. 从 `startPage` 出发每页、每个节点都走得到；沿任何路径走都能到 `ending.page`；没有死路。
4. 每个节点恰好有一个入口：恰好一页的 `next` 指向它。软反馈看完后回到这个入口页，重新出示选项。
5. `story` 节点：至少两个选项，选项都没有 `correct`，各有 `leadsTo`。
6. `knowledge` 节点：恰好一个 `correct: true` 的选项，它有 `leadsTo`；其余选项 `correct: false` 且带 `feedback`（至少一页岔子页和一句解释）。岔子页是普通的页对象，按数组顺序展示，看完回到节点。
7. `code` 节点：没有 `options`，必须有 `programRef` 和 `leadsTo`（通关后进入的页），全剧恰好一个，在第四幕。玩家拼对程序、电传打出 `successOutput` 之后才进入 `leadsTo`。
8. 每页的格数等于版式的格数；格 id 是页 id 加字母序号。总格数 45 到 60，节点 8 到 10，每幕至少一个节点。
9. 文字长度不超 `style.json` 的 `limits`。`dialogue` 必须有 `who`。
10. `tag` 为"史实"的卡片至少引用一条已核实的事实；`facts` 里不得出现 `disputed` 的条目。
11. `ending.epilogue.variants` 里的 `mark` 必须是某个选项设置过的标记。
12. `next` 为 `"END"` 的页只有结局页。
13. `stage` 可选：`zoom` 是 1 到 3 的整数；`cast`、`props` 是数组，长度不超过对应的 `cast`、`props`，元素是对象或 null；`bubbles` 的每一项是 tl、tr、bl、br、tc、bc 之一。字段含义见 `docs/staging.md`。

## 2. `style/style.json`：画风

```jsonc
{
  "schemaVersion": 1,
  "canvas": { "width": 360, "height": 480, "exportScale": 2 },   // 3:4 的逻辑画布；导出放大 2 倍成 720×960
  "palette": [                                                    // 不超过 32 色，index 从 0 连续编号
    { "name": "paper", "index": 0, "hex": "#F2E6C9" }
  ],
  "fonts": {                                                      // 都用系统字体，不下载
    "dialogue": { "file": "C:/Windows/Fonts/simsun.ttc", "index": 0, "size": 12 },
    "caption":  { "file": "C:/Windows/Fonts/simsun.ttc", "index": 0, "size": 12 },
    "sfx":      { "file": "C:/Windows/Fonts/simhei.ttf", "index": 0, "size": 16 },
    "code":     { "file": "C:/Windows/Fonts/simsun.ttc", "index": 1, "size": 12 }   // 新宋体，等宽
  },
  "limits": {
    "dialogueCharsPerBubble": 48, "dialogueLines": 3, "bubbleCharsPerLine": 16,
    "captionChars": 36, "sfxChars": 6, "bubblesPerPanel": 2
  },
  "layouts": [                                                    // 格的矩形用逻辑像素，互不重叠，留边距
    { "id": "row3", "name": "横三格", "panels": [ { "x": 8, "y": 8, "w": 464, "h": 200 } ] }
  ],
  "shots": ["wide", "medium", "close", "up", "insert"],
  "characters": [
    { "id": "player", "name": "你", "sheet": "style/cast/player.png",
      "poses": ["stand", "sit"], "faces": ["neutral", "focus"], "spriteHeight": 96 }
  ],
  "scenes":  [ { "id": "bedroom_night", "name": "卧室·夜", "image": "style/scenes/bedroom_night.png" } ],
  "props":   [ { "id": "booklet", "name": "设计手册", "image": "style/props/booklet.png" } ]
}
```

- 文字必须画在调色板模式（P）的图上，这样是纯点阵；灰度或 RGB 图会带抗锯齿。
- `characters`、`scenes`、`props` 的 `image`/`sheet` 路径指向画好的素材图，由 `pixelkit` 按坐标取用。
- 画完的页保存为 P 模式 PNG，颜色只能来自 `palette`。

## 3. `research/facts.json`：史实

```jsonc
{
  "schemaVersion": 1,
  "facts": [                                       // 数组，顺序即编号顺序
    {
      "id": "F-001",
      "claim": "一句话陈述，只说一件可核对的事。",
      "topic": "mark8_hardware",                   // mark8_hardware | cpu_8008_tty | hobbyist_1974
      "status": "verified",                        // verified | disputed
      "sources": [                                 // verified 的条目至少一条
        { "title": "Mark-8 – Wikipedia", "url": "https://…", "quote": "原文摘句" }
      ],
      "note": "可选：口径差异、换算说明"
    }
  ]
}
```

- `verified` 表示有人独立打开出处核对过摘句。有出入的写 `disputed`，在 `note` 里写清两种说法和出处。
- `disputed` 的条目不得被标"史实"的知识卡引用。漫画正文和台词也不得使用它们。

## 4. `program/program.json`：终章程序

```jsonc
{
  "schemaVersion": 1,
  "programs": [
    {
      "id": "hello_world",
      "title": "HELLO WORLD",
      "target": {                                  // 数值以 facts.json 里已核实的条目为准
        "cpu": "intel8008", "clockHz": 500000, "clocksPerState": 2, "memoryBytes": 4096,
        "ttyBaud": 110, "ttyDataPort": 3, "ttyDataBit": 0, "ttyIdleLevel": 1, "maxRunSeconds": 30
      },                                        // ttyDataPort 是电传数据所在的输出端口，ttyDataBit 是看它的第几位
      "given": [                                   // 已经提供、不由玩家拼的部分
        { "id": "ttyout", "title": "电传输出子程序", "asm": ["TTYOUT: …"], "note": "为什么已经给好" }
      ],
      "slots": [                                   // 数组，顺序即玩家拼装的顺序
        {
          "id": "s1",
          "goal": "这一行要做到什么",
          "hint": "可选：卡住时的提示",
          "options": [
            { "id": "s1a", "asm": ["MVI A,'H'"], "correct": true, "explain": "选对后的说明" },
            { "id": "s1b", "asm": ["MVI B,'H'"], "correct": false, "why": "为什么不对，以及电传上会看到什么" }
          ]
        }
      ],
      "successOutput": "HELLO WORLD"
    }
  ]
}
```

- 每个槽位恰好一个 `correct: true` 的选项，另有 1 到 2 个错误选项。
- `asm` 是逐行的 8008 汇编源码，由汇编器按 Intel 8008 手册的助记符汇编。
- 核心测试必须证明：全部选对时模拟器驱动的电传打出 `successOutput`；任意一个槽位换成错误选项，都打不出 `successOutput`。

## 5. `sfx/sfx.json`：音效

```jsonc
{
  "schemaVersion": 1,
  "sounds": [
    { "id": "page_turn", "file": "sfx/page_turn.wav", "event": "PageTurnStarted", "volume": 0.8,
      "description": "翻页：纸的沙沙声" }
  ]
}
```

- 全部 7 种：翻页、按钮点击、电传逐字打印、答错提示、答对提示、收集知识卡、通关。
- `event` 取 `ComicPageManager` 公开的事件名（见 brief.md 第 5 节）。
- wav 为 44.1 kHz、16 位、单声道，由 numpy 合成。

## 6. 存档（运行时，不落成设计文件）

由 C# 的可序列化类定义，JSON 写到 `Application.persistentDataPath/mark8comic/save.json`：

| 字段 | 含义 |
|---|---|
| `schemaVersion` | 存档结构版本 |
| `currentPageId` | 上次读到的页 |
| `visitedPageIds` | 走过的页 |
| `marks` | 玩家的标记 |
| `unlockedCardIds` | 已解锁的知识卡 |
| `chosenOptionIds` | 每个节点最终选定的选项 |
| `programSlotChoices` | 终章每个槽位选的选项 |
| `workshopParts` | 已安装部件的位标志，8008 为 1、1101 为 2、前面板为 4 |
| `ttyConnected` | 装齐部件后是否已接通电传 |
| `programDraft` | 终章汇编草稿 |
| `freeModeUnlocked` | 是否已通关并解锁自由编写 |
| `savedAtUtc` | 保存时间 |
