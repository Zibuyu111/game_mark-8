using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed partial class StoryActivity
    {
        private void BuildMeter()
        {
            Describe("卧室  /  工作台", "检查 8008 空插座", "黑表笔已接地。用红表笔测引脚，然后找出短接的位置。");
            Plate(content, "Board", 0, 0, 970, 614, new Color32(39, 73, 63, 255));
            Plate(content, "SocketBody", 28, 171, 913, 267, Ink);
            Label(content, "SocketName", "INTEL 8008  /  EMPTY SOCKET", 54, 271, 860, 48, 31, Paper, TextAnchor.MiddleCenter);
            Label(content, "Orientation", "◀", 38, 268, 72, 66, 35, Gold, TextAnchor.MiddleCenter);
            Plate(content, "MeterPanel", 993, 0, 437, 614, Steel);
            Picture(content, "Meter", "StoryProps/multimeter", 1053, 35, 312, 309);
            var readout = Label(content, "Voltage", "— V", 1054, 365, 313, 68, 44, Gold, TextAnchor.MiddleCenter);
            Plate(content, "Readout", 1048, 372, 326, 53, Ink).transform.SetSiblingIndex(readout.transform.GetSiblingIndex());
            Label(content, "Reference", "检修记录\n1 脚  −9 V\n其他脚  0～+5 V", 92, 465, 490, 113, 25, Paper);
            Label(content, "Ground", "GND  ●", 787, 504, 143, 71, 24, Paper);
            var probeLine = Plate(content, "ProbeLead", 0, 0, 0, 5, new Color32(223, 126, 105, 255));
            var pins = new Button[18];
            var measured = new bool[18];
            bool hasProbe = false;
            bool dragging = false;
            Button probe = null;
            Button gap = null;

            void Read(int pin)
            {
                if (Solved) return;
                if (!hasProbe)
                {
                    Feedback("先拿起红表笔。");
                    return;
                }
                string voltage = pin < 2 ? "−9" : pin % 3 == 0 ? "+5" : "0";
                measured[pin] = true;
                readout.text = voltage + " V";
                pins[pin].GetComponentInChildren<Text>().text = (pin + 1) + "\n" + voltage + " V";
                pins[pin].targetGraphic.color = pin == 1 ? new Color32(239, 142, 103, 255) : Green;
                if (measured[0] && measured[1])
                {
                    gap.gameObject.SetActive(true);
                    Feedback("1 脚是正常的 −9 V，2 脚也出现了 −9 V。检查两脚之间。");
                }
                else if (pin == 1)
                    Feedback("2 脚是 −9 V，超出了手册范围。再量一下相邻的 1 脚。");
                else if (pin == 0)
                    Feedback("1 脚的 −9 V 正常。检查相邻引脚。");
                else Feedback($"引脚 {pin + 1} 实测 {voltage} V，在预期范围内。");
            }

            for (int i = 0; i < pins.Length; i++)
            {
                int pin = i;
                int column = pin < 9 ? pin : 17 - pin;
                int row = pin < 9 ? 0 : 1;
                pins[i] = Key(content, "Pin" + (i + 1), (i + 1).ToString(), 52 + 98 * column, 180 + 165 * row,
                    80, 81, () => Read(pin), false, 21);
            }
            gap = Key(content, "Bridge", "检查 1–2 脚间的焊点", 61, 89, 343, 65, () =>
            {
                gap.interactable = false;
                Solve("n06a", "找到了焊桥。断电清除多余的焊锡，再装 8008。");
            }, true, 23);
            gap.gameObject.SetActive(false);

            probe = Key(content, "Probe", "红表笔", 1052, 484, 312, 77, () =>
            {
                if (Solved) return;
                hasProbe = true;
                Feedback("红表笔已拿起。点触插座上的任意引脚。");
            }, true);
            probeLine.enabled = false;
            var drag = probe.gameObject.AddComponent<BenchDrag>();
            drag.Begin = data =>
            {
                if (Solved) return;
                hasProbe = true;
                dragging = true;
                probeLine.enabled = true;
            };
            drag.Move = data =>
            {
                if (dragging && RectTransformUtility.ScreenPointToLocalPointInRectangle(content, data.position,
                    data.pressEventCamera, out var point))
                    DrawLine(probeLine.rectTransform, Center(probe.GetComponent<RectTransform>()), point, 6);
            };
            drag.End = data =>
            {
                if (!dragging) return;
                dragging = false;
                probeLine.enabled = false;
                for (int i = 0; i < pins.Length; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(pins[i].GetComponent<RectTransform>(),
                        data.position, data.pressEventCamera)) continue;
                    Read(i);
                    return;
                }
                Feedback("表笔没有碰到引脚。");
            };
        }
    }
}
