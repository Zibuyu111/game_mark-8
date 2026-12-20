using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed partial class StoryActivity
    {
        private void BuildMemory()
        {
            Describe("旧货店  /  零件柜", "检查 1101 内存板", "逐片检查内存板上的 1101。");
            var board = new Color32(42, 80, 66, 255);
            Plate(content, "MemoryBoard", 0, 0, 1040, 614, board);
            Label(content, "Marking", "MARK-8  /  1101 MEMORY BOARD", 49, 22, 942, 66, 28, Gold);
            Plate(content, "WorkNote", 1066, 0, 364, 614, Ink);
            Label(content, "Spec", "INTEL 1101\n256 字 × 1 位", 1097, 49, 307, 118, 31, Gold);
            var summary = Label(content, "Count", "0 / 8", 1097, 208, 306, 86, 50, Paper);
            var detail = Label(content, "Byte", "同一地址下，每片芯片各提供一位。", 1097, 357, 287, 147, 25, Paper);
            var seen = new bool[8];
            var chipButtons = new Button[8];
            var lamps = new Image[8];
            int count = 0;

            for (int i = 0; i < 8; i++)
            {
                int chip = i;
                int x = 50 + i % 4 * 235;
                int y = 103 + i / 4 * 245;
                for (int trace = 0; trace < 6; trace++)
                    Plate(content, "Trace", x + 17 + trace * 28, y + 101, 2, 70, new Color32(150, 123, 77, 255));
                lamps[i] = Plate(content, "Lamp" + i, x + 9, y + 178, 26, 18, Ink);
                Label(content, "DataBit", "D" + i, x + 47, y + 156, 138, 62, 23, Gold);
                chipButtons[i] = Key(content, "Chip" + i, "", x, y, 210, 127, () =>
                {
                    if (Solved) return;
                    if (seen[chip])
                    {
                        Feedback($"D{chip} 已检查。每颗芯片只算一次。");
                        return;
                    }
                    seen[chip] = true;
                    lamps[chip].color = Green;
                    chipButtons[chip].targetGraphic.color = Green;
                    count++;
                    summary.text = count + " / 8";
                    if (count == 8)
                    {
                        detail.text = "256 个地址\n每个地址都有 D0–D7\n共 256 字节";
                        Solve("n03a", "8 片 1101 各输出一位，合成一个字节。");
                    }
                    else Feedback($"已检查 {count} 片，D{chip} 提供第 {chip} 位。");
                });
                Picture(chipButtons[i].transform, "Package", "Workshop/chip1101", 12, 8, 186, 109);
            }
        }
    }
}
