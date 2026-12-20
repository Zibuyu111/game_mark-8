using System;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 鼠标翻页：页面两侧的上一页、下一页箭头，右上角的菜单按钮。
    /// 键盘（方向键、回车、Esc）走 InputController，两边等价。只抛事件。
    /// </summary>
    public sealed class NavBar : MonoBehaviour, Ui.IComicWidget
    {
        public event Action NextRequested;
        public event Action PreviousRequested;
        public event Action MenuRequested;

        private Button next;
        private Button previous;

        public Button NextButton
        {
            get { return next; }
        }

        public Button PreviousButton
        {
            get { return previous; }
        }

        public void Build(Transform parent)
        {
            previous = SpriteButton("Previous", "arrow_left", "nav_previous", () => { if (PreviousRequested != null) PreviousRequested(); },
                new Vector2(.054f, .107f));
            next = SpriteButton("Next", "arrow_right", "nav_next", () => { if (NextRequested != null) NextRequested(); },
                new Vector2(.946f, .107f));
            var menu = UiKit.Button(transform, "Menu", "菜单", "nav_menu", () => { if (MenuRequested != null) MenuRequested(); },
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(132f, 60f), new Vector2(-28f, -24f), 24);
            menu.gameObject.name = "Menu";
        }

        private Button SpriteButton(string name, string spriteName, string widgetId, Action onClick, Vector2 anchor)
        {
            var rt = UiKit.Anchored(transform, name, anchor, new Vector2(0.5f, 0.5f), new Vector2(76f, 76f), Vector2.zero);
            var image = UiKit.Background(rt, new Color(0.20f, 0.14f, 0.09f), spriteName);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.92f, 0.75f);
            colors.pressedColor = new Color(0.8f, 0.7f, 0.55f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                UiKit.ReportClick(widgetId);
                if (onClick != null) onClick();
            });
            return button;
        }

        /// <summary>翻页动画中把箭头按灰，提示现在点不动。</summary>
        public void SetTurning(bool turning)
        {
            if (next != null) next.interactable = !turning;
            if (previous != null) previous.interactable = !turning;
        }
    }
}
