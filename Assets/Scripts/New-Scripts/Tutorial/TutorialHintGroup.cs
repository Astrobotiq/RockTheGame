using New_Scripts.UI;
using New_Scripts.UI.Theme;
using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>
    /// Bir tutorial ipucunun parçalarını (ikon + yazı) <see cref="UiSpring"/> ölçeğiyle açıp kapatır; adım tipinden bağımsızdır
    /// (<see cref="SwingTutorialHints"/>, <see cref="DashJarTutorialHints"/>). Zaman unscaled verilir: tutorial zamanı durdururken de çalışır.
    /// Görünmezken parçalar kapatılır; yeniden açılınca ikonun Animator'ı baştan başlar.
    /// </summary>
    public sealed class TutorialHintGroup
    {
        private readonly Transform[] _parts;
        private readonly Vector3[] _baseScales;
        private readonly UiSpring _spring;

        private TutorialHintGroup(Transform[] parts, float stiffness, float damping)
        {
            _parts = parts;
            _baseScales = new Vector3[parts.Length];
            _spring = new UiSpring(stiffness, damping);
            for (int i = 0; i < parts.Length; i++)
                _baseScales[i] = parts[i] != null ? parts[i].localScale : Vector3.one;
            Apply();
        }

        /// <summary>Parça yoksa null döner; çağıranlar null grubu yok sayar.</summary>
        public static TutorialHintGroup Create(Transform[] parts, float stiffness, float damping) =>
            parts == null || parts.Length == 0 ? null : new TutorialHintGroup(parts, stiffness, damping);

        public void SetVisible(bool visible, bool snap)
        {
            _spring.Target = visible ? 1f : 0f;
            if (!snap) return;
            _spring.Value = _spring.Target;
            _spring.Velocity = 0f;
            Apply();
        }

        public void Tick(float unscaledDeltaTime)
        {
            _spring.Step(unscaledDeltaTime);
            Apply();
        }

        private void Apply()
        {
            float s = Mathf.Max(0f, _spring.Value);
            bool visible = _spring.Target > 0f || s > 0.001f;

            for (int i = 0; i < _parts.Length; i++)
            {
                var part = _parts[i];
                if (part == null) continue;

                if (part.gameObject.activeSelf != visible)
                {
                    part.gameObject.SetActive(visible);
                    if (visible) RestartAnimator(part);
                }

                if (visible) part.localScale = _baseScales[i] * s;
            }
        }

        /// <summary>
        /// Kapanıp açılan ikonun Animator'ı parametrelerini sıfırlar; <see cref="UIAnimatorController"/> hangi
        /// animasyonun oynayacağını yalnızca <c>OnEnable</c>'da yazdığı için kökü kapatıp açarak yeniden yazdırır.
        /// </summary>
        private static void RestartAnimator(Transform part)
        {
            var controller = part.GetComponentInParent<UIAnimatorController>();
            if (controller == null) return;
            controller.enabled = false;
            controller.enabled = true;
        }
    }
}
