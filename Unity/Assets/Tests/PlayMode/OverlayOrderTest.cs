using System.Collections;
using System.Text;
using Mark8Comic.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Mark8Comic.Tests.PlayMode
{
    /// <summary>
    /// 绘制顺序和开关面板：页面显示区垫底，标题、选项这些盖在页面上的界面真的画在页面之上；
    /// 关掉全部面板之后一个都不剩，关掉章节列表回到菜单。
    /// </summary>
    public class OverlayOrderTest
    {
        private ComicApp app;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            app = new GameObject("App").AddComponent<ComicApp>();
            yield return null;
            yield return null;
            app.StartNewGame();
            app.ShowTitle();
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (app) app.Saves.Reset();
            if (app) Object.Destroy(app.gameObject);
        }

        private static string Describe(Transform t)
        {
            var rt = t as RectTransform;
            var sb = new StringBuilder();
            sb.Append(t.name).Append(t.gameObject.activeInHierarchy ? " [on] " : " [off] ");
            if (rt != null)
            {
                var c = new Vector3[4];
                rt.GetWorldCorners(c);
                sb.Append("size ").Append(rt.rect.size).Append(" world ");
                sb.Append(c[0]).Append("..").Append(c[2]);
            }
            var canvas = t.GetComponent<Canvas>();
            if (canvas != null) sb.Append(" CANVAS override=").Append(canvas.overrideSorting).Append(" order=").Append(canvas.sortingOrder);
            foreach (var g in t.GetComponents<Graphic>()) sb.Append(" graphic:").Append(g.GetType().Name).Append(" depth=").Append(g.depth).Append(" color=").Append(g.color);
            return sb.ToString();
        }

        [UnityTest]
        public IEnumerator PagesSitUnderEveryPanel()
        {
            var canvas = app.GetComponentInChildren<Canvas>(true);
            Assert.IsNotNull(canvas);
            yield return null;
            Assert.AreEqual("Viewport", canvas.transform.GetChild(0).name, "页面显示区画在最底下");
            Assert.AreEqual("NavBar", canvas.transform.GetChild(1).name, "翻页箭头画在页面上面、所有面板下面");
            var title = canvas.transform.Find("TitlePanel");
            Assert.IsNotNull(title);
            Assert.IsTrue(title.gameObject.activeInHierarchy, "标题画面是显示状态");
            Assert.Greater(title.GetSiblingIndex(), canvas.transform.Find("Viewport").GetSiblingIndex(), "标题画面画在页面之上");
            Assert.Greater(canvas.transform.Find("ChoicePanel").GetSiblingIndex(), canvas.transform.Find("Viewport").GetSiblingIndex());
            Assert.Greater(canvas.transform.Find("CodePanel").GetSiblingIndex(), canvas.transform.Find("EndingPanel").GetSiblingIndex(),
                "自由编写从结局画面打开，编程面板要画在结局面板上面");
            Assert.Greater(title.GetComponentsInChildren<Graphic>().Length, 0);

            // 关掉全部面板后没有一个是开着的：关章节列表不会把菜单又打开
            app.OpenMenu();
            app.OpenChapterSelect();
            Assert.IsTrue(app.AnyPanelOpen);
            app.CloseAllPanels();
            Assert.IsFalse(app.AnyPanelOpen, "关闭全部面板之后不该有面板开着");
            // 从菜单打开章节列表再关掉，回到菜单
            app.OpenMenu();
            app.OpenChapterSelect();
            app.CloseChapterSelect();
            Assert.IsTrue(app.MenuOpen, "关掉章节列表回到菜单");
        }
    }
}
