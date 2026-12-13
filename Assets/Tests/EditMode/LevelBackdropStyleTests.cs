using New_Scripts.Background;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class LevelBackdropStyleTests
    {
        [Test]
        public void IsDark_HatchBase_True() => Assert.IsTrue(LevelBackdropStyle.IsDark(new Color(0.322f, 0.439f, 0.651f)));

        [Test]
        public void IsDark_ShapesBase_False() => Assert.IsFalse(LevelBackdropStyle.IsDark(new Color(0.949f, 0.937f, 0.910f)));

        [Test]
        public void IsDark_ClearBlue_False() => Assert.IsFalse(LevelBackdropStyle.IsDark(new Color32(0x71, 0xBA, 0xEA, 0xFF)));
    }
}
