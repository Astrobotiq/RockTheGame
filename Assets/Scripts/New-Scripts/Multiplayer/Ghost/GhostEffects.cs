using System;
using System.Collections.Generic;
using New_Scripts.Player;
using New_Scripts.Player.Visual;
using UnityEngine;
using Object = UnityEngine.Object;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>Hayaletin efekt kaynağı: oyuncunun efekt ayarı, hareket değerleri ve çarpışma kutusunun ölçüleri.</summary>
    public sealed class GhostEffectSource
    {
        public PlayerEffectSettingsSO Effects;
        public PlayerStatsSO Stats;
        /// <summary>Kutunun merkezi, hayaletin köküne göre (b).</summary>
        public float BoxCenterY;
        public float BoxHalfWidth;
        public float BoxHeight;
    }

    /// <summary>
    /// Oyuncunun izlerinin ve tozlarının gölgesi (docs/hayalet-efekt-plani.md): aynı şekil, hayaletin mürekkebiyle tek düz
    /// renk, daha küçük ve kısa ömürlü. Neyin oynayacağını <see cref="GhostEffectDetector"/> söyler. Her şey hareket
    /// etmeyen ayrı bir kökte durur; hayalet yok edilince o da yok edilir.
    /// </summary>
    internal sealed class GhostEffects : IDisposable
    {
        public const string ContainerName = "[MP Ghost Effects]";
        private const string SortingLayerName = "Player";

        private readonly GhostEffectSource _source;
        private readonly GhostInkMaterials _materials;
        private readonly GhostEffectDetector _detector = new GhostEffectDetector();
        private readonly Dictionary<GhostTrail, PaperTrailStyle> _styles = new Dictionary<GhostTrail, PaperTrailStyle>();
        private readonly Dictionary<PaperTrailStyle, List<PaperTrail>> _trails = new Dictionary<PaperTrailStyle, List<PaperTrail>>();
        private readonly ParticleEffectPool _dust;
        private readonly GameObject _container;
        private readonly int _trailOrder;
        private readonly int _dustOrder;
        private Material _trailMaterial;
        private PaperTrail _activeTrail;
        private GhostTrail _activeKind;

        /// <summary>Şu anki izin türü (testler için).</summary>
        public GhostTrail Trail => _detector.Trail;

        private GhostEffects(GhostEffectSource source, GhostInkMaterials materials, int sortingOrderOffset)
        {
            _source = source;
            _materials = materials;
            // Stencil'de ilk çizen kazanır: tozlar izin önünde görünsün diye sırası küçük. İkisi de hayaletin parçalarının arkasında.
            _dustOrder = -2 * sortingOrderOffset;
            _trailOrder = _dustOrder + 1;
            _container = new GameObject(ContainerName);
            if (Application.isPlaying) Object.DontDestroyOnLoad(_container);
            _dust = new ParticleEffectPool(_container.transform, SetUpDust);
        }

        public static GhostEffects Create(GhostEffectSource source, GhostInkMaterials materials, int sortingOrderOffset) =>
            source?.Effects == null || source.Stats == null ? null : new GhostEffects(source, materials, sortingOrderOffset);

        /// <param name="shown">Hayalet görünmüyorsa (ölüm, gizli oda) efektler hemen silinir.</param>
        public void Tick(in GhostPose pose, bool shown, bool slingGathering, bool slingLaunching, float deltaTime)
        {
            if (!shown)
            {
                Clear();
                return;
            }

            PlayerEffectSettingsSO effects = _source.Effects;
            _detector.Step(pose, slingGathering, slingLaunching, _source.Stats, effects.HardLandSpeed, effects.RunInterval, deltaTime);
            foreach (GhostBurst burst in _detector.Bursts) Play(burst, pose);
            TickTrail(pose, deltaTime);
        }

        /// <summary>Işınlanma: iz haritanın öbür ucuna uzamaz. Havadaki tozlar çıktıkları yerde kalır.</summary>
        public void Cut()
        {
            _detector.Reset();
            ClearTrails();
        }

        /// <summary>Gizlenme ve ölüm: izler de havadaki tozlar da silinir.</summary>
        public void Clear()
        {
            Cut();
            _dust.Clear();
        }

        private void ClearTrails()
        {
            foreach (List<PaperTrail> pool in _trails.Values)
                foreach (PaperTrail trail in pool) trail.Clear();
            _activeTrail = null;
            _activeKind = GhostTrail.None;
        }

        private void TickTrail(in GhostPose pose, float deltaTime)
        {
            GhostTrail kind = _detector.Trail;
            if (kind != _activeKind)
            {
                _activeKind = kind;
                _activeTrail = kind == GhostTrail.None || _source.Effects.TrailMaterial == null ? null : RentTrail(kind);
            }
            if (_activeTrail != null)
                _activeTrail.Add(Feet(pose.Position, Up(pose)) + Up(pose) * _source.Effects.BodyCenterHeight, deltaTime);

            foreach (List<PaperTrail> pool in _trails.Values)
            {
                foreach (PaperTrail trail in pool)
                {
                    if (!trail.IsAlive) continue;
                    trail.Age(deltaTime, trail == _activeTrail);
                    trail.Rebuild();
                }
            }
        }

        private PaperTrail RentTrail(GhostTrail kind)
        {
            if (!_styles.TryGetValue(kind, out PaperTrailStyle style))
                _styles[kind] = style = PlayerStyle(kind).Flat(_materials.Settings.effectSize, _materials.Settings.effectLife);
            if (!_trails.TryGetValue(style, out List<PaperTrail> pool)) _trails[style] = pool = new List<PaperTrail>();
            foreach (PaperTrail trail in pool)
                if (!trail.IsAlive) return trail;
            if (_trailMaterial == null) _trailMaterial = _materials.Effect();
            var created = new PaperTrail(_container.transform, style, _trailMaterial, SortingLayerName, _trailOrder);
            pool.Add(created);
            return created;
        }

        private PaperTrailStyle PlayerStyle(GhostTrail kind)
        {
            PlayerEffectSettingsSO effects = _source.Effects;
            return kind switch
            {
                GhostTrail.Dash => effects.DashTrail,
                GhostTrail.Swing => effects.SwingTrail,
                GhostTrail.Slingshot => effects.SlingshotTrail,
                GhostTrail.FastFall => effects.FastFallTrail,
                GhostTrail.LaunchPad => effects.LaunchPadTrail,
                _ => effects.HyperTrail
            };
        }

        private static Vector2 Up(in GhostPose pose) => new Vector2(0f, pose.GravityFlipped ? -1f : 1f);

        private Vector2 Feet(Vector2 position, Vector2 up) =>
            position + new Vector2(0f, _source.BoxCenterY) - up * (_source.BoxHeight * 0.5f);

        // Yerler ve yönler PlayerVFXManager'daki karşılıklarıyla aynı.
        private void Play(GhostBurst burst, in GhostPose pose)
        {
            PlayerEffectSettingsSO effects = _source.Effects;
            Vector2 up = Up(pose);
            Vector2 feet = Feet(burst.Position, up);
            Vector2 center = feet + up * effects.BodyCenterHeight;
            Vector2 direction = burst.Direction;
            switch (burst.Kind)
            {
                case GhostBurstKind.Run:
                    _dust.Play(effects.Run, feet + new Vector2(direction.x * 0.15f, 0f), PlayerEffectMath.OnSurface(up, direction.x));
                    break;
                case GhostBurstKind.Jump:
                    _dust.Play(effects.Jump, feet, PlayerEffectMath.OnSurface(up));
                    break;
                case GhostBurstKind.SoftLand:
                    _dust.Play(effects.SoftLand, feet, PlayerEffectMath.OnSurface(up));
                    break;
                case GhostBurstKind.HardLand:
                    _dust.Play(effects.HardLand, feet, PlayerEffectMath.OnSurface(up));
                    break;
                case GhostBurstKind.WallJump:
                    _dust.Play(effects.WallJump, feet + new Vector2(direction.x * _source.BoxHalfWidth, 0f) + up * 0.35f,
                        PlayerEffectMath.OnSurface(new Vector2(-direction.x, 0f)));
                    break;
                case GhostBurstKind.Dash:
                    _dust.Play(effects.Dash, center, PlayerEffectMath.Along(-direction));
                    break;
                case GhostBurstKind.SlingshotLaunch:
                    _dust.Play(effects.SlingshotLaunch, center, PlayerEffectMath.Along(-direction));
                    break;
                case GhostBurstKind.SlingshotSlam:
                {
                    // Değilen yüzey bilinmiyor: gidişin baskın ekseni.
                    Vector2 surface = PlayerEffectMath.HitSurface(direction, false, false, false, false);
                    Vector2 point = surface.x != 0f ? feet + new Vector2(surface.x * _source.BoxHalfWidth, 0f) + up * 0.9f
                        : surface == -up ? feet : feet + up * _source.BoxHeight;
                    _dust.Play(effects.SlingshotSlam, point, PlayerEffectMath.OnSurface(-surface));
                    break;
                }
            }
        }

        private void SetUpDust(ParticleSystem dust)
        {
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            dust.transform.localScale *= _materials.Settings.effectSize;
            var main = dust.main;
            main.startLifetimeMultiplier *= _materials.Settings.effectLife;

            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _materials.Effect(renderer.sharedMaterial);
            renderer.sortingLayerName = SortingLayerName;
            renderer.sortingOrder = _dustOrder;
        }

        public void Dispose()
        {
            foreach (List<PaperTrail> pool in _trails.Values)
                foreach (PaperTrail trail in pool) trail.Dispose();
            _trails.Clear();
            if (_container == null) return;
            if (Application.isPlaying) Object.Destroy(_container);
            else Object.DestroyImmediate(_container);
        }
    }
}
