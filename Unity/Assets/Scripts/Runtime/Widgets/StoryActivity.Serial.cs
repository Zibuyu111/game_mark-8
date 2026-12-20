using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed partial class StoryActivity
    {
        private void BuildSerial()
        {
            Describe("书桌  /  MARK-8", "连接串行输出", "把插头接到接线单指定的输出端口。");
            Plate(content, "Machine", 0, 0, 910, 614, new Color32(39, 73, 65, 255));
            Picture(content, "FrontPanel", "Workshop/front_panel", 56, 35, 794, 253);
            Plate(content, "PortRail", 72, 313, 765, 178, Ink);
            Label(content, "Ports", "OUTPUT  /  输出端口", 83, 274, 752, 36, 22, Gold);
            Plate(content, "TTYBench", 935, 0, 495, 614, new Color32(45, 55, 53, 255));
            Picture(content, "TTY", "Workshop/teletype", 985, 15, 387, 236);
            Label(content, "WiringNote", "接线单\nMARK-8  OUTPUT  3:0  →  TTY\n20 mA 电流环  ·  110 波特",
                975, 405, 425, 153, 24, Paper);
            var cable = Plate(content, "Cable", 0, 0, 0, 8, Gold);
            var ports = new Button[4];
            bool armed = false;
            bool dragging = false;
            Button plug = null;

            void Connect(int index)
            {
                if (!armed || Solved) return;
                if (index != 3)
                {
                    armed = false;
                    cable.enabled = false;
                    Feedback($"输出 {index} 无信号，插头已退回。接线单标的是 3:0。");
                    return;
                }
                var socket = ports[index].GetComponent<RectTransform>();
                DrawLine(cable.rectTransform, Center(plug.GetComponent<RectTransform>()), Center(socket), 8);
                cable.color = Green;
                cable.enabled = true;
                ports[index].GetComponent<Image>().color = Green;
                plug.interactable = false;
                Solve("n07a", "3 号输出已接通。每次送一位，电传以 110 波特接收。");
            }

            for (int i = 0; i < ports.Length; i++)
            {
                int index = i;
                var port = Key(content, "Port" + i, i.ToString(), 103 + i * 183, 341, 150, 119, () =>
                {
                    if (armed) Connect(index);
                    else if (!Solved) Feedback("先拿起电传线的插头。");
                });
                ports[i] = port;
            }

            plug = Key(content, "Plug", "串行插头", 1032, 273, 296, 95, () =>
            {
                if (Solved) return;
                armed = true;
                Feedback("已拿起插头。选一个输出端口。");
            }, true);
            var plugRect = plug.GetComponent<RectTransform>();
            cable.rectTransform.SetSiblingIndex(6);
            cable.enabled = false;
            var drag = plug.gameObject.AddComponent<BenchDrag>();
            drag.Begin = data =>
            {
                if (Solved) return;
                armed = true;
                dragging = true;
                cable.enabled = true;
                cable.color = Gold;
            };
            drag.Move = data =>
            {
                if (!dragging) return;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(content, data.position,
                    data.pressEventCamera, out var point))
                    DrawLine(cable.rectTransform, Center(plugRect), point, 8);
            };
            drag.End = data =>
            {
                if (!dragging) return;
                dragging = false;
                for (int i = 0; i < ports.Length; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(ports[i].GetComponent<RectTransform>(),
                        data.position, data.pressEventCamera)) continue;
                    Connect(i);
                    return;
                }
                armed = false;
                cable.enabled = false;
                Feedback("插头已退回。把它放进输出端口。");
            };
        }
    }
}
