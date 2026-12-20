using System.Collections.Generic;
using System.Linq;
using Mark8Comic.Core.Programs;
using Mark8Comic.Runtime.Story;
using NUnit.Framework;

namespace Mark8Comic.Tests.EditMode
{
    /// <summary>终章程序数据：拼源码的行序、结构检查、拼装进度。</summary>
    public class ProgramModelTests
    {
        private static ProgramData MakeProgram()
        {
            return new ProgramData
            {
                id = "t",
                title = "T",
                successOutput = "HI",
                slots = new List<SlotData>
                {
                    new SlotData
                    {
                        id = "s1",
                        goal = "g1",
                        options = new List<SlotOption>
                        {
                            new SlotOption { id = "s1a", asm = new List<string> { "MVI A,'H'" }, correct = true },
                            new SlotOption { id = "s1b", asm = new List<string> { "MVI B,'H'" } },
                        },
                    },
                    new SlotData
                    {
                        id = "s2",
                        goal = "g2",
                        pre = new List<string> { "CALL TTYOUT" },
                        options = new List<SlotOption>
                        {
                            new SlotOption { id = "s2a", asm = new List<string> { "MVI A,'I'" }, correct = true },
                            new SlotOption { id = "s2b", asm = new List<string> { "HLT" } },
                        },
                    },
                },
                given = new List<GivenBlock>
                {
                    new GivenBlock { id = "head", asm = new List<string> { "; head", "ORG 0" } },
                    new GivenBlock { id = "tty", where = "tail", asm = new List<string> { "TTYOUT: RET" } },
                    new GivenBlock { id = "end", where = "TAIL", asm = new List<string> { "HLT" } },
                },
            };
        }

        [Test]
        public void SourcesAreHeadThenSlotsThenTail()
        {
            var program = MakeProgram();
            var picks = new Dictionary<string, string> { { "s1", "s1b" }, { "s2", "s2a" } };
            CollectionAssert.AreEqual(new[] { "; head", "ORG 0", "MVI B,'H'", "CALL TTYOUT", "MVI A,'I'", "TTYOUT: RET", "HLT" },
                program.ComposeSources(picks));
        }

        [Test]
        public void UnfilledSlotContributesOnlyItsPreLines()
        {
            var program = MakeProgram();
            // s1 没选：什么都不出；s2 选了错的 s2b：pre 行照出，再出它的源码（错的也照样拼进去，好让模拟器跑给玩家看）
            CollectionAssert.AreEqual(new[] { "; head", "ORG 0", "CALL TTYOUT", "HLT", "TTYOUT: RET", "HLT" },
                program.ComposeSources(new Dictionary<string, string> { { "s2", "s2b" } }));
            CollectionAssert.AreEqual(new[] { "; head", "ORG 0", "CALL TTYOUT", "TTYOUT: RET", "HLT" },
                program.ComposeSources(new Dictionary<string, string>()));
        }

        [Test]
        public void ValidateFlagsBrokenSlots()
        {
            Assert.AreEqual(0, MakeProgram().Validate().Count);

            var twoCorrect = MakeProgram();
            twoCorrect.slots[0].options[1].correct = true;
            Assert.IsTrue(twoCorrect.Validate().Any(p => p.Contains("s1")), "两个 correct 的槽位要报出来");

            var noAsm = MakeProgram();
            noAsm.slots[1].options[1].asm = new List<string>();
            Assert.IsTrue(noAsm.Validate().Any(p => p.Contains("s2/s2b")), "没有源码的选项要报出来");

            var noCorrect = MakeProgram();
            noCorrect.slots[0].options[0].correct = false;
            Assert.AreEqual(1, noCorrect.Validate().Count);
        }

