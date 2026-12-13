using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>
    /// Hayaletin koşma, zıplama ve iniş tozu (HG5): PlayerVFXManager'daki üç parçacığın mürekkep renginde soluk kopyaları. Rakibin girdisi
    /// gelmediği için zıplama yerden yükselerek ayrılmaktan, iniş yere değmekten çıkarılır.
    /// </summary>
    internal sealed class GhostDust
    {
        private const float RunSpeed = 0.1f; // PlayerVFXManager.HandleRunDust ile aynı

        private ParticleSystem _run;
        private ParticleSystem _jump;
        private ParticleSystem _land;
        private bool? _wasGrounded;

        public static GhostDust Create(GhostDashSource source, Transform visualRoot, GhostInkMaterials materials, int sortingOrderOffset)
        {
            if (source.RunDust == null && source.JumpDust == null && source.LandDust == null) return null;
            return new GhostDust
            {
                _run = Copy(source.RunDust, visualRoot, materials, sortingOrderOffset),
                _jump = Copy(source.JumpDust, visualRoot, materials, sortingOrderOffset),
                _land = Copy(source.LandDust, visualRoot, materials, sortingOrderOffset)
            };
        }

        private static ParticleSystem Copy(ParticleSystem source, Transform parent, GhostInkMaterials materials, int offset)
        {
            if (source == null) return null;
            var copy = Object.Instantiate(source, parent, false);
            copy.name = source.name;
            copy.transform.localPosition = source.transform.localPosition;
            copy.transform.localRotation = source.transform.localRotation;
            copy.transform.localScale = source.transform.localScale;
            copy.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = copy.main;
            main.playOnAwake = false;
            var color = main.startColor;
            var alpha = new Color(1f, 1f, 1f, materials.Settings.effectAlpha);
            color.colorMin *= alpha; // tek renkte color == colorMax
            color.colorMax *= alpha;
            main.startColor = color;

            var renderer = copy.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sortingOrder -= offset;
                renderer.sharedMaterial = materials.InkFor(renderer.sharedMaterial);
            }
            return copy;
        }

        public bool IsRunning => _run != null && _run.emission.enabled;

        /// <summary>Işınlanmada ya da yeniden belirmede eski durum unutulur: respawn noktasında iniş tozu çıkmaz.</summary>
        public void Reset() => _wasGrounded = null;

        public void Tick(GhostPose pose, bool shown)
        {
            if (_run != null)
            {
                bool running = shown && pose.IsGrounded && pose.Speed > RunSpeed;
                var emission = _run.emission;
                if (emission.enabled != running) emission.enabled = running;
                if (running && !_run.isPlaying) _run.Play();
            }

            if (!shown)
            {
                _wasGrounded = null;
                return;
            }

            if (_wasGrounded.HasValue && _wasGrounded.Value != pose.IsGrounded)
            {
                float rising = pose.GravityFlipped ? -pose.VerticalVelocity : pose.VerticalVelocity;
                if (pose.IsGrounded) Play(_land);
                else if (rising > 0f) Play(_jump);
            }
            _wasGrounded = pose.IsGrounded;
        }

        private static void Play(ParticleSystem system)
        {
            if (system != null) system.Play();
        }
    }
}
