using System;
using UnityEngine;

namespace New_Scripts.LevelDesign
{
    /// <summary>Ulaşım yolunun türü: prob bu gruplarla aç/kapa yapar ve rengini buradan seçer.</summary>
    public enum ReachPathCategory
    {
        Jump,
        GroundDash,
        AirDash,
        Hyper,
        Wall,
        Fall
    }

    /// <summary>
    /// Gerçek oyuncu kodunun sabit girdilerle ölçülmüş tek bir hareket izi (docs/ulasim-yollari-plani.md).
    /// Noktalar başlangıca göre, sağa bakan oyuncunun merkezi; her fizik adımında bir nokta.
    /// </summary>
    [Serializable]
    public class ReachPath
    {
        public string Id;
        public string DisplayName;
        public ReachPathCategory Category;
        public Color Color = Color.white;
        public Vector2[] Points = Array.Empty<Vector2>();
        public float StepSeconds = 0.02f;
        [TextArea] public string Notes;
    }
}
