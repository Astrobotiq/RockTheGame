using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>Oda 10 sapan tutorial'ının adımları (docs/sapan-tutorial-plani.md tablosu).</summary>
    public enum SlingshotTutorialStep
    {
        /// <summary>İpucu yok; kelebek ve N3 gizli. Oyuncu havada ve N1 (ya da N2) menzildeyken başlar.</summary>
        Wait1,
        /// <summary>Zaman N1 için yavaşlıyor; tepede durur.</summary>
        Slow1,
        /// <summary>Zaman 0, "SLINGSHOT" + LT+RT.</summary>
        Hold1,
        /// <summary>Sapan atıldı, zaman 1; oyuncu sütuna uçuyor.</summary>
        Sling1,
        /// <summary>Sütunda; N2 menzile girince yavaşlar.</summary>
        Wait2,
        Slow2,
        /// <summary>Zaman 0, "AGAIN!" + LT+RT.</summary>
        Hold2,
        /// <summary>Sapan dash'i sürüyor, zaman 1.</summary>
        Sling2,
        /// <summary>Sapan dash'i bitti, zaman duruyor; "OUT OF SLINGSHOT", kelebek uçarak geliyor.</summary>
        Freeze3,
        /// <summary>Kelebek geldi; "DASH TO THE BUTTERFLY" + LS.</summary>
        AimFairy,
        /// <summary>Nişan onaylandı; dash tuşu. Zaman hâlâ 0.</summary>
        DashFairy,
        /// <summary>Oyuncu dash'te; zaman 1.</summary>
        Dashing,
        /// <summary>Kelebek toplandı; zaman duruyor, N3 ekranın üstünden iniyor.</summary>
        Freeze4,
        /// <summary>N3 yerinde; "SLINGSHOT AGAIN" + LT+RT.</summary>
        Hold4,
        /// <summary>Bitti; oturumda bir daha çalışmaz.</summary>
        Done
    }

    /// <summary>Akışın her karede aldığı girdiler (<see cref="SlingshotTutorial"/> doldurur).</summary>
    public struct SlingshotTutorialInput
    {
        /// <summary><c>PlayerController.IsInNormalAir</c>.</summary>
        public bool IsAirborne;
        /// <summary><c>PlayerController.IsInNormalGround</c>.</summary>
        public bool IsOnGround;
        public bool HasAnyAnchor;
        public bool CanSlingshot;
        /// <summary>İlgili node'a kanca atılabiliyor (<c>TryCastGrapple</c>).</summary>
        public bool Node1Reachable;
        public bool Node2Reachable;
        public bool Node3Reachable;
        /// <summary>Oyuncu node'lardan birine tek kolla tutunuyor (<c>SwingingState</c>).</summary>
        public bool AnchoredToNode;
        /// <summary><c>CurrentState is SlingshotState</c>.</summary>
        public bool InSlingshot;
        /// <summary>Sapan dash'i bitti, oyuncu fırlatış uçuşunda (<c>NormalState.IsSlingshotFlight</c>, havada).</summary>
        public bool InSlingshotFlight;
        public bool FairyArrived;
        public bool AimedAtFairy;
        /// <summary>Assisted nişan modu: nişan adımı atlanır.</summary>
        public bool SkipAim;
        public bool IsDashing;
        public bool FairyCollected;
        /// <summary>N3 iniş yerine oturdu.</summary>
        public bool Node3Settled;
        /// <summary>Yerçekimine karşı hız: yükselirken &gt; 0.</summary>
        public float VelocityAlongGravity;
        public float UnscaledDt;
        /// <summary><c>PauseManager.BlocksGameplay</c>.</summary>
        public bool Paused;
    }

    /// <summary>
    /// Oda 10 sapan tutorial'ının saf mantığı (<see cref="DashJarTutorialFlow"/> sözleşmesi): girdilerden adımı ve hedef
    /// <c>timeScale</c>'i üretir, Unity'ye dokunmaz. Sayaçlar <see cref="SlingshotTutorialInput.UnscaledDt"/> ile ilerler;
    /// pause'da hiçbir şey ilerlemez. Beklenmeyen durumda zamanı hemen 1'e bırakır.
    /// <para>
    /// Kullanım: <see cref="IsControllingTime"/> true iken <see cref="TargetTimeScale"/> yazılır; false'a döndüğü karede değer tam 1'dir.
    /// </para>
    /// </summary>
    public sealed class SlingshotTutorialFlow
    {
        private readonly SlingshotTutorialSettingsSO _settings;

        private float _rampIn;
        private float _rampOut;
        private float _rampOutFrom = 1f;
        private float _freeze;
        private float _aimHeld;
        private float _aimLost;
        private bool _reachedColumn;

        public SlingshotTutorialFlow(SlingshotTutorialSettingsSO settings)
        {
            _settings = settings;
        }

        public SlingshotTutorialStep Step { get; private set; } = SlingshotTutorialStep.Wait1;

        public float TargetTimeScale { get; private set; } = 1f;

        public bool IsControllingTime =>
            (Step >= SlingshotTutorialStep.Freeze3 && Step <= SlingshotTutorialStep.DashFairy) || Step == SlingshotTutorialStep.Freeze4
            || Step == SlingshotTutorialStep.Hold4
            || Step == SlingshotTutorialStep.Slow1 || Step == SlingshotTutorialStep.Hold1
            || Step == SlingshotTutorialStep.Slow2 || Step == SlingshotTutorialStep.Hold2
            || (Step == SlingshotTutorialStep.Done && !RampOutFinished);

        private bool RampOutFinished => _rampOutFrom >= 1f || _rampOut >= _settings.RampOutDuration;

        /// <summary>Ölümde çağrılır: bitmediyse sütundaysa Wait2'den, değilse Wait1'den başlar; bittiyse kapalı kalır. Zaman hemen 1.</summary>
        public void Reset()
        {
            ClearCounters();
            TargetTimeScale = 1f;
            _rampOutFrom = 1f;
            _rampOut = 0f;
            if (Step != SlingshotTutorialStep.Done)
                Step = _reachedColumn ? SlingshotTutorialStep.Wait2 : SlingshotTutorialStep.Wait1;
        }

        public void Tick(in SlingshotTutorialInput input)
        {
            if (input.Paused) return;

            float dt = Mathf.Max(0f, input.UnscaledDt);

            switch (Step)
            {
                case SlingshotTutorialStep.Wait1:
                case SlingshotTutorialStep.Wait2:
                    // Hangi node menzildeyse onun adımı: N1'i atlayan oyuncu (kenar durum 4) doğrudan ikinci turdan başlar.
                    if (CanStart(input, input.Node1Reachable)) Enter(SlingshotTutorialStep.Slow1);
                    else if (CanStart(input, input.Node2Reachable)) Enter(SlingshotTutorialStep.Slow2);
                    break;

                case SlingshotTutorialStep.Slow1:
                    TickSlow(input, dt, input.Node1Reachable, SlingshotTutorialStep.Hold1, SlingshotTutorialStep.Sling1, SlingshotTutorialStep.Wait1);
                    break;
                case SlingshotTutorialStep.Slow2:
                    TickSlow(input, dt, input.Node2Reachable, SlingshotTutorialStep.Hold2, SlingshotTutorialStep.Sling2, SlingshotTutorialStep.Wait2);
                    break;

                case SlingshotTutorialStep.Hold1:
                    TickHold(input, input.Node1Reachable, SlingshotTutorialStep.Sling1, SlingshotTutorialStep.Wait1);
                    break;
                case SlingshotTutorialStep.Hold2:
                    TickHold(input, input.Node2Reachable, SlingshotTutorialStep.Sling2, SlingshotTutorialStep.Wait2);
                    break;

                case SlingshotTutorialStep.Sling1:
                    if (input.IsOnGround)
                    {
                        _reachedColumn = true;
                        Step = SlingshotTutorialStep.Wait2;
                    }
                    break;

                case SlingshotTutorialStep.Sling2:
                    if (input.InSlingshotFlight) Enter(SlingshotTutorialStep.Freeze3);
                    else if (input.IsOnGround) Step = SlingshotTutorialStep.Wait2;
                    break;

                case SlingshotTutorialStep.Freeze3:
                    _freeze += dt;
                    if (input.FairyArrived && _freeze >= _settings.Freeze3Duration) EnterAimFairy(input);
                    break;

                case SlingshotTutorialStep.AimFairy:
                    if (input.IsDashing) { Step = SlingshotTutorialStep.Dashing; break; }
                    _aimHeld = input.AimedAtFairy ? _aimHeld + dt : 0f;
                    if (_aimHeld >= _settings.AimConfirmTime) EnterDashFairy();
                    break;

                case SlingshotTutorialStep.DashFairy:
                    if (input.IsDashing) { Step = SlingshotTutorialStep.Dashing; break; }
                    _aimLost = input.AimedAtFairy ? 0f : _aimLost + dt;
                    if (!input.SkipAim && _aimLost >= _settings.AimLostGrace) EnterAimFairy(input);
                    break;

                case SlingshotTutorialStep.Dashing:
                    if (input.IsDashing && !input.FairyCollected) break;
                    if (input.FairyCollected)
                    {
                        // Dash bitmeden toplandıysa bitişini bekle: zaman dash'in ortasında donmasın.
                        if (input.IsDashing) break;
                        Enter(SlingshotTutorialStep.Freeze4);
                    }
                    else Step = SlingshotTutorialStep.Wait2; // Iska: ceza yok, zaman 1 kalır; oyuncu düşer, ölüm sıfırlar.
                    break;

                case SlingshotTutorialStep.Freeze4:
                    _freeze += dt;
                    if (input.Node3Settled && _freeze >= _settings.Freeze4Duration) Step = SlingshotTutorialStep.Hold4;
                    break;

                case SlingshotTutorialStep.Hold4:
                    if (input.InSlingshot) { Finish(ramp: true); break; }
                    // Tek kolla tutunma: zaman durmaya devam eder. Aksi halde erişilemiyorsa ya da yere inildiyse zamanı bırak.
                    if (!input.AnchoredToNode && (!input.IsAirborne || !input.Node3Reachable)) Finish(ramp: false);
                    break;

                case SlingshotTutorialStep.Done:
                    if (!RampOutFinished) _rampOut += dt;
                    break;
            }

            TargetTimeScale = ComputeTimeScale();
        }

        private void TickSlow(in SlingshotTutorialInput input, float dt, bool reachable, SlingshotTutorialStep hold,
            SlingshotTutorialStep sling, SlingshotTutorialStep wait)
        {
            if (input.InSlingshot) { Enter(sling); return; }
            if (ShouldAbort(input, reachable)) { Enter(wait); return; }
            _rampIn += dt;
            if (input.VelocityAlongGravity <= 0f && RampInProgress() >= 1f) Enter(hold);
        }

        private void TickHold(in SlingshotTutorialInput input, bool reachable, SlingshotTutorialStep sling, SlingshotTutorialStep wait)
        {
            if (input.InSlingshot) { Enter(sling); return; }
            // Tek kolla tutunma (SwingingState, IsAirborne false): zaman durmaya devam eder.
            if (input.AnchoredToNode) return;
            if (ShouldAbort(input, reachable)) Enter(wait);
        }

        private static bool CanStart(in SlingshotTutorialInput input, bool reachable) =>
            input.IsAirborne && !input.HasAnyAnchor && input.CanSlingshot && reachable;

        private static bool ShouldAbort(in SlingshotTutorialInput input, bool reachable) =>
            !input.IsAirborne || input.HasAnyAnchor || !input.CanSlingshot || !reachable;

        private void Enter(SlingshotTutorialStep step)
        {
            ClearCounters();
            Step = step;
        }

        private void EnterAimFairy(in SlingshotTutorialInput input)
        {
            _aimHeld = 0f;
            _aimLost = 0f;
            Step = input.SkipAim ? SlingshotTutorialStep.DashFairy : SlingshotTutorialStep.AimFairy;
        }

        private void EnterDashFairy()
        {
            _aimLost = 0f;
            Step = SlingshotTutorialStep.DashFairy;
        }

        /// <summary><paramref name="ramp"/> false ise zaman hemen 1 olur (güvence); true ise o anki ölçekten 1'e rampa.</summary>
        private void Finish(bool ramp)
        {
            _rampOutFrom = ramp ? Mathf.Max(TargetTimeScale, _settings.SlowScale) : 1f;
            _rampOut = 0f;
            Step = SlingshotTutorialStep.Done;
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
                case SlingshotTutorialStep.Slow1:
                case SlingshotTutorialStep.Slow2:
                    return Mathf.Lerp(1f, _settings.SlowScale, RampInProgress());
                case SlingshotTutorialStep.Hold1:
                case SlingshotTutorialStep.Hold2:
                case SlingshotTutorialStep.AimFairy:
                case SlingshotTutorialStep.DashFairy:
                case SlingshotTutorialStep.Hold4:
                    return _settings.HoldScale;
                case SlingshotTutorialStep.Freeze3:
                    return FreezeScale(_settings.Freeze3Duration);
                case SlingshotTutorialStep.Freeze4:
                    return FreezeScale(_settings.Freeze4Duration);
                case SlingshotTutorialStep.Done:
                    if (RampOutFinished) return 1f;
                    return Mathf.Lerp(_rampOutFrom, 1f, Mathf.Clamp01(_rampOut / _settings.RampOutDuration));
                default:
                    return 1f;
            }
        }

        private float FreezeScale(float duration)
        {
            float f = duration <= 0f ? 1f : Mathf.Clamp01(_freeze / duration);
            return Mathf.Lerp(1f, _settings.HoldScale, f);
        }
    }
}
