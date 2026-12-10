using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>Oda 6 kavanoz tutorial'ının adımları (docs/superpowers/specs/2026-11-29-fairy-jar-design.md tablosu).</summary>
    public enum DashJarTutorialStep
    {
        /// <summary>İpuçları gizli; oyuncu havada kavanoza alttan yükselirken, hakkı bitmiş, dash'i duruyor ve kavanoz menzilde olunca başlar.</summary>
        Waiting,
        /// <summary>Zaman yavaşlıyor, yükseliş sürüyor; kavanozun <c>AimStandoff</c> kadar altında ya da tepede durur.</summary>
        Slowing,
        /// <summary>Zaman durdu; "Aim at Jar" + LS.</summary>
        Aim,
        /// <summary>Nişan onaylandı; "Dash" + Batı tuşu. Zaman hâlâ durur.</summary>
        Dash,
        /// <summary>Oyuncu dash'te; zaman 1, ipucu yok.</summary>
        Dashing,
        /// <summary>Dash bitti, kavanoz kırık; son node rahat menzile girene (ya da tepeye) kadar zaman akar, ipucu yok.</summary>
        Climbing,
        /// <summary>Son node menzilde; zaman hızla durur, "Slingshot Ready" + LT+RT.</summary>
        Refilled,
        /// <summary>Bitti: zaman normale dönüyor; oturumda bir daha çalışmaz.</summary>
        Done
    }

    /// <summary>Akışın her karede aldığı girdiler (<see cref="DashJarTutorial"/> doldurur).</summary>
    public struct DashJarTutorialInput
    {
        /// <summary><c>PlayerController.IsInNormalAir</c>.</summary>
        public bool IsAirborne;
        public bool HasAnyAnchor;
        public bool CanSlingshot;
        public bool HasDashCharge;
        /// <summary>Kavanoz asılı ya da düşüyor (kırılmamış).</summary>
        public bool JarIntact;
        /// <summary>Kavanoz dash menzilinde ve arada engel yok.</summary>
        public bool JarInDashReach;
        /// <summary>Sol stick kavanoza doğru (açı toleransı içinde).</summary>
        public bool AimedAtJar;
        /// <summary><c>CurrentState is DashState</c>.</summary>
        public bool IsDashing;
        /// <summary>Kavanoz dash ile kırıldı (ölümde sıfırlanır).</summary>
        public bool JarBrokenByDash;
        /// <summary>Slingshot atılacak son node kanca menzilinde.</summary>
        public bool NodeReachable;
        /// <summary>Oyuncunun son node'a uzaklığı.</summary>
        public float NodeDistance;
        /// <summary>Kavanozun oyuncudan yerçekimine karşı yüksekliği: kavanoz yukarıdaysa &gt; 0.</summary>
        public float JarRise;
        public bool AnchoredToSlingshotNode;
        /// <summary>Bir anchor son node dışında bir yerde.</summary>
        public bool AnchoredElsewhere;
        /// <summary><c>CurrentState is SlingshotState</c>.</summary>
        public bool InSlingshot;
        /// <summary>Yerçekimine karşı hız: yükselirken &gt; 0.</summary>
        public float VelocityAlongGravity;
        public float UnscaledDt;
        /// <summary><c>PauseManager.BlocksGameplay</c>.</summary>
        public bool Paused;
    }

    /// <summary>
    /// Oda 6 kavanoz tutorial'ının saf mantığı (<see cref="SwingTutorialFlow"/> kalıbı): girdilerden adımı ve hedef <c>timeScale</c>'i
    /// üretir, Unity'ye dokunmaz. Sayaçlar <see cref="DashJarTutorialInput.UnscaledDt"/> ile ilerler; pause'da hiçbir şey ilerlemez.
    /// Akış oyuncuyu cezalandırmaz: beklenmeyen durumda zamanı hemen 1'e bırakır.
    /// <para>
    /// Kullanım: <see cref="IsControllingTime"/> true iken <see cref="TargetTimeScale"/> yazılır; false'a döndüğü karede değer tam 1'dir.
    /// </para>
    /// </summary>
    public sealed class DashJarTutorialFlow
    {
        private readonly DashJarTutorialSettingsSO _settings;

        private float _rampIn;
        private float _rampOut;
        private float _rampOutFrom = 1f;
        private float _freeze;
        private float _aimHeld;
        private float _aimLost;

        public DashJarTutorialFlow(DashJarTutorialSettingsSO settings)
        {
            _settings = settings;
        }

        public DashJarTutorialStep Step { get; private set; } = DashJarTutorialStep.Waiting;

        public float TargetTimeScale { get; private set; } = 1f;

        public bool IsControllingTime =>
            Step == DashJarTutorialStep.Slowing || Step == DashJarTutorialStep.Aim || Step == DashJarTutorialStep.Dash
            || Step == DashJarTutorialStep.Refilled
            || (Step == DashJarTutorialStep.Done && !RampOutFinished);

        private bool RampOutFinished => _rampOutFrom >= 1f || _rampOut >= _settings.RampOutDuration;

        /// <summary>Ölümde çağrılır: bitmediyse baştan oynar, bittiyse kapalı kalır; zaman hemen 1.</summary>
        public void Reset()
        {
            ClearCounters();
            TargetTimeScale = 1f;
            _rampOutFrom = 1f;
            _rampOut = 0f;
            if (Step != DashJarTutorialStep.Done) Step = DashJarTutorialStep.Waiting;
        }

        public void Tick(in DashJarTutorialInput input)
        {
            if (input.Paused) return;

            float dt = Mathf.Max(0f, input.UnscaledDt);

            switch (Step)
            {
                case DashJarTutorialStep.Waiting:
                    if (CanStart(input)) EnterSlowing();
                    break;

                case DashJarTutorialStep.Slowing:
                    // Erken dash de öğretilen şeydir: akış dash'i takip eder.
                    if (input.IsDashing) { Step = DashJarTutorialStep.Dashing; break; }
                    if (ShouldAbort(input)) { Abort(); break; }
                    _rampIn += dt;
                    // Güçlü slingshot kavanozun üstüne çıkar ve dash aşağı olur: kavanozun altında dur. Zayıfsa tepede dur.
                    bool atAimPoint = input.VelocityAlongGravity > 0f && input.JarRise <= _settings.AimStandoff;
                    if (atAimPoint || (input.VelocityAlongGravity <= 0f && RampInProgress() >= 1f)) EnterAim();
                    break;

                case DashJarTutorialStep.Aim:
                    if (input.IsDashing) { Step = DashJarTutorialStep.Dashing; break; }
                    if (ShouldAbort(input)) { Abort(); break; }
                    _aimHeld = input.AimedAtJar ? _aimHeld + dt : 0f;
                    if (_aimHeld >= _settings.AimConfirmTime)
                    {
                        Step = DashJarTutorialStep.Dash;
                        _aimLost = 0f;
                    }
                    break;

                case DashJarTutorialStep.Dash:
                    if (input.IsDashing) { Step = DashJarTutorialStep.Dashing; break; }
                    if (ShouldAbort(input)) { Abort(); break; }
                    _aimLost = input.AimedAtJar ? 0f : _aimLost + dt;
                    if (_aimLost >= _settings.AimLostGrace) EnterAim();
                    break;

                case DashJarTutorialStep.Dashing:
                    if (input.IsDashing) break;
                    if (input.JarBrokenByDash)
                    {
                        Step = DashJarTutorialStep.Climbing;
                        TickClimbing(input);
                    }
                    else Abort(); // Iska: ceza yok, yeniden dener.
                    break;

                case DashJarTutorialStep.Climbing:
                    TickClimbing(input);
                    break;

                case DashJarTutorialStep.Refilled:
                    if (input.InSlingshot || input.AnchoredElsewhere) { Finish(ramp: true); break; }
                    // İlk kol son node'a tutununca oyuncu SwingingState'e geçer (IsAirborne false): zaman durmaya devam eder.
                    if (!input.AnchoredToSlingshotNode && (!input.IsAirborne || !input.NodeReachable))
                    {
                        Finish(ramp: false);
                        break;
                    }
                    _freeze += dt;
                    break;

                case DashJarTutorialStep.Done:
                    if (!RampOutFinished) _rampOut += dt;
                    break;
            }

            TargetTimeScale = ComputeTimeScale();
        }

        /// <summary>Dash sonrası yükseliş: zaman akar, son node'a dash'in bittiği yerden yetişilemese de süzülerek yaklaşılır.</summary>
        private void TickClimbing(in DashJarTutorialInput input)
        {
            if (input.InSlingshot || input.AnchoredElsewhere) { Finish(ramp: false); return; }

            bool atApex = input.VelocityAlongGravity <= 0f;
            bool comfortable = input.NodeDistance <= _settings.NodeFreezeDistance;
            if (input.AnchoredToSlingshotNode || (input.IsAirborne && input.NodeReachable && (comfortable || atApex)))
            {
                Step = DashJarTutorialStep.Refilled;
                _freeze = 0f;
                return;
            }

            // Yetişilemedi: oturumluk hakkı harcama, ölümden sonra (kavanoz yenilenince) yeniden oynasın.
            if (!input.IsAirborne || atApex) Abort();
        }

        private static bool CanStart(in DashJarTutorialInput input) =>
            input.IsAirborne && !input.HasAnyAnchor && !input.CanSlingshot && input.HasDashCharge
            && input.JarIntact && input.JarInDashReach && input.JarRise > 0f && input.VelocityAlongGravity > 0f;

        private static bool ShouldAbort(in DashJarTutorialInput input) =>
            !input.IsAirborne || input.HasAnyAnchor || !input.HasDashCharge || !input.JarIntact || !input.JarInDashReach;

        private void EnterSlowing()
        {
            ClearCounters();
            Step = DashJarTutorialStep.Slowing;
        }

        private void EnterAim()
        {
            _aimHeld = 0f;
            _aimLost = 0f;
            Step = DashJarTutorialStep.Aim;
        }

        private void Abort()
        {
            ClearCounters();
            Step = DashJarTutorialStep.Waiting;
        }

        /// <summary><paramref name="ramp"/> false ise zaman hemen 1 olur (güvence); true ise o anki ölçekten 1'e rampa.</summary>
        private void Finish(bool ramp)
        {
            _rampOutFrom = ramp ? Mathf.Max(TargetTimeScale, _settings.SlowScale) : 1f;
            _rampOut = 0f;
            Step = DashJarTutorialStep.Done;
        }

        private void ClearCounters()
        {
            _rampIn = 0f;
            _freeze = 0f;
            _aimHeld = 0f;
            _aimLost = 0f;
        }

        private float RampInProgress() =>
            _settings.RampInDuration <= 0f ? 1f : Mathf.Clamp01(_rampIn / _settings.RampInDuration);

        private float ComputeTimeScale()
        {
            switch (Step)
            {
                case DashJarTutorialStep.Slowing:
                    return Mathf.Lerp(1f, _settings.SlowScale, RampInProgress());
                case DashJarTutorialStep.Aim:
                case DashJarTutorialStep.Dash:
                    return _settings.HoldScale;
                case DashJarTutorialStep.Refilled:
                    float f = _settings.RefillFreezeDuration <= 0f ? 1f : Mathf.Clamp01(_freeze / _settings.RefillFreezeDuration);
                    return Mathf.Lerp(1f, _settings.HoldScale, f);
                case DashJarTutorialStep.Done:
                    if (RampOutFinished) return 1f;
                    return Mathf.Lerp(_rampOutFrom, 1f, Mathf.Clamp01(_rampOut / _settings.RampOutDuration));
                default:
                    return 1f;
            }
        }
    }
}
