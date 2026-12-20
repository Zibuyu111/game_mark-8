using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Story;
using NUnit.Framework;

namespace Mark8Comic.Tests.EditMode
{
    /// <summary>StoryLoader 解析样例 JSON。</summary>
    public class StoryLoaderTests
    {
        [Test]
        public void ParsesTheSampleStory()
        {
            var story = StoryLoader.Parse(FallbackStory.Json);
            Assert.AreEqual(1, story.schemaVersion);
            Assert.AreEqual("p01", story.startPage);
            Assert.AreEqual(2, story.acts.Count);
            Assert.AreEqual(6, story.pages.Count);   // p01、p02、p03、p03x、p04、p05
            Assert.AreEqual(3, story.nodes.Count);
            Assert.AreEqual(2, story.cards.Count);

            var p01 = story.pages["p01"];
            Assert.AreEqual("act1", p01.act);
            CollectionAssert.AreEqual(new[] { "k01" }, p01.unlockCards);
            Assert.AreEqual("n01", p01.next);

            var n02 = story.nodes["n02"];
            Assert.AreEqual(NodeKinds.Knowledge, n02.kind);
            Assert.AreEqual("k02", n02.card);
            Assert.AreEqual(2, n02.options.Count);

            var n03 = story.nodes["n03"];
            Assert.AreEqual(NodeKinds.Code, n03.kind);
            Assert.AreEqual("hello_world", n03.programRef);
            Assert.AreEqual(0, n03.options.Count);
            Assert.AreEqual("p05", n03.leadsTo);

            Assert.AreEqual("p05", story.ending.page);
            Assert.AreEqual("零件市场的老板后来成了你的常客。", story.ending.epilogue.variants[0].text);
            Assert.AreEqual("这段暑假过去，你的 Mark-8 亮了起来。", story.ending.epilogue.@default);
        }

        [Test]
        public void MissingFieldThrowsWithPath()
        {
            // 砍掉知识节点的 feedback.pages，应抛出带字段路径的异常。
            var json = FallbackStory.Json.Replace(
                "\"feedback\": { \"pages\": [\"p03x\"], \"explain\": \"8080 是 1974 年 4 月才发布的后续产品。\" }",
                "\"feedback\": { \"pages\": [], \"explain\": \"\" }");
            var ex = Assert.Throws<StoryFormatException>(() => StoryLoader.Parse(json));
            StringAssert.Contains("nodes.n02.options[1].feedback.pages", ex.Message);
        }

        [Test]
        public void WrongFieldTypeThrowsWithPath()
        {
            var json = FallbackStory.Json.Replace("\"schemaVersion\": 1", "\"schemaVersion\": \"one\"");
            var ex = Assert.Throws<StoryFormatException>(() => StoryLoader.Parse(json));
            StringAssert.Contains("schemaVersion", ex.Message);
        }

        [Test]
        public void UnknownKindThrowsWithPath()
        {
            var json = FallbackStory.Json.Replace("\"kind\": \"code\"", "\"kind\": \"quiz\"");
            var ex = Assert.Throws<StoryFormatException>(() => StoryLoader.Parse(json));
            StringAssert.Contains("nodes.n03.kind", ex.Message);
        }

        [Test]
        public void SaveRoundTripsThroughJson()
        {
            var save = SaveData.CreateFresh();
            save.currentPageId = "p02";
            save.visitedPageIds.Add("p01");
            save.visitedPageIds.Add("p02");
            save.marks.Add("market");
            save.unlockedCardIds.Add("k01");
            save.chosenOptionIds["n01"] = "n01a";
            save.programSlotChoices["s1"] = "s1a";
            save.freeModeUnlocked = false;

            var json = StoryLoader.SaveToJson(save);
            var restored = StoryLoader.SaveFromJson(json);
            Assert.AreEqual("p02", restored.currentPageId);
            Assert.AreEqual(2, restored.visitedPageIds.Count);
            Assert.AreEqual("market", restored.marks[0]);
            Assert.AreEqual("k01", restored.unlockedCardIds[0]);
            Assert.AreEqual("n01a", restored.chosenOptionIds["n01"]);
            Assert.AreEqual("s1a", restored.programSlotChoices["s1"]);
            Assert.IsFalse(restored.freeModeUnlocked);
        }
    }
}
