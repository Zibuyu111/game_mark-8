using System;
using System.Collections.Generic;
using System.IO;
using Mark8Comic.Core.Story;
using Newtonsoft.Json;

namespace Mark8Comic.Runtime.Story
{
    /// <summary>剧本解析出错时抛出，Message 里带字段路径。</summary>
    public class StoryFormatException : Exception
    {
        public StoryFormatException(string message) : base(message) { }
        public StoryFormatException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>用 Newtonsoft 把 story.json 的文本转成 Core/Story 的模型。</summary>
    public static class StoryLoader
    {
        public static StoryData Parse(string json)
        {
            StoryData story;
            try
            {
                story = JsonConvert.DeserializeObject<StoryData>(json);
            }
            catch (JsonException ex)
            {
                // Newtonsoft 的异常消息自带 Path（类型不对、结构不对都在这里炸出来）。
                throw new StoryFormatException("剧本 JSON 无法解析：" + ex.Message, ex);
            }
            if (story == null) throw new StoryFormatException("剧本 JSON 为空。");

            if (story.schemaVersion != 1)
            {
                throw new StoryFormatException("schemaVersion 不认识：期望 1，实际 " + story.schemaVersion + "。");
            }

            Require(story.id != null, "id");
            Require(story.startPage != null, "startPage");
            ValidateActs(story);
            ValidatePages(story);
            ValidateNodes(story);
            ValidateCards(story);
            ValidateEnding(story);
            return story;
        }

        public static StoryData ParseFile(string path)
        {
            return Parse(File.ReadAllText(path));
        }

        private static void Require(bool ok, string path)
        {
            if (!ok) throw new StoryFormatException(path + " 缺失。");
        }

        private static void ValidateActs(StoryData story)
        {
            Require(story.acts != null && story.acts.Count > 0, "acts");
            for (int i = 0; i < story.acts.Count; i++)
            {
                var act = story.acts[i];
                if (act == null) throw new StoryFormatException("acts[" + i + "] 为空。");
                Require(!string.IsNullOrEmpty(act.id), "acts[" + i + "].id");
                Require(act.pages != null && act.pages.Count > 0, "acts[" + act.id + "].pages");
                foreach (var pageId in act.pages)
                {
                    Require(!string.IsNullOrEmpty(pageId), "acts[" + act.id + "].pages 里有空页 id");
                    Require(story.pages != null && story.pages.ContainsKey(pageId),
                        "acts[" + act.id + "].pages 引用了不存在的页 " + pageId);
                }
            }
        }

        private static void ValidatePages(StoryData story)
        {
            Require(story.pages != null && story.pages.Count > 0, "pages");
            foreach (var pair in story.pages)
            {
                var path = "pages." + pair.Key;
                var page = pair.Value;
                if (page == null) throw new StoryFormatException(path + " 为空。");
                Require(!string.IsNullOrEmpty(page.act), path + ".act");
                Require(!string.IsNullOrEmpty(page.next), path + ".next");
                if (page.panels != null)
                {
                    for (int i = 0; i < page.panels.Count; i++)
                    {
                        var panel = page.panels[i];
                        Require(panel != null, path + ".panels[" + i + "]");
                        Require(!string.IsNullOrEmpty(panel.id), path + ".panels[" + i + "].id");
                    }
                }
            }
            Require(story.pages.ContainsKey(story.startPage), "startPage 指向不存在的页 " + story.startPage);
        }

        private static void ValidateNodes(StoryData story)
        {
            Require(story.nodes != null, "nodes");
            foreach (var pair in story.nodes)
            {
                var path = "nodes." + pair.Key;
                var node = pair.Value;
                if (node == null) throw new StoryFormatException(path + " 为空。");
                Require(!string.IsNullOrEmpty(node.kind), path + ".kind");
                if (node.kind != NodeKinds.Story && node.kind != NodeKinds.Knowledge && node.kind != NodeKinds.Code)
                {
                    throw new StoryFormatException(path + ".kind 不认识：" + node.kind);
                }
                Require(!string.IsNullOrEmpty(node.act), path + ".act");
                if (node.kind == NodeKinds.Code)
                {
                    Require(!string.IsNullOrEmpty(node.programRef), path + ".programRef");
                    Require(!string.IsNullOrEmpty(node.leadsTo), path + ".leadsTo");
                    continue;
                }
                Require(node.options != null && node.options.Count > 0, path + ".options");
                int correctCount = 0;
                for (int i = 0; i < node.options.Count; i++)
                {
                    var optionPath = path + ".options[" + i + "]";
                    var option = node.options[i];
                    if (option == null) throw new StoryFormatException(optionPath + " 为空。");
                    Require(!string.IsNullOrEmpty(option.id), optionPath + ".id");
                    Require(!string.IsNullOrEmpty(option.label), optionPath + ".label");
                    if (node.kind == NodeKinds.Story)
                    {
                        Require(!string.IsNullOrEmpty(option.leadsTo), optionPath + ".leadsTo");
                    }
                    else
                    {
                        if (option.correct)
                        {
                            correctCount++;
                            Require(!string.IsNullOrEmpty(option.leadsTo), optionPath + ".leadsTo");
                        }
                        else
                        {
                            Require(option.feedback != null && option.feedback.pages != null
                                && option.feedback.pages.Count > 0, optionPath + ".feedback.pages");
                        }
                    }
                }
                if (node.kind == NodeKinds.Knowledge)
                {
                    Require(correctCount == 1, path + " 必须恰好有一个 correct 为 true 的选项。");
                }
            }
        }

        private static void ValidateCards(StoryData story)
        {
            if (story.cards == null) return;
            foreach (var pair in story.cards)
            {
                var path = "cards." + pair.Key;
                var card = pair.Value;
                if (card == null) throw new StoryFormatException(path + " 为空。");
                Require(!string.IsNullOrEmpty(card.title), path + ".title");
                Require(!string.IsNullOrEmpty(card.@short), path + ".short");
                Require(!string.IsNullOrEmpty(card.tag), path + ".tag");
                if (card.tag == CardTags.Fact)
                {
                    Require(card.facts != null && card.facts.Count > 0,
                        path + ".facts：tag 为史实的卡片必须引用至少一条事实。");
                }
            }
        }

        private static void ValidateEnding(StoryData story)
        {
            Require(story.ending != null, "ending");
            Require(!string.IsNullOrEmpty(story.ending.page), "ending.page");
            Require(story.pages.ContainsKey(story.ending.page), "ending.page 指向不存在的页 " + story.ending.page);
            Require(story.ending.epilogue != null, "ending.epilogue");
        }

        /// <summary>把一份存档模型写成 JSON 文本（测试用）。</summary>
        public static string SaveToJson(SaveData save)
        {
            return JsonConvert.SerializeObject(save, Formatting.Indented);
        }

        public static SaveData SaveFromJson(string json)
        {
            var save = JsonConvert.DeserializeObject<SaveData>(json);
            if (save == null) throw new StoryFormatException("存档 JSON 为空。");
            if (save.schemaVersion != 1) throw new StoryFormatException("存档 schemaVersion 不认识：" + save.schemaVersion);
            if (save.visitedPageIds == null) save.visitedPageIds = new List<string>();
            if (save.marks == null) save.marks = new List<string>();
            if (save.unlockedCardIds == null) save.unlockedCardIds = new List<string>();
            if (save.chosenOptionIds == null) save.chosenOptionIds = new Dictionary<string, string>();
            if (save.programSlotChoices == null) save.programSlotChoices = new Dictionary<string, string>();
            return save;
        }
    }
}
