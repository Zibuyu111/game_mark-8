using System;
using System.Collections.Generic;

namespace Mark8Comic.Core.Story
{
    /// <summary>剧本 kind 字段的合法取值。</summary>
    public static class NodeKinds
    {
        public const string Story = "story";
        public const string Knowledge = "knowledge";
        public const string Code = "code";
    }

    /// <summary>知识卡的 tag 字段合法取值。</summary>
    public static class CardTags
    {
        public const string Fact = "史实";
        public const string Fiction = "演绎";
    }

    /// <summary>story.json 顶层模型，字段与 docs/json-schemas.md 第 1 节一一对应。</summary>
    public sealed class StoryData
    {
        public int schemaVersion;
        public string id;
        public string title;
        public string lang;
        public string startPage;
        public List<ActData> acts = new List<ActData>();
        public Dictionary<string, PageData> pages = new Dictionary<string, PageData>();
        public Dictionary<string, NodeData> nodes = new Dictionary<string, NodeData>();
        public Dictionary<string, CardData> cards = new Dictionary<string, CardData>();
        public EndingData ending;
    }

    public sealed class ActData
    {
        public string id;
        public string name;
        public List<string> pages = new List<string>();
    }

    public sealed class PageData
    {
        public string act;
        public string layout;
        public List<PanelData> panels = new List<PanelData>();
        public List<string> unlockCards = new List<string>();
        public string sfx;
        public string next;
        public string activity;
    }

    [Flags]
    public enum WorkshopPart
    {
        None = 0,
        Cpu = 1,
        Memory = 2,
        FrontPanel = 4,
        All = Cpu | Memory | FrontPanel,
    }

    public sealed class PanelData
    {
        public string id;
        public string shot;
        public string scene;
        public List<CastEntry> cast = new List<CastEntry>();
        public List<string> props = new List<string>();
        public string picture;
        public StageData stage;
        public List<TextEntry> texts = new List<TextEntry>();
    }

    public sealed class CastEntry
    {
        public string who;
        public string pose;
        public string face;
    }

    public sealed class StageData
    {
        public int zoom = 1;
        public List<StageActor> cast = new List<StageActor>();
        public List<StageActor> props = new List<StageActor>();
        public List<string> bubbles = new List<string>();
    }

    public sealed class StageActor
    {
        public int x;
        public int y;
        public string facing;
        public int scale = 1;
    }

    public sealed class TextEntry
    {
        public string kind;
        public string who;
        public string text;
    }

    public sealed class NodeData
    {
        public string id;
        public string act;
        public string kind;
        public string prompt;
        public List<OptionData> options = new List<OptionData>();
        public string card;
        public string programRef;
        public bool typeProgram;
        public string leadsTo;
    }

    public sealed class OptionData
    {
        public string id;
        public string label;
        public bool correct;
        public string leadsTo;
        public List<string> marks = new List<string>();
        public FeedbackData feedback;
    }

    public sealed class FeedbackData
    {
        public List<string> pages = new List<string>();
        public string explain;
    }

    public sealed class CardData
    {
        public string title;
        public string @short;      // JSON 字段名 "short"
        public string[] @long = new string[0];   // JSON 字段名 "long"
        public string tag;
        public List<string> facts = new List<string>();
    }

    public sealed class EndingData
    {
        public string page;
        public EpilogueData epilogue;
    }

    public sealed class EpilogueData
    {
        public string @default;    // JSON 字段名 "default"
        public List<EpilogueVariant> variants = new List<EpilogueVariant>();
    }

    public sealed class EpilogueVariant
    {
        public string mark;
        public string text;
    }
}
