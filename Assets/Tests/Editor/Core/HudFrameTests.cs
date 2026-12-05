using NUnit.Framework;
using UnityEngine;

namespace MoeGames.Tests
{
    public class HudFrameTests
    {
        [Test]
        public void AsymmetricInsetsKeepTheToolbarAboveThePlayfield()
        {
            var size = new Vector2(2532, 1170);
            var safe = Rect.MinMaxRect(132, 63, 2480, 1140);
            var frame = new HudFrame(size, safe, true);
            Assert.AreEqual(safe.yMin, frame.Pixels.yMin, .001f);
            Assert.AreEqual(safe.height - HudFrame.ToolbarHeight * frame.Scale, frame.Pixels.height, .001f);
            Assert.AreEqual(0, frame.ToGui(safe.min).x, .001f);
            Assert.AreEqual(Gui.RefH, frame.ToGui(safe.min).y, .001f);
            Assert.AreEqual(-HudFrame.ToolbarHeight, frame.ToGui(safe.max).y, .001f);
            var split = frame.Viewport(new Rect(0, 0, .66f, 1));
            var topRight = frame.ToGui(Vector2.Scale(split.max, size));
            Assert.AreEqual(frame.Width * .66f, topRight.x, .001f);
            Assert.AreEqual(0, topRight.y, .001f);
        }

        [Test]
        public void FullscreenAndMissingSafeAreaKeepDesktopCoordinates()
        {
            var size = new Vector2(1920, 1080);
            var frame = new HudFrame(size, Rect.zero, false);
            Assert.AreEqual(1.5f, frame.Scale);
            Assert.AreEqual(1280, frame.Width);
            Assert.AreEqual(Vector2.zero, frame.Origin);
            Assert.AreEqual(new Rect(0, 0, 1, 1), frame.Viewport(new Rect(0, 0, 1, 1)));
        }
    }
}
