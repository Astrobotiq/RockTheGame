using UnityEngine;

namespace New_Scripts.Background
{
    /// <summary>
    /// Seviye arka planının açık mı koyu mu olduğunu global <c>_BackdropDark</c> (0 açık, 1 koyu) shader değeriyle yayınlar
    /// (docs/peri-kavanoz-mercek-plani.md, MK1). <c>LevelBackground</c> quad'ında durur; bileşen yoksa ya da quad kapalıysa
    /// değer 0'dır (kameranın düz mavisi açık zemin sayılır).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Renderer))]
    public class LevelBackdropStyle : MonoBehaviour
    {
        private static readonly int BackdropDarkId = Shader.PropertyToID("_BackdropDark");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public static bool IsDark(Color color) => 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b < 0.5f;

        /// <summary>Materyali değiştiren araç bunu yeniden çağırır.</summary>
        public void Apply()
        {
            Renderer quad = GetComponent<Renderer>();
            Material material = quad.sharedMaterial;
            bool dark = isActiveAndEnabled && quad.enabled && material != null && material.HasProperty(BaseColorId)
                        && IsDark(material.GetColor(BaseColorId));
            Shader.SetGlobalFloat(BackdropDarkId, dark ? 1f : 0f);
        }

        private void OnEnable() => Apply();

        private void OnDisable() => Shader.SetGlobalFloat(BackdropDarkId, 0f);
    }
}
