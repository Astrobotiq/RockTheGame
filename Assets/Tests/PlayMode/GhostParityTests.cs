using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using New_Scripts.Gravity;
using New_Scripts.GhostScreens;
using New_Scripts.Multiplayer;
using New_Scripts.Multiplayer.Ghost;
using New_Scripts.Multiplayer.Messages;
using New_Scripts.Multiplayer.Session;
using New_Scripts.Multiplayer.Transport;
using New_Scripts.Player.States;
using New_Scripts.Player.Visual;
using New_Scripts.SelfRace;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// BA9: oyuncu sahte girdiyle oynar; hayaletler oyunun kendi yollarından beslenir (rakip: LocalPlayerBroadcaster →
    /// mesaj → GhostInterpolator; kendi kaydı: PlayerFrameReader → GhostRecorder; ekran: RollingGhostRecorder →
    /// GhostScreen). Her hayalet oyuncuyla aynı Animator durumlarını, aynı sırayla ve aynı yöne bakarak göstermeli.
    /// </summary>
    public class GhostParityTests : PlayerRuleTestBase
    {
        /// <summary>Hayaletin birkaç karelik gecikmesi ve örnekleme aralığı kadar oynama payı (sn).</summary>
        private const float Window = 0.09f;
        /// <summary>Senaryo öncesi bekleme: oyuncunun doğuş inişi ve hayaletin ilk pozu karşılaştırma dışı.</summary>
        private const float Warmup = 0.5f;
        /// <summary>Bundan uzun süren farklı durum hatadır (sn).</summary>
        private const float Tolerance = 0.1f;

        private static readonly string[] States =
        {
            "Idle", "Run", "Jump", "Hop", "Chain", "ChainOther", "Rise", "Fall", "Land", "Dash", "DashExit", "Swing",
            "DashUp", "DashUpExit", "DashUpForward", "DashUpForwardExit", "DashDown", "DashDownExit", "DashDownForward",
            "DashDownForwardExit",
            "GravityFlip", "Climb", "WallTired", "WallSlide", "SlingGather", "SlingFlight", "SlingRelease", "Duck",
            "DuckUp", "Skid", "Ledge", "Push", "IdleLook", "IdleCrown", "IdleYawn"
        };

        private struct Sample
        {
            public float Time;
            public string State;
            public string Strip;
            public bool FlipX;
            public float Angle;
            public bool Visible;
        }

        private Animator PlayerAnimator => Player.GetComponentInChildren<PlayerAnimationController>().GetComponent<Animator>();

        private static Sample Read(Animator animator, float time, bool visible)
        {
            var body = animator.GetComponent<SpriteRenderer>();
            var info = animator.GetCurrentAnimatorStateInfo(0);
            string state = "?";
            foreach (var n in States)
                if (info.IsName(n)) { state = n; break; }
            string sprite = body.sprite != null ? body.sprite.name : "";
            int cut = sprite.LastIndexOf('_');
            var visual = body.transform.parent.parent;
            return new Sample
            {
                Time = time,
                State = state,
                Strip = cut > 0 ? sprite.Substring(0, cut) : sprite,
                FlipX = body.flipX,
                Angle = visual.localEulerAngles.z,
                Visible = visible
            };
        }

        // Mesaj ve kayıt stick ya da dayanıklılık taşımaz: hayalette itme, bekleme ve yorulma yok (bilerek).
        private static string Expected(string playerState) => playerState switch
        {
            "Push" => "Idle",
            "IdleLook" => "Idle",
            "IdleCrown" => "Idle",
            "IdleYawn" => "Idle",
            "WallTired" => "Climb",
            _ => playerState
        };

        private static readonly string[] Scenarios =
        {
            "idle", "run-skid", "running-jump", "hop-chain", "walk-off", "dash", "dash-up", "dash-down", "swing", "sling", "sling-ground", "wall",
            "duck",
            "ledge", "gravity"
        };

        // İlk beliriş, ışınlanma ve yakında yeniden doğuş: duran rakipte iniş ya da düşme klibi oynamaz.
        [UnityTest]
        public IEnumerator GhostAppearingOnTheGroundDoesNotPlayALanding()
        {
            var owned = new List<GameObject>();
            try
            {
                var ghost = CreateGhost(GhostRole.Rival, owned);
                var animator = ghost.GetComponentInChildren<Animator>();
                yield return new WaitForSeconds(0.2f); // poz gelmeden boş parametrelerle bekler
                var pose = new GhostPose { Position = Origin, FacingRight = true, IsGrounded = true, BodyScale = Vector2.one };
                foreach (var step in new[] { "ilk", "ışınlanma", "yeniden doğuş" })
                {
                    if (step == "ışınlanma") pose.Position += new Vector2(20f, 0f);
                    if (step == "yeniden doğuş")
                    {
                        pose.IsHidden = true;
                        pose.IsGrounded = false;
                        pose.VerticalVelocity = -10f;
                        for (int i = 0; i < 5; i++)
                        {
                            ghost.Apply(pose);
                            yield return null;
                        }
                        pose.IsHidden = false;
                        pose.IsGrounded = true;
                        pose.VerticalVelocity = 0f;
                    }
                    var seen = new List<string>();
                    for (int i = 0; i < 20; i++)
                    {
                        ghost.Apply(pose);
                        ghost.SetVisible(true);
                        yield return new WaitForEndOfFrame();
                        seen.Add(Read(animator, i, true).State);
                        yield return null;
                    }
                    CollectionAssert.AreEqual(Enumerable.Repeat("Idle", seen.Count), seen,
                        step + ": " + string.Join(" ", seen));
                }
            }
            finally
            {
                foreach (var go in owned) Object.Destroy(go);
            }
        }

        [UnityTest]
        public IEnumerator GhostsShowWhatThePlayerShows([ValueSource(nameof(Scenarios))] string scenario)
        {
            int frameRate = Application.targetFrameRate, vsync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            var player = new List<Sample>();
            var rival = new List<Sample>();
            var self = new List<Sample>();
            var screenSamples = new List<Sample>();
            var owned = new List<GameObject>();
            LocalPlayerBroadcaster broadcaster = null;
            try
            {
                yield return Prepare(scenario);

                // Rakip: gerçek gönderim aralığı, mesaj biçimi ve ara değer.
                var (host, client) = InMemoryTransport.CreatePair();
                var interpolator = new GhostInterpolator();
                client.MessageReceived += data =>
                {
                    if (RaceMessageCodec.TryDecode(data, out IRaceMessage message) && message is SnapshotMessage snapshot)
                        interpolator.Add(snapshot, UnityEngine.Time.realtimeSinceStartupAsDouble);
                };
                host.Host();
                client.Join("");
                host.Poll();
                client.Poll();
                broadcaster = LocalPlayerBroadcaster.Create(Player, new RaceSession(RaceMode.Race), host);
                var rivalGhost = CreateGhost(GhostRole.Rival, owned);

                // Kendi kaydı ve ekran kaydı.
                var reader = new PlayerFrameReader();
                var run = new SelfRaceRun();
                run.Begin(reader.Read(Player, 1));
                var rolling = new RollingGhostRecorder(20f, 60f);
                rolling.Tick(0f, reader.Read(Player, 1));

                bool done = false;
                Player.StartCoroutine(Run(Play(scenario), () => done = true));
                float start = UnityEngine.Time.time;
                while (!done && UnityEngine.Time.time - start < 15f)
                {
                    client.Poll();
                    if (interpolator.TrySample(UnityEngine.Time.realtimeSinceStartupAsDouble, out GhostPose pose))
                    {
                        rivalGhost.Apply(pose);
                        rivalGhost.SetVisible(true);
                    }
                    yield return new WaitForEndOfFrame();
                    float now = UnityEngine.Time.time - start;
                    var frame = reader.Read(Player, 1);
                    run.Advance(UnityEngine.Time.deltaTime, frame);
                    rolling.Tick(UnityEngine.Time.deltaTime, frame);
                    player.Add(Read(PlayerAnimator, now, true));
                    rival.Add(Read(rivalGhost.GetComponentInChildren<Animator>(), now, true));
                    yield return null;
                }
                Assert.IsTrue(done, "senaryo bitmedi: " + Sequence(player));
                Object.Destroy(broadcaster.gameObject);
                broadcaster = null;
                Object.Destroy(rivalGhost.gameObject);
                Input.Clear();

                GhostRecording recording = run.Finish(reader.Read(Player, 1));
                // Kayıt dosyaya yazılıp okunan biçimden geçer.
                recording = GhostRecordingCodec.Decode(GhostRecordingCodec.Encode(recording));
                yield return ReplaySelf(recording, self, owned);
                yield return ReplayScreen(rolling.Snapshot(), screenSamples, owned);

                var report = new StringBuilder();
                report.AppendLine($"== {scenario}");
                report.AppendLine("oyuncu : " + Sequence(player));
                var failures = new List<string>();
                // Rakip GhostTiming.InterpolationDelaySeconds + yarım gönderim aralığı geriden çizer.
                Compare("rakip", player, rival, GhostTiming.InterpolationDelaySeconds + 0.03f, report, failures);
                Compare("kayıt", player, self, 0f, report, failures);
                // Ekran hayaletinde zemin sorgusu yok (BA6): uçurum kenarında boşta durur.
                Compare("ekran", player.Select(p => { if (p.State == "Ledge") { p.State = "Idle"; p.Strip = "barda-durma"; } return p; })
                    .ToList(), screenSamples, 0f, report, failures);
                string folder = Path.Combine(Application.dataPath, "../Temp/ghost-parity");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, scenario + ".txt"), report.ToString());
                Debug.Log(report.ToString());
                Assert.IsEmpty(failures, report.ToString());
            }
            finally
            {
                if (broadcaster != null) Object.Destroy(broadcaster.gameObject);
                foreach (var go in owned)
                    if (go != null) Object.Destroy(go);
                Application.targetFrameRate = frameRate;
                QualitySettings.vSyncCount = vsync;
            }
        }

        private GhostView CreateGhost(GhostRole role, List<GameObject> owned)
        {
            var animation = Player.GetComponentInChildren<PlayerAnimationController>(true);
            var ghost = GhostView.CreateFrom(animation.GetComponent<SpriteRenderer>(), animation.GetComponent<Animator>(),
                GhostEyeSourceFactory.From(Player), GhostEyeSourceFactory.ArmsFrom(Player),
                GhostEyeSourceFactory.DashFrom(Player), role, "[Parity Ghost]", Player.Stats.GravityFlipVisualDuration,
                jumpSpeed: Player.Stats.JumpSpeed, gravity: Player.Stats.CoreGravity, stats: Player.Stats);
            owned.Add(ghost.gameObject);
            return ghost;
        }

        private IEnumerator ReplaySelf(GhostRecording recording, List<Sample> samples, List<GameObject> owned)
        {
            var ghost = CreateGhost(GhostRole.Recording, owned);
            var animator = ghost.GetComponentInChildren<Animator>();
            // Sabit kare süresi: tek bir Editor takılması kısa bir pozu (sapan gerilmesi ~0,07 sn) atlatmasın.
            float capture = UnityEngine.Time.captureDeltaTime;
            UnityEngine.Time.captureDeltaTime = 1f / 60f;
            try
            {
                float start = UnityEngine.Time.time;
                float time = 0f;
                while (time < recording.Duration)
                {
                    Assert.IsTrue(GhostRecordingSampler.TrySample(recording, time, out GhostPose pose));
                    ghost.Apply(pose);
                    ghost.SetVisible(true);
                    yield return new WaitForEndOfFrame();
                    samples.Add(Read(animator, time, true));
                    yield return null;
                    time = UnityEngine.Time.time - start;
                }
            }
            finally
            {
                UnityEngine.Time.captureDeltaTime = capture;
            }
            Object.Destroy(ghost.gameObject);
        }

        private IEnumerator ReplayScreen(GhostRecording recording, List<Sample> samples, List<GameObject> owned)
        {
            var demo = ScriptableObject.CreateInstance<GhostDemoSO>();
            // Ekran kaydı oda yerelindedir; ekran nesnesi orijinde durduğu için dünya koordinatı aynen kalır.
            demo.SetRecording(recording);
            var go = new GameObject("GhostScreen_Parity");
            owned.Add(go);
            var screen = go.AddComponent<GhostScreen>();
            screen.Configure(demo, new[] { new Rect(4900f, 4900f, 300f, 200f) }, new Transform[0]);
            float previous = -1f;
            while (true)
            {
                yield return new WaitForEndOfFrame();
                if (screen.Elapsed < previous || screen.Elapsed >= demo.Length) break;
                previous = screen.Elapsed;
                if (screen.Ghost != null)
                    samples.Add(Read(screen.Ghost.GetComponentInChildren<Animator>(), screen.Elapsed, true));
                yield return null;
            }
            Object.Destroy(go);
            Object.Destroy(demo);
        }

        private static IEnumerator Run(IEnumerator body, Action done)
        {
            yield return body;
            done();
        }

        // ---- Karşılaştırma ----

        private static string Sequence(List<Sample> samples)
        {
            var text = new StringBuilder();
            int first = 0;
            for (int i = 1; i <= samples.Count; i++)
            {
                if (i < samples.Count && samples[i].State == samples[first].State) continue;
                float end = i < samples.Count ? samples[i].Time : samples[i - 1].Time;
                text.Append($"{samples[first].State}({end - samples[first].Time:0.00}) ");
                first = i;
            }
            return text.ToString();
        }

        /// <summary>Hayaletin her karesi, gecikmesi kadar geride kalan oyuncunun yakın karelerinden biriyle eşleşmeli;
        /// oyuncunun belirgin süren her durumu hayalette de görünmeli.</summary>
        private static void Compare(string who, List<Sample> player, List<Sample> ghost, float delay, StringBuilder report,
            List<string> failures)
        {
            report.AppendLine($"{who,-7}: " + Sequence(ghost));
            if (ghost.Count == 0)
            {
                failures.Add($"{who}: örnek yok");
                return;
            }
            float end = player[player.Count - 1].Time;
            Check(who, "durum", player, ghost, delay, end, report, failures,
                (p, g) => Expected(p.State) == g.State);
            Check(who, "şerit", player, ghost, delay, end, report, failures,
                (p, g) => Expected(p.State) != p.State || p.Strip == g.Strip);
            Check(who, "yön", player, ghost, delay, end, report, failures,
                (p, g) => p.State == "Push" || p.FlipX == g.FlipX);
            Check(who, "takla", player, ghost, delay, end, report, failures,
                (p, g) => Mathf.Abs(Mathf.DeltaAngle(p.Angle, g.Angle)) < 60f);

            // Atlanan durum: oyuncuda belirgin süren durum hayalette hiç görünmüyor.
            for (int i = 0; i < player.Count;)
            {
                int j = i;
                while (j < player.Count && player[j].State == player[i].State) j++;
                float from = Mathf.Max(player[i].Time, Warmup), to = player[j - 1].Time;
                string want = Expected(player[i].State);
                if (to - from >= Tolerance && to + delay < end
                    && !ghost.Any(g => g.State == want && g.Time >= from + delay - Window && g.Time <= to + delay + Window))
                    failures.Add($"{who}: {want} hiç görünmedi (oyuncuda {from:0.00}–{to:0.00})");
                i = j;
            }
        }

        private static void Check(string who, string what, List<Sample> player, List<Sample> ghost, float delay, float end,
            StringBuilder report, List<string> failures, Func<Sample, Sample, bool> same)
        {
            float badSince = -1f;
            Sample firstBad = default;
            string expected = "";
            for (int i = 0; i < ghost.Count; i++)
            {
                var g = ghost[i];
                float at = g.Time - delay;
                if (at < Warmup) continue;
                if (at > end) break;
                var near = player.Where(p => Mathf.Abs(p.Time - at) <= Window).ToList();
                // Oyuncu karesi takıldıysa (ilk titreşim vb.) pencereyi izleyen ilk kare de sayılır.
                int after = player.FindIndex(p => p.Time > at + Window);
                if (after > 0 && player[after].Time - player[after - 1].Time > Window * 0.5f) near.Add(player[after]);
                bool ok = near.Count == 0 || near.Any(p => same(p, g));
                if (!ok && badSince < 0f)
                {
                    badSince = g.Time;
                    firstBad = g;
                    var p = near[near.Count / 2];
                    expected = $"{p.State}/{p.Strip}/flip={p.FlipX}/açı={p.Angle:0}";
                }
                if (badSince >= 0f && (ok || i == ghost.Count - 1))
                {
                    float length = g.Time - badSince;
                    string line = $"{who} {what}: {badSince:0.00} sn'de {length:0.00} sn; hayalet " +
                                  $"{firstBad.State}/{firstBad.Strip}/flip={firstBad.FlipX}/açı={firstBad.Angle:0}, oyuncu {expected}";
                    report.AppendLine("  " + line);
                    if (length > Tolerance) failures.Add(line);
                    badSince = -1f;
                }
            }
        }

        // ---- Senaryolar ----

        private IEnumerator Prepare(string scenario)
        {
            float x = Player.PlayerRigidbody.position.x, y = Player.PlayerRigidbody.position.y;
            switch (scenario)
            {
                case "walk-off":
                    SpawnBox("Short", new Vector2(x - 2f, y - 1.5f), new Vector2(6f, 1f), 0f);
                    SpawnFloor(y - 6f);
                    break;
                case "ledge":
                    SpawnBox("Ledge", new Vector2(x - 8f, y - 1.02f), new Vector2(20f, 1f), 0f);
                    break;
                case "swing":
                case "sling":
                    // Hayaletler yere basarken kurulur; senaryo başlarken bu zemin kalkar.
                    _start = SpawnBox("Start", new Vector2(x, y - 1.5f), new Vector2(6f, 1f), 0f);
                    SpawnFloor(y - 12f);
                    break;
                case "wall":
                    SpawnBox("LongFloor", new Vector2(x, y - 1.5f), new Vector2(60f, 1f), 0f);
                    SpawnBox("Wall", new Vector2(x + WallTouchOffset + 1f, y + 14f), new Vector2(2f, 30f), 0f);
                    break;
                default:
                    SpawnBox("LongFloor", new Vector2(x, y - 1.5f), new Vector2(300f, 1f), 0f);
                    break;
            }
            yield return WaitForGround();
        }

        private GameObject _start;

        private IEnumerator Stick(float x, float y, float seconds)
        {
            Input.LeftStick = new Vector2(x, y);
            yield return new WaitForSeconds(seconds);
        }

        private IEnumerator Play(string scenario)
        {
            var wait = new WaitForSeconds(0.6f);
            // Hayaletler ilk pozlarını alsın: ilk karenin kendisi ayrı testte (ilk beliriş).
            yield return new WaitForSeconds(Warmup);
            if (_start != null) Object.Destroy(_start);
            switch (scenario)
            {
                case "idle":
                    yield return new WaitForSeconds(1.5f);
                    break;
                case "run-skid":
                    yield return Stick(1f, 0f, 0.7f);
                    yield return Stick(-1f, 0f, 0.7f);
                    yield return Stick(0f, 0f, 0.5f);
                    break;
                case "running-jump":
                    yield return Stick(-1f, 0f, 0.5f);
                    yield return PressJump();
                    yield return new WaitForSeconds(0.9f);
                    yield return Stick(0f, 0f, 0.5f);
                    break;
                case "hop-chain":
                    yield return PressJump();
                    yield return wait;
                    yield return wait;
                    for (int i = 0; i < 3; i++)
                    {
                        // İlk turda taze zıplama, sonrakiler inmeye yakın basılır (seri).
                        yield return PressJump();
                        yield return WaitForAir();
                        while (!(Player.Velocity.y < 0f && Player.IsWallWithin(1, 0f) == false
                                 && Player.PlayerRigidbody.position.y - Origin.y < 0.25f)) yield return null;
                    }
                    yield return wait;
                    yield return wait;
                    break;
                case "walk-off":
                    yield return Stick(1f, 0f, 0.35f);
                    yield return Stick(0f, 0f, 1.2f);
                    break;
                case "dash-up":
                    Input.LeftStick = new Vector2(1f, 1f).normalized;
                    yield return PressDash();
                    yield return Stick(0f, 0f, 1.3f);
                    break;
                case "dash-down":
                    foreach (var aim in new[] { new Vector2(1f, -1f), new Vector2(0f, -1f) })
                    {
                        Input.LeftStick = Vector2.up;
                        yield return PressJump();
                        yield return new WaitForSeconds(0.2f);
                        Input.LeftStick = aim.normalized;
                        yield return PressDash();
                        yield return Stick(0f, 0f, 1f);
                    }
                    break;
                case "dash":
                    Input.LeftStick = Vector2.right;
                    yield return new WaitForSeconds(0.3f);
                    yield return PressDash();
                    yield return Stick(0f, 0f, 0.7f);
                    Input.LeftStick = Vector2.up;
                    yield return PressDash();
                    yield return Stick(0f, 0f, 1.2f);
                    break;
                case "swing":
                    StartSwingFrom(Player.PlayerRigidbody.position + new Vector2(3f, 3f));
                    yield return new WaitForSeconds(2.2f);
                    Input.IsRightTriggerHeld = false;
                    yield return new WaitForSeconds(0.8f);
                    break;
                case "sling":
                case "sling-ground":
                {
                    // "sling": zemin kalktı, sapan havadan atılır; "sling-ground": yerden.
                    if (scenario == "sling") yield return new WaitForSeconds(0.15f);
                    var node = Player.PlayerRigidbody.position + new Vector2(3f, 3f);
                    Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = true;
                    Player.LeftAnchor = node;
                    Player.RightAnchor = node;
                    Player.TransitionToState(new SlingshotState(Player));
                    yield return new WaitForSeconds(0.9f);
                    Input.IsLeftTriggerHeld = Input.IsRightTriggerHeld = false;
                    yield return new WaitForSeconds(0.5f);
                    break;
                }
                case "wall":
                    Input.IsRightBumperHeld = true;
                    yield return WaitForState<ClimbState>();
                    yield return wait;
                    yield return Stick(0f, 1f, 0.6f);
                    yield return Stick(0f, 0f, 0.3f);
                    Input.IsRightBumperHeld = false;
                    yield return Stick(1f, 0f, 0.3f);
                    Assert.IsTrue(Player.IsWallSliding, "duvar zıplaması kaymadan yapılmalı");
                    yield return PressJump();
                    yield return Stick(0f, 0f, 1.4f);
                    break;
                case "duck":
                    yield return Stick(0f, -1f, 1f);
                    yield return PressJump();
                    yield return wait;
                    yield return wait;
                    yield return Stick(0f, 0f, 0.6f);
                    break;
                case "ledge":
                    // Kenar x = 2; küçük dürtmelerle merkez kenara 0,15'ten yakın durur.
                    while (Player.PlayerRigidbody.position.x < Origin.x + 1.9f)
                    {
                        Input.LeftStick = Vector2.right;
                        yield return new WaitForFixedUpdate();
                        yield return Stick(0f, 0f, 0.12f);
                    }
                    yield return Stick(0f, 0f, 1.2f);
                    Assert.IsTrue(PlayerAnimator.GetCurrentAnimatorStateInfo(0).IsName("Ledge"), "oyuncu kenarda değil");
                    break;
                case "gravity":
                {
                    SpawnCeiling(Player.PlayerRigidbody.position.y + 5f);
                    var area = new GameObject("GravityZone");
                    Track(area);
                    area.transform.position = Player.PlayerRigidbody.position;
                    area.AddComponent<BoxCollider2D>().size = new Vector2(60f, 30f);
                    SetField(area.AddComponent<GravityZone>(), "direction", GravityDirection.Up);
                    Physics2D.SyncTransforms();
                    yield return new WaitForSeconds(1.5f);
                    yield return Stick(-1f, 0f, 0.6f);
                    yield return PressJump();
                    yield return Stick(0f, 0f, 1.2f);
                    break;
                }
            }
            Input.LeftStick = Vector2.zero;
        }
    }
}
