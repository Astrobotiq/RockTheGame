using New_Scripts.Editor;
using NUnit.Framework;
using UnityEditor;

namespace RockTheGame.Tests
{
    public class FastPlayMenuTests
    {
        private const EnterPlayModeOptions NoDomain = EnterPlayModeOptions.DisableDomainReload;
        private const EnterPlayModeOptions NoScene = EnterPlayModeOptions.DisableSceneReload;

        [Test]
        public void Toggle_FromOff_DisablesOnlyDomainReload()
        {
            // Seçenekler kapalıyken içte kalan eski bayrak (sahne reload'u atla) açılışta geri gelmez.
            var (enabled, options) = FastPlayMenu.Toggle(false, NoScene);

            Assert.IsTrue(enabled);
            Assert.AreEqual(NoDomain, options);
        }

        [Test]
        public void Toggle_Twice_ReturnsToOff()
        {
            var on = FastPlayMenu.Toggle(true, EnterPlayModeOptions.None);
            var off = FastPlayMenu.Toggle(on.enabled, on.options);

            Assert.IsFalse(FastPlayMenu.IsOn(off.enabled, off.options));
            Assert.AreEqual(EnterPlayModeOptions.None, off.options);
        }

        [Test]
        public void Toggle_KeepsOtherEnabledOption()
        {
            var on = FastPlayMenu.Toggle(true, NoScene);
            Assert.AreEqual(NoDomain | NoScene, on.options);
            Assert.AreEqual(NoScene, FastPlayMenu.Toggle(on.enabled, on.options).options);
        }
    }
}
