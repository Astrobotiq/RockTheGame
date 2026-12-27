using System.Linq;
using New_Scripts.Player;
using New_Scripts.Player.Visual;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Candy.controller'ı Barda klipleriyle baştan kurar; tekrar çalıştırılabilir, asset (GUID) aynı kalır.
    /// Yeni durumlar (BA3+) buraya eklenir, controller elle düzenlenmez. Eski hali Candy-Eski.controller.
    /// </summary>
    public static class BardaControllerBuilder
    {
        public const string ControllerPath = "Assets/Sprites/Candy/Candy.controller";
        public const string BackupPath = "Assets/Sprites/Candy/Candy-Eski.controller";
        private const string StatsPath = "Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset";

        /// <summary>Koşu klibi: "kosu-2" ya da "kosu".</summary>
        private const string RunClip = "kosu-2";

        // Eşikler (b/sn). Koşu tek eşikte: basamaklı göz eğrisi karışımda ara değere düşerdi.
        private const float RunSpeed = 0.5f;
        /// <summary>Yerçekimine karşı hız bunun altındaysa düşüş pozu (ve yerdeyse iniş).</summary>
        private const float FallBelow = 0.1f;
        /// <summary>Zıplama olmadan bunun üstünde yükselme pozu.</summary>
        private const float RiseAbove = 0.5f;

        private const AnimatorConditionMode If = AnimatorConditionMode.If;
        private const AnimatorConditionMode IfNot = AnimatorConditionMode.IfNot;
        private const AnimatorConditionMode Greater = AnimatorConditionMode.Greater;
        private const AnimatorConditionMode Less = AnimatorConditionMode.Less;

        private readonly struct Condition
        {
            public readonly AnimatorConditionMode Mode;
            public readonly string Parameter;
            public readonly float Threshold;
            public Condition(AnimatorConditionMode mode, string parameter, float threshold = 0f)
            {
                Mode = mode;
                Parameter = parameter;
                Threshold = threshold;
            }
        }

        private static Condition Is(string parameter) => new Condition(If, parameter);
        private static Condition Not(string parameter) => new Condition(IfNot, parameter);
        private static Condition Above(string parameter, float value) => new Condition(Greater, parameter, value);
        private static Condition Below(string parameter, float value) => new Condition(Less, parameter, value);

        [MenuItem("Rock The Game/Barda Controller'ını Kur")]
        public static void Build()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(BackupPath) == null)
                AssetDatabase.CopyAsset(ControllerPath, BackupPath);
            var stats = AssetDatabase.LoadAssetAtPath<PlayerStatsSO>(StatsPath);

            var machine = Clear(controller);
            Parameters(controller);

            var idle = State(machine, "Idle", "durma");
            var run = State(machine, "Run", RunClip);
            var jump = State(machine, "Jump", "ziplama");
            var hop = State(machine, "Hop", "yerinde-hava");
            var chain = State(machine, "Chain", "seri-ziplama");
            var chainOther = State(machine, "ChainOther", "seri-ziplama-obur-ayak");
            var rise = State(machine, "Rise", "yukselis");
            var fall = State(machine, "Fall", "dusme");
            var land = State(machine, "Land", "inis");
            // DashPose sırasıyla (-2..2, DashAnimMath.Pose): aşağıdan yukarı. Sola gidiş sprite aynası.
            var dashes = new[] { ("DashDown", "dash-asagi"), ("DashDownForward", "dash-asagi-capraz"), ("Dash", "dash"),
                    ("DashUpForward", "dash-yukari-capraz"), ("DashUp", "dash-yukari") }
                .Select((d, i) => (state: State(machine, d.Item1, d.Item2 + "-surus"),
                    exit: State(machine, d.Item1 + "Exit", d.Item2 + "-cikis"),
                    aims: new Condition(AnimatorConditionMode.Equals, "DashPose", i - 2)))
                .ToArray();
            var swing = State(machine, "Swing", "sallanma-dongu");
            var flip = State(machine, "GravityFlip", "yercekimi-donusu");
            var climb = State(machine, "Climb", "tirmanma");
            var tired = State(machine, "WallTired", "duvarda-yorulma");
            var slide = State(machine, "WallSlide", "duvardan-kayma");
            var gather = State(machine, "SlingGather", "sapan-gerilme");
            var fly = State(machine, "SlingFlight", "sapan-ucus");
            var release = State(machine, "SlingRelease", "sapan-cikis");
            var duck = State(machine, "Duck", "comelik");
            var duckUp = State(machine, "DuckUp", "comelme-kalkis");
            var skid = State(machine, "Skid", "donus-kaymasi");
            var ledge = State(machine, "Ledge", "ucurum-kenari");
            var push = State(machine, "Push", "duvari-itme");
            var fidgets = new[]
            {
                State(machine, "IdleLook", "bekleme-bakinma"), // IdleFidget sırasıyla
                State(machine, "IdleCrown", "bekleme-tac"),
                State(machine, "IdleYawn", "bekleme-esneme"),
            };
            duckUp.speed = 1.5f;
            duck.timeParameterActive = true;
            duck.timeParameter = "DuckPhase";
            machine.defaultState = idle;

            // Kareyi dikey hız sürer; faz k/n, k. karenin ortasına denk gelsin.
            hop.timeParameterActive = true;
            hop.timeParameter = "HopPhase";
            hop.cycleOffset = 0.5f / JumpClipMath.HopFrames;

            // Kareyi SlingshotState'in sayacı sürer.
            foreach (var state in new[] { gather, fly })
            {
                state.timeParameterActive = true;
                state.timeParameter = "SlingPhase";
            }

            swing.timeParameterActive = true;
            swing.timeParameter = "SwingPhase";
            // Faz k/12, k. pozun ortasına denk gelsin: yarım kare kaydırma.
            swing.cycleOffset = 0.5f / 12f;
            // Kareyi zaman değil duvarda gidilen yol sürer: inerken geri oynar, durunca kalır.
            climb.timeParameterActive = true;
            climb.timeParameter = "ClimbPhase";
            climb.cycleOffset = 0.5f / 8f;
            var flipClip = (AnimationClip)flip.motion;
            flip.speed = flipClip.length / stats.GravityFlipVisualDuration;

            // AnyState sırası öncelik sırası. Tetikler kendine geçebilir (baştan başlar), bool koşullular geçemez.
            Any(machine, flip, false, Is("IsGravityFlipping"));
            foreach (var dash in dashes) Any(machine, dash.state, true, Is("DashTrigger"), dash.aims, Not("IsGravityFlipping"));
            // Seri zıplama (BA11): ayağı JumpChain seçer. Çömelik zıplamada (küçük kutu) gövde çömelik kalır.
            var feet = new[] { chain, chainOther };
            for (int i = 0; i < feet.Length; i++)
                Any(machine, feet[i], true, Is("JumpTrigger"), new Condition(AnimatorConditionMode.Equals, "JumpChain", i + 1),
                    Not("IsDucking"), Not("IsGravityFlipping"));
            Any(machine, hop, true, Is("JumpTrigger"), Is("IsHop"), Not("IsDucking"), Not("IsGravityFlipping"));
            Any(machine, jump, true, Is("JumpTrigger"), Not("IsHop"), Not("IsDucking"), Not("IsGravityFlipping"));
            Any(machine, swing, false, Is("IsSwinging"), Not("IsGravityFlipping"));
            Any(machine, tired, false, Is("IsWallClimbing"), Is("IsWallTired"), Not("IsGravityFlipping"));
            Any(machine, climb, false, Is("IsWallClimbing"), Not("IsWallTired"), Not("IsGravityFlipping"));
            Any(machine, slide, false, Is("IsWallSliding"), Not("IsGravityFlipping"));
            Any(machine, gather, false, Is("IsSlingGathering"), Not("IsGravityFlipping"));
            Any(machine, fly, false, Is("IsSlinging"), Not("IsGravityFlipping"));
            Any(machine, release, true, Is("SlingReleaseTrigger"), Not("IsDucking"), Not("IsGravityFlipping"));
            Any(machine, duck, false, Is("IsDucking"), Not("IsDashing"), Not("IsSwinging"), Not("IsWallClimbing"),
                Not("IsWallSliding"), Not("IsSlingGathering"), Not("IsSlinging"), Not("IsGravityFlipping"));
            Any(machine, skid, false, Is("IsSkidding"), Not("IsDucking"), Not("IsDashing"), Not("IsSwinging"), Not("IsGravityFlipping"));
            Any(machine, push, false, Is("IsPushing"), Not("IsSkidding"), Not("IsDucking"), Not("IsDashing"), Not("IsSwinging"),
                Not("IsWallClimbing"), Not("IsWallSliding"), Not("IsSlingGathering"), Not("IsSlinging"), Not("IsGravityFlipping"));

            var onGround = new[] { Is("IsGrounded"), Below("VerticalVelocity", FallBelow) };
            var falling = new[] { Not("IsGrounded"), Below("VerticalVelocity", FallBelow) };
            var rising = new[] { Not("IsGrounded"), Above("VerticalVelocity", RiseAbove) };
            var moving = Above("Speed", RunSpeed);
            var still = Below("Speed", RunSpeed);

            foreach (var from in new[] { idle, run })
            {
                To(from, fall, falling);
                To(from, rise, rising);
            }
            To(idle, run, moving);
            To(run, idle, still);
            // Uçurum kenarı durmanın bir biçimi: durmadan girilir, iniş klibi de bitince buraya geçer.
            To(idle, ledge, Is("IsOnLedge"));
            // Bekleme hareketi: seçen ve bitiren IdleFidgetTimer (klip bitince ya da girdide parametre 0 olur).
            for (int i = 0; i < fidgets.Length; i++)
                To(idle, fidgets[i], new Condition(AnimatorConditionMode.Equals, "IdleFidget", i + 1));

            // Yerinde zıplama havada kendi karelerinde kalır; yatay hız oluşunca (IsHop düşer) normal poza.
            var hopEnded = Not("IsHop");
            To(hop, fall, falling.Prepend(hopEnded).ToArray());
            To(hop, rise, rising.Prepend(hopEnded).ToArray());

            foreach (var from in new[] { jump, hop, chain, chainOther, rise, fall })
            {
                To(from, run, onGround.Append(moving).ToArray());
                To(from, land, onGround.Append(still).ToArray());
            }
            To(jump, fall, falling);
            // Seri klibi düşmeye başlayınca hemen, yükselirken bitince bırakır.
            foreach (var from in feet)
            {
                To(from, fall, falling);
                Then(from, rise, rising);
            }
            To(rise, fall, falling);
            To(fall, rise, rising);

            // İniş girdiyi bekletmez: koşu, düşme ve (AnyState) zıplama, dash, kanca anında keser.
            To(land, fall, falling);
            To(land, rise, rising);
            To(land, run, moving);
            Then(land, ledge, Is("IsOnLedge"));
            Then(land, idle);

            foreach (var dash in dashes)
            {
                To(dash.state, dash.exit, Not("IsDashing"));
                // Hit-stop'ta çevrilen stick, köşe ya da zemin dash'in yönünü sürerken değiştirebilir.
                foreach (var other in dashes)
                    if (other.state != dash.state) To(dash.state, other.state, Is("IsDashing"), other.aims);
            }

            // Sallanma, taklanın ve dash çıkışının sonu: bulunduğu yere göre.
            Route(swing, new[] { Not("IsSwinging") }, idle, run, rise, fall, falling, rising, moving);
            Route(flip, new[] { Not("IsGravityFlipping"), Not("IsDashing") }, idle, run, rise, fall, falling, rising, moving);
            foreach (var dash in dashes) To(flip, dash.state, Not("IsGravityFlipping"), Is("IsDashing"), dash.aims);
            // Çıkış karesi tam oynar (exit time 1), sonra sırayla: düşme, yükselme, koşu, durma.
            foreach (var dash in dashes)
            {
                Then(dash.exit, fall, falling);
                Then(dash.exit, rise, rising);
                Then(dash.exit, run, moving);
                Then(dash.exit, idle);
            }

            // Duvardan ayrılış; duvar durumları arasındaki geçişler AnyState'ten.
            Route(climb, new[] { Not("IsWallClimbing") }, idle, run, rise, fall, falling, rising, moving);
            Route(tired, new[] { Not("IsWallClimbing") }, idle, run, rise, fall, falling, rising, moving);
            To(slide, land, onGround.Append(still).Prepend(Not("IsWallSliding")).ToArray());
            Route(slide, new[] { Not("IsWallSliding") }, idle, run, rise, fall, falling, rising, moving);

            // Sapan: vazgeçince ve çarpınca (çıkış tetiği yok) bulunduğu yere göre.
            Route(gather, new[] { Not("IsSlingGathering"), Not("IsSlinging") }, idle, run, rise, fall, falling, rising, moving);
            To(fly, land, onGround.Append(still).Prepend(Not("IsSlinging")).ToArray());
            Route(fly, new[] { Not("IsSlinging") }, idle, run, rise, fall, falling, rising, moving);
            // Kısa çıkış: iniş anında keser, havada klip bitince yükselme ya da düşme.
            To(release, land, onGround.Append(still).ToArray());
            To(release, run, onGround.Append(moving).ToArray());
            Then(release, fall, falling);
            Then(release, rise, rising);
            Then(release, idle);

            // Kalkış yalnız yerde dururken; koşu, düşme ve (AnyState) zıplama, dash, kanca anında keser.
            var standing = Not("IsDucking");
            To(duck, fall, falling.Prepend(standing).ToArray());
            To(duck, rise, rising.Prepend(standing).ToArray());
            To(duck, run, standing, moving);
            To(duck, duckUp, standing, Is("IsGrounded"));
            To(duck, idle, standing);
            To(duckUp, fall, falling);
            To(duckUp, rise, rising);
            To(duckUp, run, moving);
            Then(duckUp, idle);
            Route(skid, new[] { Not("IsSkidding") }, idle, run, rise, fall, falling, rising, moving);
            Route(ledge, new[] { Not("IsOnLedge") }, idle, run, rise, fall, falling, rising, moving);
            Route(push, new[] { Not("IsPushing") }, idle, run, rise, fall, falling, rising, moving);
            for (int i = 0; i < fidgets.Length; i++)
            {
                var done = new Condition(AnimatorConditionMode.NotEqual, "IdleFidget", i + 1);
                Route(fidgets[i], new[] { done }, idle, run, rise, fall, falling, rising, moving);
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller); // SaveAssets kullanıcının başka değişikliklerini de yazardı
            Debug.Log($"[BardaControllerBuilder] {ControllerPath} kuruldu.");
        }

        private static AnimatorStateMachine Clear(AnimatorController controller)
        {
            var machine = controller.layers[0].stateMachine;
            foreach (var t in machine.anyStateTransitions) machine.RemoveAnyStateTransition(t);
            foreach (var s in machine.states) machine.RemoveState(s.state);
            foreach (var tree in AssetDatabase.LoadAllAssetsAtPath(ControllerPath).OfType<BlendTree>())
                Object.DestroyImmediate(tree, true);
            return machine;
        }

        private static void Parameters(AnimatorController controller)
        {
            while (controller.parameters.Length > 0) controller.RemoveParameter(0);
            foreach (var name in new[] { "Speed", "VerticalVelocity", "HopPhase", "SwingPhase", "ClimbPhase", "SlingPhase", "DuckPhase" })
                controller.AddParameter(name, AnimatorControllerParameterType.Float);
            foreach (var name in new[] { "IsGrounded", "IsHop", "IsSwinging", "IsDashing", "IsWallClimbing", "IsWallSliding", "IsWallTired", "IsGravityFlipping", "IsSlingGathering", "IsSlinging", "IsDucking", "IsSkidding", "IsOnLedge", "IsPushing" })
                controller.AddParameter(name, AnimatorControllerParameterType.Bool);
            controller.AddParameter("IdleFidget", AnimatorControllerParameterType.Int);
            controller.AddParameter("JumpChain", AnimatorControllerParameterType.Int);
            controller.AddParameter("DashPose", AnimatorControllerParameterType.Int);
            foreach (var name in new[] { "DashTrigger", "JumpTrigger", "SlingReleaseTrigger" })
                controller.AddParameter(name, AnimatorControllerParameterType.Trigger);
        }

        private static AnimatorState State(AnimatorStateMachine machine, string name, string clip)
        {
            var state = machine.AddState(name);
            state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(BardaClipBuilder.ClipPath(clip));
            if (state.motion == null) throw new System.InvalidOperationException($"Klip yok: {clip}");
            state.writeDefaultValues = true;
            return state;
        }

        // Bütün geçişler 0 süreli: göz eğrisi basamaklı.
        private static void Setup(AnimatorStateTransition t, Condition[] conditions)
        {
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            t.duration = 0f;
            foreach (var c in conditions) t.AddCondition(c.Mode, c.Threshold, c.Parameter);
        }

        private static void Any(AnimatorStateMachine machine, AnimatorState to, bool toSelf, params Condition[] conditions)
        {
            var t = machine.AddAnyStateTransition(to);
            Setup(t, conditions);
            t.canTransitionToSelf = toSelf;
        }

        private static void To(AnimatorState from, AnimatorState to, params Condition[] conditions) =>
            Setup(from.AddTransition(to), conditions);

        // Klip bitince (exit time 1), koşullar da sağlanıyorsa.
        private static void Then(AnimatorState from, AnimatorState to, params Condition[] conditions)
        {
            var t = from.AddTransition(to);
            Setup(t, conditions);
            t.hasExitTime = true;
            t.exitTime = 1f;
        }

        private static void Route(AnimatorState from, Condition[] done, AnimatorState idle, AnimatorState run,
            AnimatorState rise, AnimatorState fall, Condition[] falling, Condition[] rising, Condition moving)
        {
            To(from, fall, done.Concat(falling).ToArray());
            To(from, rise, done.Concat(rising).ToArray());
            To(from, run, done.Append(moving).ToArray());
            To(from, idle, done);
        }
    }
}
