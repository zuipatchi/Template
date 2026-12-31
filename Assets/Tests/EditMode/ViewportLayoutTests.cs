using Common.UI;
using NUnit.Framework;
using UnityEngine;

namespace Tests.EditMode
{
    public sealed class ViewportLayoutTests
    {
        [Test]
        public void 非対称の安全領域をパネルの左上原点へ変換する()
        {
            ViewportLayout layout = new();
            Rect result = layout.ToPanelRect(new Rect(10, 30, 370, 720), new Vector2(400, 800), new Rect(0, 0, 200, 400));
            Assert.AreEqual(new Rect(5, 25, 185, 360), result);
        }
    }
}
