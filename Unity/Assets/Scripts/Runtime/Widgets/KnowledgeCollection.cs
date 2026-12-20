using System;
using System.Collections.Generic;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 知识卡集：已经解锁的知识卡列表，点一张弹出来看详解。停在屏幕右侧。
    /// </summary>
    public sealed class KnowledgeCollection : MonoBehaviour, Ui.IComicWidget
    {
        /// <summary>玩家点开了一张卡（带整张卡的数据，给弹层用）。</summary>
        public event Action<CardData> CardSelected;
        public event Action Closed;

        private const float RowHeight = 96f;
        private const float RowGap = 14f;
        private const float ListTop = 150f;

        private RectTransform listRoot;
        private Text emptyHint;

        public void Build(Transform parent)
        {
            var panel = UiKit.Anchored(transform, "Panel",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(600f, 1080f), Vector2.zero);
            UiKit.Background(panel, UiKit.PanelColor, "ui_panel");

            UiKit.Label(panel, "Title", "知识卡集", 34, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, -96f), new Vector2(-110f, -28f), UiKit.PaperColor);
            UiKit.Label(panel, "Hint", "读漫画时收集到的卡。点一张看详解。", 20, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(40f, -132f), new Vector2(-110f, -92f), new Color(0.90f, 0.80f, 0.62f));
            UiKit.Button(panel, "Close", "×", "collection_close", Hide,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(64f, 64f), new Vector2(-28f, -28f), 30);

            emptyHint = UiKit.Label(panel, "EmptyHint", "还没有收集到知识卡。", 22, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(40f, 40f), new Vector2(-40f, -200f),
                new Color(0.9f, 0.85f, 0.75f, 0.7f));

            listRoot = new GameObject("List", typeof(RectTransform)).GetComponent<RectTransform>();
            listRoot.SetParent(panel, false);
            // 标题和说明下面的整块：列表从这里往下排
            UiKit.Take(listRoot, Vector2.zero, Vector2.one, new Vector2(40f, 40f), new Vector2(-40f, -ListTop));
            gameObject.SetActive(false);
        }

        /// <summary>刷新已解锁的知识卡列表。</summary>
        public void SetCards(IReadOnlyList<CardData> cards)
        {
            foreach (Transform child in listRoot) Destroy(child.gameObject);
            bool any = cards != null && cards.Count > 0;
            if (emptyHint != null) emptyHint.gameObject.SetActive(!any);
            if (!any) return;

            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null) continue;
                var label = (card.title ?? "知识卡") + (string.IsNullOrEmpty(card.tag) ? string.Empty : "   [" + card.tag + "]");
                var row = new GameObject("Card" + i, typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(listRoot, false);
                UiKit.Take(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(-260f, -(i * (RowHeight + RowGap) + RowHeight)), new Vector2(260f, -(i * (RowHeight + RowGap))));
                var image = UiKit.Box(row, UiKit.PaperColor);
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                var colors = button.colors;
                colors.highlightedColor = new Color(1f, 0.95f, 0.80f);
                colors.pressedColor = new Color(0.92f, 0.80f, 0.55f);
                button.colors = colors;
                CardData current = card;
                button.onClick.AddListener(() =>
                {
                    UiKit.ReportClick("collection_card");
                    Select(current);
                });
                var text = UiKit.Label(row, "Label", label, 24, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, new Vector2(24f, 0f), new Vector2(-24f, 0f), UiKit.InkColor);
                text.raycastTarget = false;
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

        private void Select(CardData card)
        {
            if (CardSelected != null) CardSelected(card);
        }
    }
}
