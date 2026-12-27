using UnityEngine;

namespace New_Scripts.Player.States
{
    /// <summary>
    /// İki kol aynı node'a takılınca sapan (bozulmamali-davranislar.md L1–L7, kanca v3; SlingMath).
    /// Önce geri çekilme (gerilme); fırlatış yönü gerilme bittiği adımda oyuncunun konumundan node'un merkezinedir, stick değiştirmez (L6).
    /// Sonra "büyük dash": kollar bırakır, hit-stop, yerçekimsiz, sabit hız ve sabit süre
    /// (L7); bitince SlingEndSpeed ile havaya geçilir. Bir yüzeye çarparsa fırlatış o an biter. Zıplama tuşu bir şey yapmaz (L5).
    /// </summary>
    public class SlingshotState : IPlayerState
    {
        private enum SlingshotPhase { Anticipation, Launch }

        private readonly PlayerController context;
        private readonly PlayerStatsSO stats;

        private Vector2 midpoint;
        private Vector2 entryToNode;
        private Vector2 launchDirection;
        private Vector2 launchNodeVelocity;
        private bool launchStepTaken;

        private SlingshotPhase currentPhase;
        private float stateTimer;
        private readonly RaycastHit2D[] landingHits = new RaycastHit2D[4];

        /// <summary>Gerilme bitti, sapan fırlatışı sürüyor.</summary>
        public bool IsLaunching => currentPhase == SlingshotPhase.Launch;

        /// <summary>Fırlatış yönü (gerilme bitince belirlenir; öncesinde girişten node'a).</summary>
        public Vector2 LaunchDirection => IsLaunching ? launchDirection : entryToNode;

        /// <summary>Süren fazın (gerilme ya da fırlatış) ilerlemesi 0..1; görünüm buradan sürülür, hit-stop'ta durur.</summary>
        public float PhaseProgress => Mathf.Clamp01(stateTimer /
            Mathf.Max(1e-4f, IsLaunching ? stats.SlingDashDuration : stats.SlingshotAnticipationDuration));

        /// <summary>Fırlatış süresini doldurup bitti (çarpmadı, vazgeçilmedi).</summary>
        public bool Completed { get; private set; }

        public SlingshotState(PlayerController context)
        {
            this.context = context;
            this.stats = context.Stats;
        }

        public void EnterState()
        {
            if (!context.LeftAnchor.HasValue || !context.RightAnchor.HasValue)
            {
                context.TransitionToState(new NormalState(context, context.Velocity, AirEntry.Fall()));
                return;
            }

            context.UseSlingshot();

            midpoint = (context.LeftAnchor.Value + context.RightAnchor.Value) / 2f;
            entryToNode = (midpoint - context.PlayerRigidbody.position).normalized;

            currentPhase = SlingshotPhase.Anticipation;
            stateTimer = 0f;

            if (context.Audio != null)
            {
                context.Audio.PlaySlingshotAnticipation();
            }
        }

        public void UpdateState()
        {
            HandleArmRouting();
            CheckInputTransitions();
        }

        public void FixedUpdateState()
        {
            if (currentPhase == SlingshotPhase.Anticipation)
            {
                stateTimer += Time.fixedDeltaTime;
                if (context.LeftAnchor.HasValue && context.RightAnchor.HasValue)
                    midpoint = (context.LeftAnchor.Value + context.RightAnchor.Value) / 2f;
                // Gerilmede her adım yazılır (hareketli node); fırlatışta StartLaunch sabitler.
                ReportSlingTarget(SlingMath.Direction(midpoint - context.PlayerRigidbody.position));
                ApplyAnticipationPhysics();
            }
            else
            {
                ApplyLaunchPhysics();
            }
        }

        public void ExitState()
        {
            context.SlingCameraTarget = null;
            context.SlingCameraDirection = null;
        }

        /// <summary>Kamera için varış ve yön; harekete etkisi yok. Yoldaki zemine oyuncu kutusuyla bakılır.</summary>
        private void ReportSlingTarget(Vector2 direction)
        {
            var box = context.PlayerCollider;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(context.GroundLayerMask);
            float distance = SlingMath.Distance(stats.SlingDashSpeed, stats.SlingDashDuration);

            // Kutu biraz küçültülür: üstünde durulan zemin ya da yaslanılan duvar 0 uzaklıkta çarpmış sayılmasın.
            int count = Physics2D.BoxCast(box.bounds.center, (Vector2)box.bounds.size - Vector2.one * 0.1f, 0f, direction,
                filter, landingHits, distance);
            float hitDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (landingHits[i].collider != box) hitDistance = Mathf.Min(hitDistance, landingHits[i].distance);
            }

            context.SlingCameraTarget = SlingMath.LandingPoint(context.PlayerRigidbody.position, direction,
                stats.SlingDashSpeed, stats.SlingDashDuration, hitDistance);
            context.SlingCameraDirection = direction;
        }

