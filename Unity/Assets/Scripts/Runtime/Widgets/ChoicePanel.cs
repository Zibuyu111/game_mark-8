using System;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 选项面板：问题加最多 4 个选项按钮，数字键 1 到 4 等价于点击。
    /// 选项占用对白区，角色画面保持可见。
    /// 选中后把选项 id 通过 OptionSelected 回传给页面管理器。
    /// </summary>
    public sealed class ChoicePanel : MonoBehaviour, Ui.IComicWidget
    {

        /// <summary>玩家选定了一个选项。</summary>
        public event Action<string> OptionSelected;

        private Text prompt;
        private readonly Button[] buttons = new Button[4];
        private readonly Text[] buttonLabels = new Text[4];
        private readonly string[] optionIds = new string[4];
        private int optionCount;

        public void Build(Transform parent)
        {
            var root = UiKit.Stretch(parent, "Root");
            UiKit.Take(root, Vector2.zero, new Vector2(1f, .21f), Vector2.zero, Vector2.zero);
            UiKit.Background(root, new Color32(26, 27, 33, 255));

            prompt = UiKit.Label(root, "Prompt", string.Empty, 26, TextAnchor.MiddleLeft,
                new Vector2(.13f, .67f), new Vector2(.87f, .98f),
                Vector2.zero, Vector2.zero, UiKit.PaperColor);

            for (int i = 0; i < buttons.Length; i++)
            {
                int number = i + 1;
                var button = UiKit.Button(root, "Option" + number, string.Empty, "choice_" + number,
                    () => Choose(number - 1),
                    Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, 23);
                float x = i % 2 == 0 ? .13f : .507f;
                float right = i % 2 == 0 ? .493f : .87f;
                float y = i < 2 ? .38f : .08f;
                UiKit.Take((RectTransform)button.transform, new Vector2(x, y), new Vector2(right, y + .25f),
                    Vector2.zero, Vector2.zero);
                buttons[i] = button;
                buttonLabels[i] = button.GetComponentInChildren<Text>();
                buttonLabels[i].resizeTextForBestFit = true;
                buttonLabels[i].resizeTextMinSize = 15;
                buttonLabels[i].resizeTextMaxSize = 23;
                button.gameObject.SetActive(false);
            }

            gameObject.SetActive(false);
        }

        /// <summary>出示一个节点的选项（最多 4 个）。</summary>
        public void Show(NodeData node)
        {
            if (node == null)
            {
                Hide();
                return;
            }
            prompt.text = node.prompt ?? string.Empty;
            optionCount = 0;
            var options = node.options;
            int shown = options == null ? 0 : Mathf.Min(options.Count, buttons.Length);
            for (int i = 0; i < shown; i++)
            {
                var option = options[i];
                if (option == null) continue;
                optionIds[i] = option.id;
                if (buttonLabels[i] != null) buttonLabels[i].text = (i + 1) + ". " + (option.label ?? option.id);
                buttons[i].gameObject.SetActive(true);
                optionCount++;
            }
            for (int i = shown; i < buttons.Length; i++)
            {
                optionIds[i] = null;
                buttons[i].gameObject.SetActive(false);
            }
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public Func<bool> KeyboardActive { get; set; } = () => true;

        private void Choose(int index)
        {
            if (!gameObject.activeSelf || index < 0 || index >= optionCount) return;
            var id = optionIds[index];
            if (string.IsNullOrEmpty(id)) return;
            if (OptionSelected != null) OptionSelected(id);
        }

        private void Update()
        {
            if (!gameObject.activeSelf || !KeyboardActive()) return;
            for (int i = 0; i < 4; i++)
            {
                var alpha = KeyCode.Alpha1 + i;
                var keypad = KeyCode.Keypad1 + i;
                if (Input.GetKeyDown(alpha) || Input.GetKeyDown(keypad))
                {
                    Choose(i);
                    return;
                }
            }
        }
    }
}
