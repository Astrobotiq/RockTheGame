using UnityEngine;

namespace New_Scripts.Tutorial
{
    /// <summary>Oda 10 sapan tutorial'ının adımları (docs/systems/slingshot-tutorial.md).</summary>
    public enum SlingshotTutorialStep
    {
        /// <summary>İpucu yok. Oyuncu havada ve N1 menzildeyken başlar.</summary>
        Wait1,
        /// <summary>Zaman N1 için yavaşlıyor; tepede durur.</summary>
        Slow1,
        /// <summary>Zaman 0, "SLINGSHOT" + LT+RT.</summary>
        Hold1,
        /// <summary>Sapan atıldı, zaman 1; oyuncu sütuna uçuyor.</summary>
        Sling1,
        /// <summary>Sütunda; N2'ye sapan ipucusuz, serbest.</summary>
        Wait2,
        /// <summary>İkinci sapan ve uçuşu; oyuncu kelebeğin dash menziline girene kadar zaman akar.</summary>
        Sling2,
        /// <summary>Uçuşta kelebek menzile girdi (ya da en yakın nokta geçildi), zaman duruyor; "OUT OF SLINGSHOT".</summary>
        Freeze3,
        /// <summary>"DASH TO THE BUTTERFLY" + LS.</summary>
        AimFairy,
        /// <summary>Nişan onaylandı; dash tuşu. Zaman hâlâ 0.</summary>
        DashFairy,
        /// <summary>Oyuncu dash'te; zaman 1.</summary>
        Dashing,
        /// <summary>Kelebek alındı; zaman duruyor, "SLINGSHOT AGAIN" + LT+RT (N3).</summary>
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
        /// <summary>Kanca atılabiliyor (<c>TryCastGrapple</c>).</summary>
        public bool Node1Reachable;
        public bool Node2Reachable;
        public bool Node3Reachable;
        /// <summary>Oyuncu N1'e ya da N3'e tek kolla tutunuyor (<c>SwingingState</c>).</summary>
        public bool AnchoredToNode;
        /// <summary><c>CurrentState is SlingshotState</c>.</summary>
        public bool InSlingshot;
        /// <summary>Sapan dash'i bitti, oyuncu fırlatış uçuşunda (<c>NormalState.IsSlingshotFlight</c>, havada).</summary>
        public bool InSlingshotFlight;
        /// <summary>Oyuncunun kelebeğe uzaklığı.</summary>
        public float FairyDistance;
        /// <summary><c>PlayerStatsSO.DashDistance</c>.</summary>
        public float DashRange;
        public bool AimedAtFairy;
        /// <summary>Assisted nişan modu: nişan adımı atlanır.</summary>
        public bool SkipAim;
        public bool IsDashing;
        public bool FairyCollected;
        /// <summary>Yerçekimine karşı hız: yükselirken &gt; 0.</summary>
        public float VelocityAlongGravity;
        public float UnscaledDt;
        /// <summary><c>PauseManager.BlocksGameplay</c>.</summary>
        public bool Paused;
    }

    /// <summary>
    /// Oda 10 sapan tutorial'ının saf mantığı (<see cref="DashJarTutorialFlow"/> sözleşmesi): girdilerden adımı ve hedef
    /// <c>timeScale</c>'i üretir, Unity'ye dokunmaz. Üç durma var: N1'de ilk sapan, ikinci sapandan sonra kelebek, kelebekten sonra N3'te sapan.
    /// Beklenmeyen durumda zamanı hemen 1'e bırakır. <see cref="IsControllingTime"/> false'a döndüğü karede değer tam 1'dir.
    /// </summary>
    public sealed class SlingshotTutorialFlow
    {
        /// <summary>Kelebekten bu kadar uzaklaşıldıysa en yakın nokta geçilmiştir.</summary>
        private const float PassedMargin = 0.25f;

        private readonly SlingshotTutorialSettingsSO _settings;

        private float _rampIn;
        private float _rampOut;
        private float _rampOutFrom = 1f;
        private float _freeze;
        private float _aimHeld;
        private float _aimLost;
        private bool _reachedColumn;
        private bool _inFlight;
        private float _closest;

        public SlingshotTutorialFlow(SlingshotTutorialSettingsSO settings)
        {
            _settings = settings;
        }

        public SlingshotTutorialStep Step { get; private set; } = SlingshotTutorialStep.Wait1;

        public float TargetTimeScale { get; private set; } = 1f;

        public bool IsControllingTime =>
            Step == SlingshotTutorialStep.Slow1 || Step == SlingshotTutorialStep.Hold1
            || (Step >= SlingshotTutorialStep.Freeze3 && Step <= SlingshotTutorialStep.DashFairy) || Step == SlingshotTutorialStep.Hold4
            || (Step == SlingshotTutorialStep.Done && !RampOutFinished);

        private bool RampOutFinished => _rampOutFrom >= 1f || _rampOut >= _settings.RampOutDuration;

        /// <summary>Ölümde: bitmediyse sütuna ulaşıldıysa Wait2'den, değilse Wait1'den başlar; bittiyse kapalı kalır. Zaman hemen 1.</summary>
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
                    // N2'ye sapan ipucusuz: N1'i atlayan da sütundaki gibi ikinci sapana geçer.
                    if (input.InSlingshot && input.Node2Reachable) Enter(SlingshotTutorialStep.Sling2);
                    else if (Step == SlingshotTutorialStep.Wait1 && CanStart(input)) Enter(SlingshotTutorialStep.Slow1);
                    break;

