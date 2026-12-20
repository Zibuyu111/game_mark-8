using System.Collections;
using System.Collections.Generic;
using Mark8Comic.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Mark8Comic.Tests.PlayMode
{
    /// <summary>
    /// 单页模式 TurnPageBook：向后翻、向前翻、Show 跳页，
    /// 并锁定翻页窗口的映射（照探针 TurnPageBookProbe.cs）。
    /// </summary>
    public class TurnPageBookTests
    {
        private const int Pages = 4;

        private GameObject root;
        private Book book;
        private TurnPageBook adapter;
        private Sprite[] pages;
        private Sprite paperBack;
        private readonly List<string> events = new List<string>();

        private static Sprite Solid(Color32 color)
        {
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var pixels = new Color32[64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
        }

        private IEnumerator SetUp()
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root = canvasObject;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            var viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.SetParent(canvasObject.transform, false);
            viewportRect.anchorMin = new Vector2(0.5f, 0f);
            viewportRect.anchorMax = new Vector2(1f, 1f);
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;

            var prefab = Resources.Load<GameObject>("Book");
            Assert.IsNotNull(prefab, "Book.prefab 不在 Resources 里");
            var bookObject = Object.Instantiate(prefab, viewportRect, false);
            var rect = bookObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1440f, 960f);
            rect.anchoredPosition = new Vector2(-360f, 0f);
            book = bookObject.GetComponent<Book>();

            pages = new[]
            {
                Solid(new Color32(230, 90, 60, 255)),
                Solid(new Color32(80, 170, 220, 255)),
                Solid(new Color32(120, 200, 90, 255)),
                Solid(new Color32(240, 210, 110, 255)),
            };
            paperBack = Solid(new Color32(235, 225, 200, 255));
            adapter = bookObject.AddComponent<TurnPageBook>();
            adapter.Initialize(book, paperBack);
            adapter.TurnStarted += (from, to) => events.Add("start " + from + ">" + to);
            adapter.TurnEnded += to => events.Add("end " + to);
            adapter.SetPages(pages);
            adapter.Show(1);

            // Book.Start() 下一帧才初始化几何量；实例化之后不要在同一帧翻页。
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (root) Object.Destroy(root);
        }

        private IEnumerator WaitForTurn()
        {
            float waited = 0f;
            while (adapter.IsTurning && waited < 8f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(adapter.IsTurning, "翻页没有在 8 秒内结束");
        }

        [UnityTest]
        public IEnumerator NextThenPrevLandOnTheExpectedPage()
        {
            yield return SetUp();
            Assert.AreEqual(1, adapter.CurrentIndex);
            Assert.AreSame(pages[1], book.RightNext.sprite);

            events.Clear();
            Assert.IsTrue(adapter.NextPage());
            yield return WaitForTurn();
            Assert.AreEqual(2, adapter.CurrentIndex);
            Assert.AreSame(pages[2], book.RightNext.sprite);
            CollectionAssert.AreEqual(new[] { "start 1>2", "end 2" }, events);

            events.Clear();
            Assert.IsTrue(adapter.PrevPage());
            yield return WaitForTurn();
            Assert.AreEqual(1, adapter.CurrentIndex);
            Assert.AreSame(pages[1], book.RightNext.sprite);
            CollectionAssert.AreEqual(new[] { "start 2>1", "end 1" }, events);
        }

        [UnityTest]
        public IEnumerator TheEndsOfTheBookRefuseToTurn()
        {
            yield return SetUp();
            adapter.Show(Pages - 1);
            yield return null;
            Assert.IsFalse(adapter.NextPage(), "最后一页不能再向后翻");
            Assert.IsFalse(adapter.IsTurning);

            adapter.Show(0);
            yield return null;
            Assert.IsFalse(adapter.PrevPage(), "第一页不能再向前翻");
            Assert.IsFalse(adapter.IsTurning);

            adapter.Show(Pages - 1);
            Assert.IsTrue(adapter.PrevPage());
            yield return WaitForTurn();
            Assert.AreEqual(Pages - 2, adapter.CurrentIndex);
            Assert.AreSame(pages[Pages - 2], book.RightNext.sprite);
        }

        [UnityTest]
        public IEnumerator ShowJumpsWithoutATurn()
        {
            yield return SetUp();
            events.Clear();
            adapter.Show(3);
            yield return null;
            Assert.AreEqual(3, adapter.CurrentIndex);
            Assert.AreSame(pages[3], book.RightNext.sprite);
            Assert.AreEqual(0, events.Count, "Show 不该触发翻页事件");
            Assert.IsFalse(adapter.IsTurning);
        }

        [UnityTest]
        public IEnumerator TurningIsRefusedOnTheSameFrameAsInstantiation()
        {
            // 不等帧：几何量还没就绪，翻页必须被拒绝而不是除零。
            var canvasObject = new GameObject("Canvas2", typeof(Canvas));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var viewport = new GameObject("Viewport2", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(canvasObject.transform, false);
            var prefab = Resources.Load<GameObject>("Book");
            var bookObject = Object.Instantiate(prefab, viewport.transform, false);
            var fresh = bookObject.AddComponent<TurnPageBook>();
            fresh.Initialize(bookObject.GetComponent<Book>(), paperBack);
            fresh.SetPages(pages);
            fresh.Show(0);
            Assert.IsFalse(fresh.NextPage(), "实例化当帧不该翻页");
            Object.Destroy(canvasObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TurnWindowFollowsTheProbeMapping()
        {
            yield return SetUp();
            // 探针映射：A=2，bookPages 长度 5。
            Assert.AreEqual(TurnPageBook.Anchor + 3, book.bookPages.Length);
            Assert.AreEqual(2, book.currentPage);
            Assert.AreEqual(paperBack, book.bookPages[1], "slots[A-1] 是纸背（向前翻时掀起的那一面）");
            Assert.AreEqual(pages[0], book.bookPages[0], "slots[A-2] 是向前翻之后露出的页");
            Assert.AreEqual(pages[1], book.bookPages[2], "slots[A] 是当前页");
            Assert.AreEqual(paperBack, book.bookPages[3], "slots[A+1] 是向后翻时掀起的那一面（纸背）");
            Assert.AreEqual(pages[2], book.bookPages[4], "slots[A+2] 是向后翻后露出的页");

            adapter.Show(0);
            yield return null;
            Assert.AreEqual(book.background, book.bookPages[0], "第一页前面没有页，用 background");
            Assert.AreEqual(pages[1], book.bookPages[4], "slots[A+2] 是下一页");

            adapter.Show(Pages - 1);
            yield return null;
            Assert.AreEqual(book.background, book.bookPages[4], "最后一页后面没有页，用 background");

            adapter.Show(1);
            Assert.IsTrue(adapter.PrevPage());
            yield return WaitForTurn();
            Assert.AreEqual(paperBack, book.bookPages[3]);
            Assert.AreEqual(pages[0], book.bookPages[2], "翻完之后静态页换成新的当前页");
            Assert.AreSame(pages[0], book.RightNext.sprite);
        }
    }
}