        [Test]
        public void PuzzleOnlyKeepsCorrectPicks()
        {
            var puzzle = new ProgramPuzzle(MakeProgram());
            Assert.IsFalse(puzzle.IsComplete);
            Assert.AreEqual("s1", puzzle.NextUnfilledSlot.id);

            Assert.AreEqual(0, puzzle.Choose("s1", "s1b"), "选错返回 0");
            Assert.IsFalse(puzzle.IsSlotFilled("s1"));
            Assert.AreEqual(1, puzzle.WrongCount);
            Assert.AreEqual("s1", puzzle.NextUnfilledSlot.id, "还在这个槽位上");

            Assert.AreEqual(-1, puzzle.Choose("s1", "nope"), "不存在的选项返回 -1");

            Assert.AreEqual(1, puzzle.Choose("s1", "s1a"), "选对返回 1");
            Assert.AreEqual("s2", puzzle.NextUnfilledSlot.id);
            Assert.AreEqual(1, puzzle.Choose("s2", "s2a"));
            Assert.IsTrue(puzzle.IsComplete);
            Assert.IsNull(puzzle.NextUnfilledSlot);
            CollectionAssert.AreEqual(new[] { "; head", "ORG 0", "MVI A,'H'", "CALL TTYOUT", "MVI A,'I'", "TTYOUT: RET", "HLT" },
                puzzle.ComposeSources());
        }

        [Test]
        public void RestoreTakesOnlyChoicesThatAreCorrect()
        {
            var puzzle = new ProgramPuzzle(MakeProgram());
            puzzle.Restore(new Dictionary<string, string> { { "s1", "s1a" }, { "s2", "s2b" }, { "zz", "s1a" } });
            Assert.IsTrue(puzzle.IsSlotFilled("s1"));
            Assert.IsFalse(puzzle.IsSlotFilled("s2"), "存档里错的选项不收");
            Assert.AreEqual(1, puzzle.FilledCount);
        }

        [Test]
        public void LoaderParsesJsonAndRejectsBrokenStructure()
        {
            const string json = "{\"schemaVersion\":1,\"programs\":[{\"id\":\"hello_world\",\"title\":\"HELLO WORLD\","
                                + "\"successOutput\":\"HELLO WORLD\",\"slots\":[{\"id\":\"s1\",\"goal\":\"g\","
                                + "\"options\":[{\"id\":\"a\",\"asm\":[\"MVI A,1\"],\"correct\":true,\"label\":\"白话\"},"
                                + "{\"id\":\"b\",\"asm\":[\"MVI B,1\"]}]}],\"given\":[{\"id\":\"t\",\"where\":\"tail\",\"asm\":[\"HLT\"]}]}]}";
            var set = ProgramLoader.Parse(json);
            Assert.AreEqual(1, set.programs.Count);
            var program = set.Find("hello_world");
            Assert.IsNotNull(program);
            Assert.IsNotNull(program.target, "target 省略时用 Mark-8 的默认值");
            Assert.AreEqual(500000d, program.target.clockHz);
            Assert.AreEqual("白话", program.slots[0].options[0].DisplayLabel);
            Assert.AreEqual("MVI B,1", program.slots[0].options[1].DisplayLabel, "没有 label 就显示源码");
            CollectionAssert.AreEqual(new[] { "MVI A,1", "HLT" }, program.ComposeSources(new Dictionary<string, string> { { "s1", "a" } }));

            Assert.Throws<ProgramFormatException>(() => ProgramLoader.Parse("{\"schemaVersion\":2,\"programs\":[]}"));
            Assert.Throws<ProgramFormatException>(() => ProgramLoader.Parse("{\"schemaVersion\":1,\"programs\":[{\"id\":\"x\",\"slots\":[]}]}"));
            Assert.Throws<ProgramFormatException>(() => ProgramLoader.Parse("{\"schemaVersion\":1,\"programs\":[{\"id\":\"x\",\"successOutput\":\"A\","
                + "\"slots\":[{\"id\":\"s\",\"options\":[{\"id\":\"a\",\"asm\":[\"HLT\"],\"correct\":true},{\"id\":\"b\",\"asm\":[\"HLT\"],\"correct\":true}]}]}]}"));
        }
    }
}
