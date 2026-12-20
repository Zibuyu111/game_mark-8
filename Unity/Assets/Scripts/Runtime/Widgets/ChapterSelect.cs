using System;
using System.Collections.Generic;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 章节选择：列出四幕，已经走到过的可以点，点一下跳到那一幕的第一页。停在屏幕左侧。
    /// </summary>
    public sealed class ChapterSelect : MonoBehaviour, Ui.IComicWidget
    {
        /// <summary>玩家点了某一幕。</summary>
        public event Action<string> ActSelected;
        public event Action Closed;

        private const float RowHeight = 112f;
        private const float RowGap = 16f;
        private const float ListTop = 150f;

        private RectTransform listRoot;
        private Text emptyHint;

        public void Build(Transform parent)
        {
            var panel = UiKit.Anchored(transform, "Panel",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(600f, 1080f), Vector2.zero);
            UiKit.Background(panel, UiKit.PanelColor, "ui_panel");

            UiKit.Label(panel, "Title", "章节", 34, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, -96f), new Vector2(-110f, -28f), UiKit.PaperColor);
            UiKit.Label(panel, "Hint", "点一幕，从它的第一页读起。没走到过的幕还不能选。", 20, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, -132f), new Vector2(-110f, -92f), new Color(0.90f, 0.80f, 0.62f));
            UiKit.Button(panel, "Close", "×", "chapter_close", Hide,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(64f, 64f), new Vector2(-28f, -28f), 30);

            emptyHint = UiKit.Label(panel, "EmptyHint", "还没有走过的章节。", 22, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(40f, 40f), new Vector2(-40f, -200f),
                new Color(0.9f, 0.85f, 0.75f, 0.7f));

            listRoot = new GameObject("List", typeof(RectTransform)).GetComponent<RectTransform>();
            listRoot.SetParent(panel, false);
            // 标题和说明下面的整块：列表从这里往下排
            UiKit.Take(listRoot, Vector2.zero, Vector2.one, new Vector2(40f, 40f), new Vector2(-40f, -ListTop));
            gameObject.SetActive(false);
        }

        /// <summary>刷新幕的列表：走到过的能点。</summary>
        public void SetActs(IReadOnlyList<ComicPageManager.ActEntry> acts)
        {
            foreach (Transform child in listRoot) Destroy(child.gameObject);
            bool any = acts != null && acts.Count > 0;
            if (emptyHint != null) emptyHint.gameObject.SetActive(!any);
            if (!any) return;

            for (int i = 0; i < acts.Count; i++)
            {
                var act = acts[i];
                string state = !act.Reached ? "还没走到" : act.Current ? "正在读" : "走过";
                var label = "第 " + (i + 1) + " 幕 · " + (act.Name ?? act.Id) + "\n" + state;
                var button = UiKit.Button(listRoot, "Act" + (i + 1), label, "chapter_" + act.Id,
                    act.Reached ? (Action)(() => Select(act.Id)) : null,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(520f, RowHeight), new Vector2(0f, -(i * (RowHeight + RowGap))), 24,
                    act.Reached ? (Color?)null : new Color(0.36f, 0.31f, 0.27f));
                var text = button.GetComponentInChildren<Text>();
                // 第一行幕名、第二行状态
                text.supportRichText = true;
                text.lineSpacing = 2f;
                var badge = UiKit.Anchored(button.transform, "Badge", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(120f, 60f), new Vector2(16f, 0f));
                var badgeImage = badge.gameObject.AddComponent<Image>();
                badgeImage.sprite = UiKit.LoadUiSprite("act_" + (i + 1));
                badgeImage.color = act.Reached ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
                badgeImage.raycastTarget = false;
                UiKit.Take(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(150f, 10f), new Vector2(-16f, -10f));
                text.alignment = TextAnchor.MiddleLeft;
                if (act.Current) button.image.color = new Color(1f, 0.93f, 0.70f);
                if (!act.Reached) button.interactable = false;
            }
        }

        public void Show()
        {
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            // 已经藏着就什么都不做：Closed 只在真的从显示变成隐藏时发一次，
            // 不然“打开菜单时顺手收起列表 → 回到菜单 → 又收起”会来回调个没完。
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            if (Closed != null) Closed();
        }

        private void Select(string actId)
        {
            if (ActSelected != null) ActSelected(actId);
        }
    }
}
