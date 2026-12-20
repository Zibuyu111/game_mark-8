using System;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed partial class StoryActivity
    {
        private void BuildFrontPanel()
        {
            Describe("书桌  /  前面板", "拨入字符 H", "用开关拨出 H 的字节，再装入累加器 A。");
            Plate(content, "Faceplate", 0, 0, 1050, 614, new Color32(54, 65, 67, 255));
            Plate(content, "SwitchRail", 36, 112, 978, 407, new Color32(28, 36, 44, 255));
            Label(content, "Marking", "MARK-8  /  DATA", 42, 27, 750, 66, 28, Gold);
            Plate(content, "Reference", 1074, 0, 356, 614, Ink);
            Label(content, "Target", "ASCII\nH  =  48H", 1106, 45, 295, 116, 36, Gold);
            var display = Label(content, "Byte", "00000000\n00H", 1106, 201, 295, 137, 43, Paper);
            var lamps = new Image[8];
            var levers = new Image[8];
            var values = new Text[8];
            byte data = 0;

            for (int i = 0; i < 8; i++)
            {
                int bit = 7 - i;
                int x = 60 + i * 118;
                Label(content, "BitNumber", "D" + bit, x, 130, 102, 42, 23, Gold, TextAnchor.MiddleCenter);
                lamps[bit] = Plate(content, "LED" + bit, x + 34, 185, 33, 25, new Color32(93, 55, 47, 255));
                var button = Key(content, "Bit" + bit, "", x, 229, 102, 191, () =>
                {
                    if (Solved) return;
                    data ^= (byte)(1 << bit);
                    bool on = (data & (1 << bit)) != 0;
                    lamps[bit].color = on ? new Color32(251, 115, 70, 255) : new Color32(93, 55, 47, 255);
                    levers[bit].rectTransform.anchoredPosition = new Vector2(32, on ? -29 : -95);
                    values[bit].text = on ? "1" : "0";
                    display.text = Convert.ToString(data, 2).PadLeft(8, '0') + "\n" + data.ToString("X2") + "H";
                });
                Plate(button.transform, "Slot", 28, 18, 46, 122, Ink);
                levers[bit] = Plate(button.transform, "Lever", 32, 95, 38, 36, new Color32(205, 199, 173, 255));
                values[bit] = Label(button.transform, "Value", "0", 4, 146, 94, 37, 24, Paper, TextAnchor.MiddleCenter);
            }

            Key(content, "Latch", "装入 A", 1103, 435, 294, 115, () =>
            {
                if (Solved) return;
                if (data != 0x48)
                {
                    Feedback($"当前是 {data:X2}H。字符 H 的 ASCII 码是 48H，拨好后再装入 A。");
                    return;
                }
                Solve("n08a", "A 已装入 01001000（48H）。TTYOUT 从累加器 A 读取字符。");
            }, true, 30);
        }
    }
}
