using System.Collections;
using System.IO;
using Mark8Comic.Runtime;
using Mark8Comic.Runtime.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mark8Comic.Tests.PlayMode
{
    /// <summary>
    /// 启动时什么时候显示标题画面：第一次打开要显示；游戏一启动就会写一份崭新的存档，
    /// 只在标题画面看了看就退出，下次打开还是要显示标题，不能直接跳进第一页。
    /// </summary>
    public class StartupTitleTest
    {
        private ComicApp app;

        [TearDown]
        public void TearDown()
        {
            if (app) app.Saves.Reset();
            if (app) Object.Destroy(app.gameObject);
        }

        private static bool TitleShown(ComicApp app)
        {
            var canvas = app.GetComponentInChildren<Canvas>(true);
            var title = canvas.transform.Find("TitlePanel");
            return title != null && title.gameObject.activeInHierarchy;
        }

        private IEnumerator BootTwice()
        {
            app = new GameObject("App").AddComponent<ComicApp>();
            yield return null;
            yield return null;
            Assert.IsTrue(TitleShown(app), "没有存档：第一次打开显示标题");
            Assert.IsTrue(app.Saves.Exists(), "游戏一启动就写了一份存档");
            Assert.IsTrue(SaveService.IsUntouched(StoryLoader.SaveFromJson(File.ReadAllText(app.Saves.Path))), "刚写的是一份崭新的存档");

            // 只看了一眼标题就关掉游戏（不点开始），再打开一次
            Object.Destroy(app.gameObject);
            yield return null;
            app = new GameObject("App").AddComponent<ComicApp>();
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator QuittingOnTheTitleScreenStillShowsTheTitleNextTime()
        {
            yield return BootTwice();
            Assert.IsTrue(TitleShown(app), "存档里没有任何进度：下次打开还是显示标题");
        }

        [UnityTest]
        public IEnumerator ReadingOnePageIsEnoughToResumeWithoutTheTitle()
        {
            yield return BootTwice();
            Assert.IsTrue(app.Manager.TryAdvance(), "从第一页翻过去");
            float waited = 0f;
            while (app.Manager.IsBusy && waited < 10f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsFalse(SaveService.IsUntouched(app.Manager.Snapshot()), "翻过页的存档算有进度");
            var page = app.Manager.CurrentPageId;

            // 再打开一次：不显示标题，直接回到读到的那一页
            Object.Destroy(app.gameObject);
            yield return null;
            app = new GameObject("App").AddComponent<ComicApp>();
            yield return null;
            yield return null;
            Assert.IsFalse(TitleShown(app), "有进度就不显示标题");
            Assert.AreEqual(page, app.Manager.CurrentPageId, "续读到离开时的那一页");
        }
    }
}
