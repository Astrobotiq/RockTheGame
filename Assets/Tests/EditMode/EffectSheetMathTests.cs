using New_Scripts.Editor;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>Efekt Stüdyosu şeridinin kırpılması: hiçbir dolu piksel kaybolmaz, kareler aynı noktaya oturur.</summary>
    public class EffectSheetMathTests
    {
        private const int Cell = 32, Columns = 2, Rows = 2, Width = Cell * Columns;

        private static Color32[] Sheet(params (int column, int row, int x, int y)[] dots)
        {
            var pixels = new Color32[Width * Cell * Rows];
            foreach ((int column, int row, int x, int y) in dots)
                pixels[(row * Cell + y) * Width + column * Cell + x] = new Color32((byte)(column + 1), (byte)(row + 1), 0, 255);
            return pixels;
        }

        [Test]
        public void SharedBounds_CoversEveryFrame_AndIsMultipleOfFour()
        {
            RectInt b = EffectSheetMath.SharedBounds(Sheet((0, 0, 10, 12), (1, 1, 20, 15)), Width, Cell);

            Assert.That(b.xMin <= 10 && b.xMax > 20 && b.yMin <= 12 && b.yMax > 15, b.ToString());
            Assert.That(b.width % 4 == 0 && b.height % 4 == 0, b.ToString());
        }

        [Test]
        public void SharedBounds_StaysInsideCell_WhenDrawingTouchesTheEdge()
        {
            RectInt b = EffectSheetMath.SharedBounds(Sheet((0, 0, 0, 0), (1, 0, Cell - 1, Cell - 1)), Width, Cell);

            Assert.AreEqual(new RectInt(0, 0, Cell, Cell), b);
        }

        [Test]
        public void SharedBounds_IsEmpty_ForBlankSheet()
        {
            Assert.AreEqual(0, EffectSheetMath.SharedBounds(Sheet(), Width, Cell).width);
        }

        [Test]
        public void Crop_KeepsEachPixelInItsOwnFrame()
        {
            Color32[] source = Sheet((0, 0, 10, 12), (1, 1, 20, 15));
            RectInt b = EffectSheetMath.SharedBounds(source, Width, Cell);
            Color32[] cropped = EffectSheetMath.Crop(source, Width, Cell, b);
            int outWidth = b.width * Columns;

            Assert.AreEqual(1, cropped[(12 - b.y) * outWidth + 10 - b.x].r);
            Assert.AreEqual(2, cropped[(b.height + 15 - b.y) * outWidth + b.width + 20 - b.x].r);
        }

        [Test]
        public void CenterOffset_IsZero_ForWholeCell_AndPointsTowardsTheDrawing()
        {
            Assert.AreEqual(Vector2.zero, EffectSheetMath.CenterOffset(new RectInt(0, 0, 32, 32), 32, 16f));
            Assert.AreEqual(new Vector2(0.5f, -0.5f), EffectSheetMath.CenterOffset(new RectInt(16, 0, 16, 16), 32, 16f));
        }
    }
}
