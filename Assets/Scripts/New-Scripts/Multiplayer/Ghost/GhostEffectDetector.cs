using System.Collections.Generic;
using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Multiplayer.Ghost
{
    /// <summary>Hayaletin şu an sürdürdüğü iz.</summary>
    public enum GhostTrail { None, Dash, Swing, Slingshot, FastFall, LaunchPad, Hyper }

    /// <summary>Hayaletin bir anda çıkardığı toz ya da patlama.</summary>
    public enum GhostBurstKind { Run, Jump, SoftLand, HardLand, WallJump, Dash, SlingshotLaunch, SlingshotSlam }

    public struct GhostBurst
    {
        public GhostBurstKind Kind;
        /// <summary>Efektin çıktığı andaki poz konumu (hayaletin kökü, ayak ya da gövde değil).</summary>
        public Vector2 Position;
        /// <summary>Koşu tozunda gidişin tersi, duvar zıplamasında duvarın yönü, patlamalarda ve çarpmada gidiş yönü.</summary>
        public Vector2 Direction;
    }

    /// <summary>
    /// Hangi efektin oynayacağını yalnız hayaletin pozundan bulur (ağ mesajında ve kayıtta yalnız dash, salınım ve duvar
    /// durumu var). Saf mantık. Emin olunamayan durumda hiçbir şey çıkmaz (docs/hayalet-efekt-plani.md).
    /// </summary>
    public sealed class GhostEffectDetector
    {
        /// <summary>Ara değerli pozda dash'ten bir örnek önce hız dash hızına doğru yükselir, bayrak henüz kapalıdır:
        /// yalnız hızdan anlaşılan izler bir örnek aralığından (20 Hz: 0,05 sn) uzun sürmeli.</summary>
        private const float ConfirmSeconds = 0.06f;
        private const float RunSpeed = 0.1f;
        private const float FallPeakSeconds = 0.12f;
        private const float WallJumpSeconds = 0.15f;
        private const float WallJumpAway = 0.2f;
        private const float HyperAfterDashSeconds = 0.25f;
        private const float DirectionMinMove = 0.05f;
        private const float SlamSeconds = 0.1f;
        private const float SlamSpeedRatio = 0.35f;
        private const float SlingCompletedRatio = 0.6f;
        private const float SlamLandMute = 0.1f;

        private readonly List<GhostBurst> _bursts = new List<GhostBurst>();

        private bool _hasSample;
        private Vector2 _position;
        private bool _grounded, _dashing, _launching, _flipped;
        private byte _dashCount;
        private int _moveX;
        private float _runTimer;
        private float _fallPeak, _fallAge;
        private float _sinceDash = float.PositiveInfinity;
        private bool _dashPending, _slingPending;
        private Vector2 _dashOrigin, _slingOrigin;
        private bool _slingTrail;
        private float _flightSeconds;
        private Vector2 _flightDirection;
        private bool _cutPending;
        private float _cutSeconds;
        private float _sinceFloorSlam = float.PositiveInfinity;
        private bool _wallArmed;
        private Vector2 _wallPosition;
        private float _wallSide, _wallAge;
        private bool _hyper, _pad, _padBlocked;
        private float _padSeconds, _fallSeconds;

        public GhostTrail Trail { get; private set; }
        /// <summary>Son adımda çıkanlar; her <see cref="Step"/> baştan doldurur.</summary>
        public IReadOnlyList<GhostBurst> Bursts => _bursts;

        /// <summary>Işınlanma, gizlenme, ceza balonu: geçmiş unutulur.</summary>
        public void Reset()
        {
            _bursts.Clear();
            Trail = GhostTrail.None;
            _hasSample = false;
            _moveX = 0;
            _runTimer = 0f;
            _fallPeak = _fallAge = 0f;
            _sinceDash = _sinceFloorSlam = float.PositiveInfinity;
            _dashPending = _slingPending = _slingTrail = _cutPending = false;
            _flightSeconds = _cutSeconds = 0f;
            _wallArmed = _hyper = _pad = _padBlocked = false;
            _padSeconds = _fallSeconds = 0f;
        }

        /// <param name="slingGathering">ve <paramref name="slingLaunching"/>: <c>SlingPoseDetector</c>'ın bu pozdaki sonucu.</param>
        /// <param name="hardLandSpeed">Oyuncunun efekt ayarındaki sert iniş hızı ve koşu tozu aralığı.</param>
        public void Step(in GhostPose pose, bool slingGathering, bool slingLaunching, PlayerStatsSO stats,
            float hardLandSpeed, float runInterval, float deltaTime)
        {
            _bursts.Clear();
            if (pose.IsHidden || pose.InBubble)
            {
                Reset();
                return;
            }
            if (!_hasSample)
            {
                Remember(pose, slingLaunching);
                _hasSample = true;
                return;
            }

            float upSign = pose.GravityFlipped ? -1f : 1f;
            float up = pose.VerticalVelocity * upSign;
            Vector2 delta = pose.Position - _position;
            if (Mathf.Abs(delta.x) > 1e-4f) _moveX = delta.x > 0f ? 1 : -1;
            bool wall = pose.IsWallClimbing || pose.IsWallSliding;
            bool sling = slingGathering || slingLaunching;
            bool free = !pose.IsDashing && !pose.IsSwinging && !wall;
            float speed = new Vector2(pose.Speed, pose.VerticalVelocity).magnitude;

            StepDash(pose, delta, deltaTime);
            StepSling(pose, slingLaunching, delta, speed, wall, stats, deltaTime);
            StepGround(pose, up, free && !sling, hardLandSpeed, runInterval, deltaTime);
            StepWallJump(pose, up, wall, sling, stats, deltaTime);

            bool airFree = !pose.IsGrounded && free && !sling && !_slingTrail;

            // Hyper: dash'in hemen ardından havada, dash'in kendisinin ulaşamayacağı yatay hız.
            float hyperSpeed = (stats.DashSpeed + stats.SuperJumpH) * 0.5f;
            if (!_hyper && airFree && _sinceDash <= HyperAfterDashSeconds && pose.Speed > hyperSpeed) _hyper = true;
            else if (_hyper && (!airFree || pose.Speed <= stats.MaxRun * 1.02f)) _hyper = false;

            // Launch pad: zıplamadan hızlı yükseliş. Dash, salınım, sapan ya da yerçekimi dönmesinden kalan hız sayılmaz.
            bool fast = up > stats.JumpSpeed * 1.2f;
            if (pose.IsDashing || pose.IsSwinging || sling || _slingTrail || pose.GravityFlipped != _flipped) _padBlocked = true;
            else if (!fast || pose.IsGrounded || wall) _padBlocked = false;
            _padSeconds = airFree && fast && !_padBlocked ? _padSeconds + deltaTime : 0f;
            if (_padSeconds >= ConfirmSeconds) _pad = true;
            else if (!airFree || up <= 0f || _padBlocked) _pad = false;

            // Normal düşüş MaxFall'da durur; üstü hızlı düşüş.
            _fallSeconds = airFree && -up > stats.MaxFall * 1.02f ? _fallSeconds + deltaTime : 0f;

            if (pose.IsDashing) Trail = GhostTrail.Dash;
            else if (_slingTrail) Trail = GhostTrail.Slingshot;
            else if (pose.IsSwinging) Trail = GhostTrail.Swing;
            else if (_hyper) Trail = GhostTrail.Hyper;
            else if (_pad) Trail = GhostTrail.LaunchPad;
            else if (_fallSeconds >= ConfirmSeconds) Trail = GhostTrail.FastFall;
            else Trail = GhostTrail.None;

            Remember(pose, slingLaunching);
        }

        private void Remember(in GhostPose pose, bool launching)
        {
            _position = pose.Position;
            _grounded = pose.IsGrounded;
            _dashing = pose.IsDashing;
            _dashCount = pose.DashCount;
            _flipped = pose.GravityFlipped;
            _launching = launching;
        }

        // Yön başlama anında bilinmiyor (poz konumu dash'ten önceki yolu taşır): sonraki ilk harekette patlar.
        private void StepDash(in GhostPose pose, Vector2 delta, float deltaTime)
        {
            if (_dashPending && delta.magnitude > DirectionMinMove)
            {
                Add(GhostBurstKind.Dash, _dashOrigin, delta.normalized);
                _dashPending = false;
            }
            else if (!pose.IsDashing) _dashPending = false;

            if (pose.IsDashing && (!_dashing || pose.DashCount != _dashCount))
            {
                _dashPending = true;
                _dashOrigin = pose.Position;
            }

            if (pose.IsDashing) _sinceDash = 0f;
            else if (pose.IsSwinging) _sinceDash = float.PositiveInfinity;
            else _sinceDash += deltaTime;
        }

        private void StepSling(in GhostPose pose, bool launching, Vector2 delta, float speed, bool wall,
            PlayerStatsSO stats, float deltaTime)
        {
            if (launching && !_launching)
            {
                _slingPending = true;
                _slingOrigin = pose.Position;
                _slingTrail = true;
                _cutPending = false;
                _flightSeconds = 0f;
                _flightDirection = Vector2.zero;
            }
            else if (launching)
            {
                _flightSeconds += deltaTime;
                if (delta.magnitude > DirectionMinMove)
                {
                    _flightDirection = delta.normalized;
                    if (_slingPending) Add(GhostBurstKind.SlingshotLaunch, _slingOrigin, _flightDirection);
                    _slingPending = false;
                }
            }
            else if (_launching)
            {
                _slingPending = false;
                _cutPending = _flightSeconds < stats.SlingDashDuration * SlingCompletedRatio;
                _cutSeconds = 0f;
            }

            _sinceFloorSlam += deltaTime;
            bool caught = pose.IsSwinging || pose.IsDashing || pose.LeftAnchor.HasValue || pose.RightAnchor.HasValue;
            if (_cutPending && !launching)
            {
                // Ara değerli hız uçuş hızından sıfıra birkaç karede iner.
                if (caught || _flightDirection == Vector2.zero || _cutSeconds > SlamSeconds) _cutPending = false;
                else if (speed < stats.SlingDashSpeed * SlamSpeedRatio)
                {
                    Add(GhostBurstKind.SlingshotSlam, pose.Position, _flightDirection);
                    _cutPending = _slingTrail = false;
                    float upSign = pose.GravityFlipped ? -1f : 1f;
                    if (Mathf.Abs(_flightDirection.y) > Mathf.Abs(_flightDirection.x) && _flightDirection.y * upSign < 0f)
                        _sinceFloorSlam = 0f;
                }
                _cutSeconds += deltaTime;
            }

            if (_slingTrail && !launching && !_cutPending
                && (speed < stats.SlingshotSwapMinSpeed || pose.IsGrounded || wall || caught))
                _slingTrail = false;
            if (caught) _slingTrail = false;
        }

        private void StepGround(in GhostPose pose, float up, bool free, float hardLandSpeed, float runInterval, float deltaTime)
        {
            if (pose.IsGrounded != _grounded)
            {
                if (!pose.IsGrounded)
                {
                    if (up > 0f) Add(GhostBurstKind.Jump, pose.Position, Vector2.zero);
                }
                else if (_sinceFloorSlam >= SlamLandMute)
                {
                    Add(_fallPeak >= hardLandSpeed ? GhostBurstKind.HardLand : GhostBurstKind.SoftLand, pose.Position, Vector2.zero);
                }
            }

            // Yere değdiği pozda düşüş hızı çoktan sönmüş olabilir: kısa süre önceki en büyüğü tutulur.
            if (pose.IsGrounded) _fallPeak = 0f;
            else if (-up >= _fallPeak || _fallAge > FallPeakSeconds)
            {
                _fallPeak = Mathf.Max(0f, -up);
                _fallAge = 0f;
            }
            else _fallAge += deltaTime;

            _runTimer -= deltaTime;
            if (_runTimer <= 0f && pose.IsGrounded && free && pose.Speed > RunSpeed && _moveX != 0)
            {
                _runTimer = runInterval;
                Add(GhostBurstKind.Run, pose.Position, new Vector2(-_moveX, 0f));
            }
        }

        // Duvardan ayrılıp duvardan uzaklaşarak yükselme. Gönderen duvardayken duvara bakar.
        private void StepWallJump(in GhostPose pose, float up, bool wall, bool sling, PlayerStatsSO stats, float deltaTime)
        {
            if (wall)
            {
                _wallArmed = true;
                _wallPosition = pose.Position;
                _wallSide = pose.FacingRight ^ pose.GravityFlipped ? 1f : -1f;
                _wallAge = 0f;
                return;
            }
            if (!_wallArmed) return;

            _wallAge += deltaTime;
            if (pose.IsGrounded || pose.IsDashing || pose.IsSwinging || sling || _wallAge > WallJumpSeconds)
            {
                _wallArmed = false;
            }
            else if (up > stats.JumpSpeed * 0.5f && (pose.Position.x - _wallPosition.x) * _wallSide < -WallJumpAway)
            {
                Add(GhostBurstKind.WallJump, _wallPosition, new Vector2(_wallSide, 0f));
                _wallArmed = false;
            }
        }

        private void Add(GhostBurstKind kind, Vector2 position, Vector2 direction) =>
            _bursts.Add(new GhostBurst { Kind = kind, Position = position, Direction = direction });
    }
}
