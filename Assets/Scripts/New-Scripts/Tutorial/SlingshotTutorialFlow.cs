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
        /// <summary>İkinci sapan ve uçuşu; zaman akar, dash kelebeğe yardım eder.</summary>
        Sling2,
        /// <summary>Oyuncu ikinci uçuştan dash'te; bitince <see cref="Wait2"/>.</summary>
        Dashing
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
        /// <summary>Oyuncu N1'e tek kolla tutunuyor (<c>SwingingState</c>).</summary>
        public bool AnchoredToNode;
        /// <summary><c>CurrentState is SlingshotState</c>.</summary>
        public bool InSlingshot;
        public bool IsDashing;
        /// <summary>Yerçekimine karşı hız: yükselirken &gt; 0.</summary>
        public float VelocityAlongGravity;
        public float UnscaledDt;
        /// <summary><c>PauseManager.BlocksGameplay</c>.</summary>
        public bool Paused;
    }

    /// <summary>
    /// Oda 10 sapan tutorial'ının saf mantığı (<see cref="DashJarTutorialFlow"/> sözleşmesi): girdilerden adımı ve hedef
    /// <c>timeScale</c>'i üretir, Unity'ye dokunmaz. Zaman yalnız N1'de, ilk sapan için durur; sütundan sonrası serbest, onu
    /// hayalet ekranı gösterir. Beklenmeyen durumda zamanı hemen 1'e bırakır.
    /// </summary>
    public sealed class SlingshotTutorialFlow
    {
        private readonly SlingshotTutorialSettingsSO _settings;

        private float _rampIn;
        private bool _reachedColumn;

        public SlingshotTutorialFlow(SlingshotTutorialSettingsSO settings)
        {
            _settings = settings;
        }

        public SlingshotTutorialStep Step { get; private set; } = SlingshotTutorialStep.Wait1;

        public float TargetTimeScale { get; private set; } = 1f;

        public bool IsControllingTime =>
            Step == SlingshotTutorialStep.Slow1 || Step == SlingshotTutorialStep.Hold1;

        /// <summary>Ölümde: sütuna ulaşıldıysa Wait2'den, değilse Wait1'den başlar. Zaman hemen 1.</summary>
        public void Reset()
        {
            _rampIn = 0f;
            TargetTimeScale = 1f;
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
                    if (input.IsOnGround) Step = SlingshotTutorialStep.Wait2;
                    else if (input.IsDashing) Step = SlingshotTutorialStep.Dashing;
                    break;

                case SlingshotTutorialStep.Dashing:
                    if (!input.IsDashing) Step = SlingshotTutorialStep.Wait2;
                    break;
            }

            TargetTimeScale = ComputeTimeScale();
        }

        private static bool CanStart(in SlingshotTutorialInput input) =>
            input.IsAirborne && !input.HasAnyAnchor && input.CanSlingshot && input.Node1Reachable;

        private static bool ShouldAbort(in SlingshotTutorialInput input) =>
            !input.IsAirborne || input.HasAnyAnchor || !input.CanSlingshot || !input.Node1Reachable;

        private void Enter(SlingshotTutorialStep step)
        {
            _rampIn = 0f;
            Step = step;
        }

        private float RampInProgress() =>
            _settings.RampInDuration <= 0f ? 1f : Mathf.Clamp01(_rampIn / _settings.RampInDuration);

        private float ComputeTimeScale()
        {
            switch (Step)
            {
                case SlingshotTutorialStep.Slow1:
                    return Mathf.Lerp(1f, _settings.SlowScale, RampInProgress());
                case SlingshotTutorialStep.Hold1:
                    return _settings.HoldScale;
                default:
                    return 1f;
            }
        }
    }
}
