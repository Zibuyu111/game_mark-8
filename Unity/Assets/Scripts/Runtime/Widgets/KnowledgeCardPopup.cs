using System;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 知识卡弹层：先显示 short，点“查看详解”看 long，标出 tag（史实/演绎），
    /// 右上角关闭。素材缺了就用纯色块顶上。
    /// </summary>
    public sealed class KnowledgeCardPopup : MonoBehaviour, Ui.IComicWidget
    {
        public event Action Closed;

        private Text title;
        private Text tagLabel;
        private Image tagImage;
        private Text body;
        private Button detailButton;
        private CardData current;
        private bool showingLong;

        public void Build(Transform parent)
        {
            UiKit.Stretch(transform, "Backdrop").gameObject.AddComponent<Image>().color = UiKit.BackdropColor;

            var card = UiKit.Anchored(transform, "Card",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(760f, 620f), Vector2.zero);
            UiKit.Background(card, UiKit.PaperColor, "ui_card");

            title = UiKit.Label(card, "Title", string.Empty, 30, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(28f, -86f), new Vector2(-150f, -24f), UiKit.InkColor);

            var tagRt = UiKit.Anchored(card, "Tag", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(110f, 44f), new Vector2(-104f, -40f));
            tagImage = UiKit.Background(tagRt, UiKit.FactColor, "tag_fact");
            tagLabel = UiKit.Label(tagRt, "TagLabel", string.Empty, 20, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, UiKit.PaperColor);
            tagLabel.raycastTarget = false;

            body = UiKit.Label(card, "Body", string.Empty, 24, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(28f, -540f), new Vector2(-28f, -150f), UiKit.InkColor);

            detailButton = UiKit.Button(card, "Detail", "查看详解", "card_detail",
                ToggleLong,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(240f, 72f), new Vector2(0f, 24f), 24);

            UiKit.Button(card, "Close", "×", "card_close", Hide,
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(64f, 64f), new Vector2(-36f, -36f), 30);
        gameObject.SetActive(false);
        }

        /// <summary>展示一张知识卡（先 short）。</summary>
        public void Show(CardData card)
        {
            current = card;
            showingLong = false;
            if (card == null)
            {
                Hide();
                return;
            }
            title.text = card.title ?? string.Empty;
            RefreshTag(card.tag);
            body.text = card.@short ?? string.Empty;
            bool hasLong = card.@long != null && card.@long.Length > 0;
            detailButton.gameObject.SetActive(hasLong);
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

        private void ToggleLong()
        {
            showingLong = !showingLong;
            if (current == null) return;
            if (showingLong)
            {
                body.text = string.Join("\n\n", current.@long);
                if (detailButton.GetComponentInChildren<Text>() != null)
                {
                    detailButton.GetComponentInChildren<Text>().text = "回到简介";
                }
            }
            else
            {
                body.text = current.@short ?? string.Empty;
                if (detailButton.GetComponentInChildren<Text>() != null)
                {
                    detailButton.GetComponentInChildren<Text>().text = "查看详解";
                }
            }
        }

        private void RefreshTag(string tag)
        {
            tagLabel.text = string.IsNullOrEmpty(tag) ? string.Empty : tag;
            bool fact = tag == CardTags.Fact;
            var sprite = UiKit.LoadUiSprite(fact ? "tag_fact" : "tag_fiction");
            if (sprite != null)
            {
                tagImage.sprite = sprite;
                tagImage.color = Color.white;
            }
            else
            {
                tagImage.sprite = UiKit.WhiteSprite;
                tagImage.color = fact ? UiKit.FactColor : UiKit.FictionColor;
            }
        }
    }
}
