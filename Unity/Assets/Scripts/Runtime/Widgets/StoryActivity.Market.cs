using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed partial class StoryActivity
    {
        private void BuildMarket()
        {
            Describe("零件市场  /  IC 摊位", "采购一颗 Intel 8008", "翻开零件箱看标签，比较同型号的报价。");
            Plate(content, "Counter", 0, 0, 914, 614, new Color32(88, 61, 57, 255));
            Plate(content, "Quote", 939, 0, 491, 614, Ink);
            string[] names = { "原厂报价", "处理品店", "内存零件箱" };
            string[] models = { "Intel 8008", "Intel 8008", "Intel 1101" };
            string[] quotes = { "原厂报价  $120", "处理品店  约 $50", "内存芯片  256 字 × 1 位" };
            string[] packages = { "chip8008", "chip8008", "chip1101" };
            var inspected = new bool[names.Length];
            var lids = new Text[names.Length];
            var tag = Label(content, "Tag", "零件箱已合上", 980, 65, 404, 120, 32, Gold);
            var chip = Picture(content, "Chip", "Workshop/chip8008", 1021, 192, 338, 187);
            chip.enabled = false;
            var compare = Label(content, "Comparison", "", 980, 389, 396, 87, 24, Paper);
            int selected = -1;

            var buy = Key(content, "Buy", "买这颗", 981, 495, 398, 79, () =>
            {
                if (Solved || selected < 0) return;
                if (selected == 2)
                {
                    Feedback("这颗是 1101 内存。清单上要买的是 Intel 8008。");
                    return;
                }
                if (!inspected[0] || !inspected[1])
                {
                    Feedback("先把两家的 8008 报价都看过，再决定。");
                    return;
                }
                if (selected == 0)
                {
                    Feedback("两颗都是 8008。再对照两张标签的报价。");
                    return;
                }
                Solve("n05a", "买下约 $50 的 Intel 8008。两张标签上的型号相同。");
            }, true);
            buy.interactable = false;

            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                int x = 38 + 290 * index;
                var box = Key(content, "Box" + index, "", x, 93, 250, 356, () =>
                {
                    if (Solved) return;
                    selected = index;
                    inspected[index] = true;
                    lids[index].text = names[index] + "\n已查看";
                    tag.text = models[index] + "\n" + quotes[index];
                    chip.sprite = Resources.Load<Sprite>("Workshop/" + packages[index]);
                    chip.enabled = true;
                    if (inspected[0] && inspected[1]) compare.text = "$120  /  约 $50";
                    else compare.text = "";
                    buy.interactable = true;
                    Feedback("已翻开" + names[index] + "的标签。");
                });
                Picture(box.transform, "BoxPicture", "StoryProps/parts_box", 14, 36, 222, 157);
                lids[index] = Label(box.transform, "Lid", "箱 " + (i + 1) + "\n翻看标签", 12, 202, 226, 114, 23,
                    Paper, TextAnchor.MiddleCenter);
            }
        }
    }
}
