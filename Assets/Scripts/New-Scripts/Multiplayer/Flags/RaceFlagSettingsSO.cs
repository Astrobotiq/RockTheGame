using UnityEngine;

namespace New_Scripts.Multiplayer.Flags
{
    /// <summary>Yarış bayrağının görünüşü ve dokunma alanı. Resources/Multiplayer/RaceFlagSettings'ten yüklenir.</summary>
    [CreateAssetMenu(menuName = "Rock The Game/Multiplayer/Race Flag Settings", fileName = "RaceFlagSettings")]
    public sealed class RaceFlagSettingsSO : ScriptableObject
    {
        public const string ResourcePath = "Multiplayer/RaceFlagSettings";

        [Tooltip("Bool 'isEntered' ile direkten bayrak kaldıran animator (Assets/Animator/Flag.controller).")]
        public RuntimeAnimatorController Animator;
        [Tooltip("Animator yokken ya da ilk karede görünen sprite.")]
        public Sprite Sprite;
        public Vector3 Scale = Vector3.one;
        [Tooltip("Görselin işarete göre kayması (sprite pivotu ortadaysa yukarı kaldırmak için).")]
        public Vector2 VisualOffset = Vector2.zero;
        public Vector2 TriggerSize = new Vector2(1.5f, 3f);
        [Header("Dönen kareler (bayrak alınınca)")]
        [Tooltip("RockTheGame/FlagCloth malzemesi. Boşsa efekt yok.")]
        public Material ClothMaterial;
        [Tooltip("Animasyonda bezin açılması için beklenen süre (sn).")]
        public float FlipDelay = 0.6f;
        [Tooltip("Dönüşün süre çarpanı; 0 = kapalı.")]
        public float FlipLife = 1f;

        [Header("Bitiş çizgisi")]
        public Sprite FinishSprite;
        public Vector3 FinishScale = Vector3.one;
        [Tooltip("Görselin işarete göre kayması (dünya birimi).")]
        public Vector2 FinishVisualOffset = Vector2.zero;
        [Tooltip("Dokunma alanı (dünya birimi).")]
        public Vector2 FinishTriggerSize = new Vector2(2f, 3f);

        public string SortingLayerName = "Default";
        public int SortingOrder;

        public static RaceFlagSettingsSO Load()
        {
            var settings = Resources.Load<RaceFlagSettingsSO>(ResourcePath);
            return settings != null ? settings : CreateInstance<RaceFlagSettingsSO>();
        }
    }
}
