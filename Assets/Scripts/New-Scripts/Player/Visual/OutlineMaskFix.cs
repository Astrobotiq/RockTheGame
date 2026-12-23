using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Kontur maskesi override shader'la çizilir ve SRP Batcher bunda sprite dokusunu draw'lar arasında yeniden bağlamaz:
    /// bir sprite ötekinin dokusuyla maskelenir (gözün yanında içi boş halka). Property block'u olan renderer batcher dışında
    /// kendi dokusuyla çizilir. Konturlu her <see cref="SpriteRenderer"/> buradan geçmeli (docs/systems/player-outline.md).
    /// </summary>
    public static class OutlineMaskFix
    {
        private static readonly int UnbatchedId = Shader.PropertyToID("_UnbatchedOutline");
        private static MaterialPropertyBlock _block;

        public static void Apply(Renderer renderer)
        {
            if (renderer is not SpriteRenderer) return;
            _block ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_block); // başka yazanların değerleri korunur
            _block.SetFloat(UnbatchedId, 1f);
            renderer.SetPropertyBlock(_block);
        }
    }
}
