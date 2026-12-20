namespace Mark8Comic.Runtime.Story
{
    /// <summary>
    /// 数据兜底：StreamingAssets 里没有 story.json 时用这份内置最小样例启动。
    /// 结构与 docs/json-schemas.md 第 1 节一致：4 个以上页、1 个剧情节点、
    /// 1 个知识节点（带一个岔子页）、1 个占位的 code 节点、1 张知识卡。
    /// 页图由代码生成的纯色页顶上。
    /// </summary>
    public static class FallbackStory
    {
        public const string Json = @"
{
  ""schemaVersion"": 1,
  ""id"": ""mark8-fallback"",
  ""title"": ""样例剧本：从一本手册到 HELLO WORLD"",
  ""lang"": ""zh-CN"",
  ""startPage"": ""p01"",
  ""acts"": [
    { ""id"": ""act1"", ""name"": ""起"", ""pages"": [""p01"", ""p02"", ""p03"", ""p03x"", ""p04""] },
    { ""id"": ""act2"", ""name"": ""承"", ""pages"": [""p05""] }
  ],
  ""pages"": {
    ""p01"": {
      ""act"": ""act1"", ""layout"": ""sample"",
      ""panels"": [ { ""id"": ""p01a"", ""shot"": ""medium"", ""scene"": ""room"", ""picture"": ""样例：报摊上看到杂志"", ""texts"": [ { ""kind"": ""caption"", ""text"": ""1974 年夏天（内置样例页）。"" } ] } ],
      ""unlockCards"": [""k01""],
      ""next"": ""n01""
    },
    ""p02"": {
      ""act"": ""act1"", ""layout"": ""sample"",
      ""panels"": [ { ""id"": ""p02a"", ""shot"": ""wide"", ""scene"": ""room"", ""picture"": ""样例：凑元件"", ""texts"": [ { ""kind"": ""caption"", ""text"": ""你开始凑元件。"" } ] } ],
      ""next"": ""p03""
    },
    ""p03"": {
      ""act"": ""act1"", ""layout"": ""sample"",
      ""panels"": [ { ""id"": ""p03a"", ""shot"": ""close"", ""scene"": ""room"", ""picture"": ""样例：考你一个知识"", ""texts"": [ { ""kind"": ""caption"", ""text"": ""翻页先答一题。"" } ] } ],
      ""next"": ""n02""
    },
    ""p03x"": {
      ""act"": ""act1"", ""layout"": ""sample"",
      ""panels"": [ { ""id"": ""p03xa"", ""shot"": ""insert"", ""scene"": ""room"", ""picture"": ""样例：又出岔子"", ""texts"": [ { ""kind"": ""caption"", ""text"": ""（再看一眼提示，回来重选。）"" } ] } ],
      ""next"": ""p03""
    },
    ""p04"": {
      ""act"": ""act1"", ""layout"": ""sample"",
      ""panels"": [ { ""id"": ""p04a"", ""shot"": ""medium"", ""scene"": ""room"", ""picture"": ""样例：终章的编程面板"", ""texts"": [ { ""kind"": ""caption"", ""text"": ""最后一格是编程面板（占位）。"" } ] } ],
      ""next"": ""n03""
    },
    ""p05"": {
      ""act"": ""act2"", ""layout"": ""sample"",
      ""panels"": [ { ""id"": ""p05a"", ""shot"": ""wide"", ""scene"": ""room"", ""picture"": ""样例：结局"", ""texts"": [ { ""kind"": ""caption"", ""text"": ""电传打出了 HELLO WORLD。"" } ] } ],
      ""next"": ""END""
    }
  },
  ""nodes"": {
    ""n01"": {
      ""id"": ""n01"", ""act"": ""act1"", ""kind"": ""story"",
      ""prompt"": ""先去哪儿凑元件？"",
      ""options"": [
        { ""id"": ""n01a"", ""label"": ""周末去电子零件市场"", ""leadsTo"": ""p02"", ""marks"": [""market""] },
        { ""id"": ""n01b"", ""label"": ""翻无线电俱乐部的通讯录"", ""leadsTo"": ""p02"", ""marks"": [""club""] }
      ]
    },
    ""n02"": {
      ""id"": ""n02"", ""act"": ""act1"", ""kind"": ""knowledge"",
      ""prompt"": ""Mark-8 的 CPU 是哪一片？"",
      ""card"": ""k02"",
      ""options"": [
        { ""id"": ""n02a"", ""label"": ""Intel 8008"", ""correct"": true, ""leadsTo"": ""p04"" },
        { ""id"": ""n02b"", ""label"": ""Intel 8080"", ""correct"": false,
          ""feedback"": { ""pages"": [""p03x""], ""explain"": ""8080 是 1974 年 4 月才发布的后续产品。"" } }
      ]
    },
    ""n03"": {
      ""id"": ""n03"", ""act"": ""act1"", ""kind"": ""code"",
      ""prompt"": ""让电传打字机打出 HELLO WORLD"",
      ""programRef"": ""hello_world"",
      ""leadsTo"": ""p05""
    }
  },
  ""cards"": {
    ""k01"": {
      ""title"": ""Mark-8 设计手册"",
      ""short"": ""泰特斯在 1974 年发表的设计手册，只给图纸，元件要自己凑。"",
      ""long"": [
        ""Mark-8 是 1974 年 7 月《Radio-Electronics》刊登的业余电脑设计。"",
        ""手册只给图纸和说明，这就是所谓 loose kit：元件自己想办法凑。""
      ],
      ""tag"": ""史实"",
      ""facts"": [""F-001""]
    },
    ""k02"": {
      ""title"": ""Intel 8008"",
      ""short"": ""Mark-8 的 CPU 是 Intel 8008，8 位，1972 年问世。"",
      ""long"": [
        ""Intel 8008 是最早的 8 位微处理器之一，Mark-8 用的就是它。""
      ],
      ""tag"": ""演绎"",
      ""facts"": []
    }
  },
  ""ending"": {
    ""page"": ""p05"",
    ""epilogue"": {
      ""default"": ""这段暑假过去，你的 Mark-8 亮了起来。"",
      ""variants"": [
        { ""mark"": ""market"", ""text"": ""零件市场的老板后来成了你的常客。"" }
      ]
    }
  }
}
";
    }
}
