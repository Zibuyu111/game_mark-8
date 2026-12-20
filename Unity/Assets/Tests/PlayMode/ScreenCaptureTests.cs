using System.Collections;
using System.IO;
using Mark8Comic.Core.Programs;
using Mark8Comic.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mark8Comic.Tests.PlayMode
{
    /// <summary>
    /// 正式剧本的关键画面各截一张到 Unity/Logs/screens/。标了 [Explicit]，
    /// 只在带 -Graphics 的指定运行里跑（相机渲染到 RenderTexture 再 ReadPixels）。
    /// </summary>
    public class ScreenCaptureTests
    {
        private const int Width = 1920;
        private const int Height = 1080;
        private static readonly string[] Names =
        {
            "01-title", "02-opening-scene", "03-entrance", "04-choice", "05-knowledge-card", "06-detour-page",
            "07-menu", "08-chapters", "09-collection", "10-code-panel", "11-code-printing", "12-code-solved",
            "13-free-mode", "14-ending",
        };

        private ComicApp app;
        private Camera camera;
        private RenderTexture target;
        private string folder;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var holder = new GameObject("App");
            app = holder.AddComponent<ComicApp>();
            camera = app.UiCamera;
            Assert.IsNotNull(camera, "ComicApp 应该自己创建 UI 相机");
            folder = Path.Combine(Application.dataPath, "..", "Logs", "screens");
            Directory.CreateDirectory(folder);
            target = new RenderTexture(Width, Height, 24);
            camera.targetTexture = target;
            yield return null;
            yield return null;
            // 从头开始（清掉可能的旧存档），停在标题画面。
            app.StartNewGame();
            app.ShowTitle();
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            // 截图停在结局页，存档也写在了那里：删掉，别让玩家第一次打开就接着测试的进度。
            if (app) app.Saves.Reset();
            if (app) Object.Destroy(app.gameObject);
            if (target != null)
            {
                target.Release();
                Object.Destroy(target);
            }
        }

        private void Snap(string name)
        {
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
            Debug.Log("CAPTURE " + name);
        }

        private IEnumerator Settle()
        {
            float waited = 0f;
            while ((app.Manager.IsBusy || app.CodePanel.IsRunning) && waited < 12f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsFalse(app.Manager.IsBusy, "翻页没有结束");
            Assert.IsFalse(app.CodePanel.IsRunning, "电传没有打完");
            yield return null;
            yield return null;
        }

        private IEnumerator Advance()
        {
            Assert.IsTrue(app.Manager.TryAdvance(), "在 " + app.Manager.CurrentPageId + " 上前进");
            yield return Settle();
        }

        [Test]
        public void ContinuousDialogueKeepsTheCast()
        {
            var pages = app.LoadStoryData().pages;
            var stage = app.Stage;
            var player = stage.transform.Find("Scene/player").GetComponent<RectTransform>();
            var owner = stage.transform.Find("Scene/sal").GetComponent<RectTransform>();
            stage.ResetScene();
            stage.Show(pages["p01"], true);
            Assert.IsTrue(stage.IsEntering);
            stage.FinishEntrance();
            var settled = player.anchoredPosition;
            stage.Show(pages["p02"], true);
            Assert.IsTrue(owner.gameObject.activeSelf);
            Assert.IsFalse(stage.IsEntering);
            stage.Advance();
            Assert.IsFalse(stage.IsEntering);
            stage.Advance();
            Assert.IsTrue(stage.IsEntering);
            stage.FinishEntrance();
            Assert.IsFalse(owner.gameObject.activeSelf);
            Assert.AreEqual(settled, player.anchoredPosition);
            stage.Show(pages["p08"], true);
            stage.FinishEntrance();
            stage.Advance();
            Assert.IsFalse(player.gameObject.activeSelf);
            Assert.IsFalse(owner.gameObject.activeSelf);
            stage.Advance();
            Assert.IsFalse(stage.IsEntering);
            Assert.IsTrue(owner.gameObject.activeSelf);
            stage.Show(pages["p15"], true);
            stage.FinishEntrance();
            stage.Advance();
            stage.Show(pages["p16"], true);
            Assert.IsFalse(stage.IsEntering);
            stage.Show(pages["p17"], true);
            Assert.IsFalse(stage.IsEntering);
            stage.Show(pages["p19"], true);
            Assert.IsFalse(stage.IsEntering);
            stage.Show(pages["p24"], true);
            Assert.IsFalse(stage.IsEntering);
        }

        [Explicit, Category("Capture")]
        [UnityTest]
        public IEnumerator CaptureScreens()
        {
            Assert.IsTrue(app.Manager.StoryLoaded, "正式剧本应已加载");
            Assert.AreEqual("p01", app.Manager.CurrentPageId);

            // 01 标题
            Snap("01-title");

            app.ConfirmTitle();
            Assert.IsTrue(app.Stage.IsEntering);
            yield return new WaitForSeconds(.25f);
            Snap("03-entrance");
            while (app.Stage.IsEntering) yield return null;
            Snap("02-opening-scene");

            Assert.IsTrue(app.Advance());
            yield return Settle();
            Assert.AreEqual("p02", app.Manager.CurrentPageId);

            // 04 选项面板（p02 的下一格是剧情节点）
            yield return Advance();
            Assert.IsTrue(app.Manager.HasPendingChoice);
            Snap("04-choice");

            // 05 知识卡：走俱乐部这条，p04 解锁 k05
            app.Manager.ChooseOption("n01b");
            yield return Settle();
            Assert.AreEqual("p04", app.Manager.CurrentPageId);
            Snap("05-knowledge-card");
            app.CloseAllPanels();
            yield return null;

            // 06 岔子页：资料包里没有零件
            app.Manager.JumpToPage("p06");
            yield return Advance();
            Assert.AreEqual("n02", app.Manager.CurrentPendingNodeId);
            app.Manager.ChooseOption("n02b");
            yield return Settle();
            Assert.AreEqual("p06x", app.Manager.CurrentPageId);
            Snap("06-detour-page");

            // 07 菜单；08 章节；09 知识卡集
            app.OpenMenu();
            yield return null;
            Snap("07-menu");
            app.CloseMenu();
            app.Manager.JumpToPage("p10");
            yield return null;
            app.OpenChapterSelect();
            yield return null;
            Snap("08-chapters");
            app.CloseAllPanels();
            yield return null;
            app.OpenCollection();
            yield return null;
            Snap("09-collection");
            app.CloseAllPanels();
            yield return null;

            // 10–12 终章稿纸、打印过程和成功状态
            ProgramData program = app.LoadProgramSet().Find("hello_world");
            Assert.IsNotNull(program, "program.json 要在 StreamingAssets 里");
            app.Manager.JumpToPage("p22");
            yield return Advance();
            Assert.IsTrue(app.CodePanel.IsTyping);
            var main = new System.Collections.Generic.List<string>();
            foreach (var slot in program.slots) main.AddRange(slot.CorrectOption.asm);
            app.CodePanel.EditorText = string.Join("\n", main);
            yield return null;
            Snap("10-code-panel");

            Assert.IsTrue(app.CodePanel.CanRun);
            app.CodePanel.ClickRun();
            yield return new WaitForSeconds(0.75f);
            Snap("11-code-printing");
            yield return Settle();
            Assert.IsTrue(app.CodePanel.Solved);
            Snap("12-code-solved");

            // 13 自由编写
            app.CodePanel.ShowFreeMode();
            app.CodePanel.RunFree();
            yield return Settle();
            yield return null;
            Snap("13-free-mode");
            app.CloseAllPanels();
            yield return null;

            // 14 结局：尾声面板叠在结局页上，带“自由编写”按钮
            app.Manager.JumpToPage("p24");
            yield return null;
            yield return null;
            Assert.IsTrue(app.Manager.Ended);
            Snap("14-ending");

            camera.targetTexture = null;
            foreach (var name in Names)
            {
                Assert.IsTrue(File.Exists(Path.Combine(folder, name + ".png")), "截图没落盘：" + name);
            }
            Debug.Log("CAPTURE_DONE dir=" + folder);
        }
    }
}