        private void HandleArmRouting()
        {
            Vector2 facingDirection = IsLaunching ? launchDirection : (midpoint - context.PlayerRigidbody.position).normalized;
            context.LeftArm.UpdateArmRotation(facingDirection);
            context.RightArm.UpdateArmRotation(facingDirection);
        }

        private void CheckInputTransitions()
        {
            // Yalnızca gerilmede: iki tetiği bırakmak vazgeçmektir (hak yine harcanır, L1). Fırlatış tetikten bağımsız (L7).
            if (!IsLaunching && !context.Input.IsLeftTriggerHeld && !context.Input.IsRightTriggerHeld)
            {
                ExitEarly();
            }
        }

        private void ApplyAnticipationPhysics()
        {
            context.Velocity = -entryToNode * stats.SlingshotAnticipationSpeed + CarryVelocity();

            if (stateTimer >= stats.SlingshotAnticipationDuration)
                StartLaunch();
        }

        /// <summary>L6: yön gerilme bittiği adımda oyuncudan node'un merkezine (geri çekilme aynı çizgide olduğu için girişteki
        /// çizgiyle aynı; hareketli node'da node'un o anki merkezine). Kollar node'u bırakır, node'un hızı çıkışta taşınır (M5).</summary>
        private void StartLaunch()
        {
            launchDirection = SlingMath.Direction(midpoint - context.PlayerRigidbody.position);
            launchNodeVelocity = (context.AnchorReleaseVelocity(ActiveArm.Left) + context.AnchorReleaseVelocity(ActiveArm.Right))
                                 * (0.5f * stats.MovingNodeLaunchMultiplier);
            context.LeftAnchor = null;
            context.RightAnchor = null;
            ReportSlingTarget(launchDirection);

            currentPhase = SlingshotPhase.Launch;
            stateTimer = 0f;
            launchStepTaken = false;

            context.NotifySlingshotLaunch();
            if (context.VFX != null) context.VFX.PlaySlingshotLaunch(launchDirection);
            if (context.Audio != null)
            {
                context.Audio.PlaySlingshotLaunch();
            }

            // Hit-stop sırasında FixedUpdate atlanır; fırlatış süresi donmadan sonra sayılır (dash gibi).
            context.Velocity = launchDirection * stats.SlingDashSpeed;
            context.NotifyImpact(launchDirection);
        }

        private void ApplyLaunchPhysics()
        {
            // L7: önceki adım yüzeye çarptıysa (gerçekleşen hız yarının altında) fırlatış biter.
            if (launchStepTaken && SlingMath.IsBlocked(launchDirection, stats.SlingDashSpeed, context.Velocity))
            {
                if (context.VFX != null) context.VFX.PlaySlingshotSlam(launchDirection);
                ExitLaunch(context.Velocity);
                return;
            }

            if (stateTimer >= stats.SlingDashDuration - 1e-4f)
            {
                Completed = true;
                ExitLaunch(SlingMath.EndVelocity(launchDirection, stats.SlingEndSpeed, stats.EndDashUpMult, context.GravitySign));
                return;
            }

            context.Velocity = launchDirection * stats.SlingDashSpeed;
            stateTimer += Time.fixedDeltaTime;
            launchStepTaken = true;
        }

        /// <summary>Hareketli node: iki anchor'ın ortalama kayması hız olarak (Move çarpışmayla uygular).</summary>
        private Vector2 CarryVelocity() =>
            (context.AnchorDelta(ActiveArm.Left) + context.AnchorDelta(ActiveArm.Right)) * 0.5f / Time.fixedDeltaTime;

        /// <summary>Gerilmede vazgeçme: node'a göre hız + taşınan node hızı, sapan uçuşu değil.</summary>
        private void ExitEarly()
        {
            Vector2 relativeVelocity = context.Velocity - CarryVelocity();
            Vector2 nodeVelocity = (context.AnchorReleaseVelocity(ActiveArm.Left) + context.AnchorReleaseVelocity(ActiveArm.Right))
                                   * (0.5f * stats.MovingNodeLaunchMultiplier);
            context.LeftAnchor = null;
            context.RightAnchor = null;
            context.TransitionToState(new NormalState(context, relativeVelocity,
                AirEntry.SlingshotLaunch(stats.SlingshotGrappleLockout, nodeVelocity, stats.MovingNodeCarryDecayTime)));
        }

        private void ExitLaunch(Vector2 velocity)
        {
            var flight = new NormalState(context, velocity,
                AirEntry.SlingshotLaunch(stats.SlingshotGrappleLockout, launchNodeVelocity, stats.MovingNodeCarryDecayTime));
            flight.IsSlingshotFlight = true;
            context.TransitionToState(flight);
        }
    }
}
