using System;
using UnityEngine;

namespace Mark8Comic.Runtime
{
    /// <summary>
    /// 键盘输入：左右方向键（上一页、下一页）、回车或空格（前进）、Esc 菜单、F11 或 Alt+回车切换全屏。
    /// 数字键 1 到 4 由 ChoicePanel 自己处理；鼠标点击走 UGUI 按钮。
    /// 翻页动画进行中的输入在 ComicPageManager 里被忽略。不做触屏。
    /// </summary>
    public sealed class InputController : MonoBehaviour
    {
        /// <summary>标题、菜单、知识卡集等面板打开时返回 false，翻页键不起作用。Esc 不受它限制。</summary>
        public Func<bool> gate = () => true;

        public event Action PreviousRequested;
        public event Action NextRequested;
        public event Action AdvanceRequested;
        public event Action MenuToggled;

        private void Update()
        {
            // F11 或 Alt+回车：全屏和窗口之间切换
            if (Input.GetKeyDown(KeyCode.F11) || (Input.GetKey(KeyCode.LeftAlt) && Input.GetKeyDown(KeyCode.Return)))
            {
                Screen.fullScreen = !Screen.fullScreen;
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (MenuToggled != null) MenuToggled();
                return;
            }
            if (gate == null || !gate()) return;
            if (Input.GetKeyDown(KeyCode.LeftArrow))
            {
                if (PreviousRequested != null) PreviousRequested();
            }
            if (Input.GetKeyDown(KeyCode.RightArrow))
            {
                if (NextRequested != null) NextRequested();
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                if (AdvanceRequested != null) AdvanceRequested();
            }
        }
    }
}
