using New_Scripts.Dev.Clip;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class VerticalCrtMathTests
    {
        [Test] public void Ortho12To16_480x360()
        {
            var r = VerticalCrtMath.PixelResolution(new Vector2(480, 360), 12f, 16f / 9f, 16f, 9f / 16f);
            Assert.AreEqual(202.5f, r.x, 0.01f);
            Assert.AreEqual(480f, r.y, 0.01f);
        }

        [Test] public void MainZoomedOut_Room8_14_08()
        {
            var r = VerticalCrtMath.PixelResolution(new Vector2(480, 360), 14.08f, 16f / 9f, 16f, 9f / 16f);
            Assert.AreEqual(172.6f, r.x, 0.1f);
            Assert.AreEqual(409.1f, r.y, 0.1f);
        }

        [Test] public void SameWorldPixelSize_OnBothAxes()
        {
            // Dünya birimi başına piksel sayısı iki kamerada da aynı: 480 px / (2·12·16/9) birim.
            var main = new Vector2(480, 360);
            var r = VerticalCrtMath.PixelResolution(main, 12f, 16f / 9f, 16f, 9f / 16f);
            Assert.AreEqual(main.x / (2f * 12f * 16f / 9f), r.x / (2f * 16f * 9f / 16f), 1e-3f);
            Assert.AreEqual(main.y / (2f * 12f), r.y / (2f * 16f), 1e-3f);
        }

        [Test] public void ZeroMainOrtho_ReturnsMainResolution()
        {
            var main = new Vector2(480, 360);
            Assert.AreEqual(main, VerticalCrtMath.PixelResolution(main, 0f, 16f / 9f, 16f, 9f / 16f));
        }
    }
}