                case SlingshotTutorialStep.Slow1:
                    if (input.InSlingshot) { Enter(SlingshotTutorialStep.Sling1); break; }
                    if (ShouldAbort(input)) { Enter(SlingshotTutorialStep.Wait1); break; }
                    _rampIn += dt;
                    if (input.VelocityAlongGravity <= 0f && RampInProgress() >= 1f) Enter(SlingshotTutorialStep.Hold1);
                    break;

                case SlingshotTutorialStep.Hold1:
                    if (input.InSlingshot) { Enter(SlingshotTutorialStep.Sling1); break; }
                    // Tek kolla tutunma (SwingingState, IsAirborne false): zaman durmaya devam eder.
                    if (input.AnchoredToNode) break;
                    if (ShouldAbort(input)) Enter(SlingshotTutorialStep.Wait1);
                    break;

                case SlingshotTutorialStep.Sling1:
                    if (input.IsOnGround)
                    {
                        _reachedColumn = true;
                        Step = SlingshotTutorialStep.Wait2;
                    }
                    break;

                case SlingshotTutorialStep.Sling2:
                    TickFlight(input);
                    break;

                case SlingshotTutorialStep.Freeze3:
                    _freeze += dt;
                    if (_freeze >= _settings.Freeze3Duration) EnterAimFairy(input);
                    break;

                case SlingshotTutorialStep.AimFairy:
                    if (input.IsDashing) { Step = SlingshotTutorialStep.Dashing; break; }
                    _aimHeld = input.AimedAtFairy ? _aimHeld + dt : 0f;
                    if (_aimHeld >= _settings.AimConfirmTime)
                    {
                        _aimLost = 0f;
                        Step = SlingshotTutorialStep.DashFairy;
                    }
                    break;

                case SlingshotTutorialStep.DashFairy:
                    if (input.IsDashing) { Step = SlingshotTutorialStep.Dashing; break; }
                    _aimLost = input.AimedAtFairy ? 0f : _aimLost + dt;
                    if (!input.SkipAim && _aimLost >= _settings.AimLostGrace) EnterAimFairy(input);
                    break;

                case SlingshotTutorialStep.Dashing:
                    if (input.IsDashing && !input.FairyCollected) break;
                    // Dash ortasında toplandıysa bitişi beklenir: zaman dash'in ortasında donmasın (zaten akıyor).
                    if (input.IsDashing) break;
                    if (input.FairyCollected) Enter(SlingshotTutorialStep.Hold4);
                    else Step = SlingshotTutorialStep.Wait2; // Iska: ceza yok, oyuncu düşer, ölüm sıfırlar.
                    break;

                case SlingshotTutorialStep.Hold4:
                    _freeze += dt;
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

        /// <summary>
        /// Uçuş başlar başlamaz durulmaz: erken atışta kelebek o an dash menzilinin dışında. Menzile girince ya da
        /// en yakın nokta geçilince durulur. Uçuş bayrağı hız düşünce kalktığı için bir kez görülmesi yeter.
        /// </summary>
        private void TickFlight(in SlingshotTutorialInput input)
        {
            if (input.IsOnGround) { Step = SlingshotTutorialStep.Wait2; return; }
            // Durmadan önce dash atan: sonucu Dashing değerlendirir.
            if (input.IsDashing) { Step = SlingshotTutorialStep.Dashing; return; }

            _inFlight |= input.InSlingshotFlight;
            if (!_inFlight) return;

            _closest = Mathf.Min(_closest, input.FairyDistance);
            if (input.FairyDistance <= input.DashRange || input.FairyDistance > _closest + PassedMargin)
                Enter(SlingshotTutorialStep.Freeze3);
        }

        private static bool CanStart(in SlingshotTutorialInput input) =>
            input.IsAirborne && !input.HasAnyAnchor && input.CanSlingshot && input.Node1Reachable;

        private static bool ShouldAbort(in SlingshotTutorialInput input) =>
            !input.IsAirborne || input.HasAnyAnchor || !input.CanSlingshot || !input.Node1Reachable;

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
            _inFlight = false;
            _closest = float.MaxValue;
        }

        private float RampInProgress() =>
            _settings.RampInDuration <= 0f ? 1f : Mathf.Clamp01(_rampIn / _settings.RampInDuration);

        private float FreezeScale(float duration)
        {
            float f = duration <= 0f ? 1f : Mathf.Clamp01(_freeze / duration);
            return Mathf.Lerp(1f, _settings.HoldScale, f);
        }

        private float ComputeTimeScale()
        {
            switch (Step)
            {
                case SlingshotTutorialStep.Slow1:
                    return Mathf.Lerp(1f, _settings.SlowScale, RampInProgress());
                case SlingshotTutorialStep.Hold1:
                case SlingshotTutorialStep.AimFairy:
                case SlingshotTutorialStep.DashFairy:
                    return _settings.HoldScale;
                case SlingshotTutorialStep.Freeze3:
                    return FreezeScale(_settings.Freeze3Duration);
                case SlingshotTutorialStep.Hold4:
                    return FreezeScale(_settings.Freeze4Duration);
                case SlingshotTutorialStep.Done:
                    if (RampOutFinished) return 1f;
                    return Mathf.Lerp(_rampOutFrom, 1f, Mathf.Clamp01(_rampOut / _settings.RampOutDuration));
                default:
                    return 1f;
            }
        }
    }
}
