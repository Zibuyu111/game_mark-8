using System;
using System.Collections;
using Mark8Comic.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mark8Comic.Tests.PlayMode
{
    /// <summary>
    /// 成品自检那一段代码本身走得通：用整个 ComicApp（不是只有页面管理器）把 SmokeRun.Walk 跑一遍，
    /// 像打成包以后那样点清素材、从头走到结局、电传打出 HELLO WORLD、再进自由编写。不退出程序。
    /// </summary>
    public class SmokeRunTest
    {
        private ComicApp app;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            app = new GameObject("App").AddComponent<ComicApp>();
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (app) app.Saves.Reset();
            if (app) UnityEngine.Object.Destroy(app.gameObject);
        }

        [UnityTest]
        public IEnumerator WalkReachesTheEndingWithRealAssets()
        {
            Assert.IsFalse(SmokeRun.Requested, "编辑器里不该带自检参数");
            string step = null, summary = null;
            var walk = SmokeRun.Walk(app, s => step = s, s => summary = s);
            float waited = 0f;
            while (true)
            {
                bool moved;
                try
                {
                    moved = walk.MoveNext();
                }
                catch (Exception ex)
                {
                    Assert.Fail(step + "：" + ex.Message);
                    yield break;
                }
                if (!moved) break;
                waited += Time.unscaledDeltaTime;
                Assert.Less(waited, 150f, "自检走得太久，卡在 " + step);
                // 编辑器里不截图（截图测试另有专门的）；截图请求在这里只当等一帧
                yield return walk.Current is SmokeRun.ShotRequest ? null : walk.Current;
            }
            StringAssert.StartsWith("pages=30 nodes=9 cards=9 ", summary);
            Debug.Log(SmokeRun.Ok + " " + summary);
        }
    }
}
