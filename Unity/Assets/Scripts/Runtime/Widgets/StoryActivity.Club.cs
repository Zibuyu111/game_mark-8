using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed partial class StoryActivity
    {
        private void BuildClub()
        {
            Describe("无线电俱乐部", "从哪里着手", "杂志架上有邮购资料，门后是俱乐部的活动室。");
            var room = Place(content, "ClubRoom", 56, 1, 1318, 608);
            Picture(room, "Backdrop", "StorySets/club_room", 0, 0, 1318, 608, false);
            Picture(room, "DoorArt", "StorySets/club_entry", 0, 0, 1318, 608, false);
            Picture(room, "Furniture", "StorySets/club_room_mid", 0, 0, 1318, 608, false);
            Picture(room, "Foreground", "StorySets/club_room_near", 0, 0, 1318, 608, false);
            var inspection = Picture(room, "Magazine", "StoryProps/magazine", 795, 267, 178, 246);
            inspection.enabled = false;

            Button magazine = null;
            Button door = null;
            magazine = Key(room, "Rack", "杂志架", 164, 330, 201, 67, () =>
            {
                option = "n01a";
                next.interactable = true;
                next.GetComponentInChildren<Text>().text = "去寄订单";
                inspection.enabled = true;
                magazine.targetGraphic.color = Gold;
                door.targetGraphic.color = Color.white;
                Feedback("翻到零件邮购页。你抄下地址，可以回家填订单。", true);
            }, false, 22);
            door = Key(room, "RoomDoor", "活动室", 27, 122, 167, 61, () =>
            {
                option = "n01b";
                next.interactable = true;
                next.GetComponentInChildren<Text>().text = "进去找雷";
                inspection.enabled = false;
                magazine.targetGraphic.color = Color.white;
                door.targetGraphic.color = Gold;
                Feedback("门后传来无线电的声音。雷就在里面，带上杂志进去问问。", true);
            }, false, 22);
        }
    }
}
