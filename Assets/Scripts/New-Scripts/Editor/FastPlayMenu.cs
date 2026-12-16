using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// "Hızlı Play": Play'e girerken domain reload'u atlar, sahne yine yeniden yüklenir (OA17). Ayar
    /// <c>ProjectSettings/EditorSettings.asset</c>'te durur ve varsayılanı kapalıdır. Statik durumu her sınıf kendi
    /// <c>ResetStatics</c>'inde sıfırlar; liste: docs/systems/level-tools.md.
    /// </summary>
    public static class FastPlayMenu
    {
        private const string MenuPath = "Rock The Game/Oda araçları/Hızlı Play (aç/kapa)";

        /// <summary>Domain reload atlanıyor mu.</summary>
        public static bool IsOn(bool enabled, EnterPlayModeOptions options) =>
            enabled && (options & EnterPlayModeOptions.DisableDomainReload) != 0;

        /// <summary>
        /// Açarken yalnız <see cref="EnterPlayModeOptions.DisableDomainReload"/> verilir (sahne reload açık kalır),
        /// kapatırken yalnız o bayrak silinir. Seçenekler kapalıysa içlerindeki eski değer açılışta geçerli değildir.
        /// </summary>
        public static (bool enabled, EnterPlayModeOptions options) Toggle(bool enabled, EnterPlayModeOptions options)
        {
            if (IsOn(enabled, options)) return (enabled, options & ~EnterPlayModeOptions.DisableDomainReload);
            var current = enabled ? options : EnterPlayModeOptions.None;
            return (true, current | EnterPlayModeOptions.DisableDomainReload);
        }

        [MenuItem(MenuPath, priority = 90)]
        private static void ToggleFastPlay()
        {
            var (enabled, options) = Toggle(EditorSettings.enterPlayModeOptionsEnabled, EditorSettings.enterPlayModeOptions);
            // Sıra önemli: Unity 6'da seçenekler None iken "enabled = true" yazmak iki reload'u birden kapatır.
            EditorSettings.enterPlayModeOptionsEnabled = enabled;
            EditorSettings.enterPlayModeOptions = options;
            Debug.Log(IsOn(enabled, options)
                ? "[Oda araçları] Hızlı Play açık: Play'e girerken domain reload yok."
                : "[Oda araçları] Hızlı Play kapalı: Play'e girerken domain yeniden yüklenir.");
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleFastPlayValidate()
        {
            Menu.SetChecked(MenuPath, IsOn(EditorSettings.enterPlayModeOptionsEnabled, EditorSettings.enterPlayModeOptions));
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }
    }
}
