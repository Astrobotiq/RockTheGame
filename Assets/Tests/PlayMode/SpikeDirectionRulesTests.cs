using System;
using System.Collections;
using System.Collections.Generic;
using New_Scripts.Death;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Yönlü dikenin ölüme bağlanışı (docs/superpowers/specs/2026-12-27-yonlu-diken-design.md §7, PlayMode 1–11).
    /// Respawn dizilimi kapatılır: ölüm yalnız oyuncuyu devre dışı bırakır ve sayılır.
    /// </summary>
    public class SpikeDirectionRulesTests : PlayerRuleTestBase
    {
        private const float LineLength = 8f;

        // Bandın dikenin yüzünden taşan boyu: gövde/2 + diken boyu (1) * öldürme oranı (0.35).
        private const float BandOut = 0.08f + 0.35f;
        private const float BandBack = 0.08f;

        private readonly List<RespawnManager> _respawns = new List<RespawnManager>();
        private SpikePathSettingsSO _settings;
        private PlayerHealth _health;
        private int _deaths;
        private bool _directional;
        private bool _touched;
        private float _captureDelta;

        [SetUp]
        public void SetUpSpikes()
        {
            _settings = ScriptableObject.CreateInstance<SpikePathSettingsSO>();
            _settings.softKillFraction = 0.35f;
            _captureDelta = Time.captureDeltaTime;
            _deaths = 0;
            _touched = false;
        }

        [UnitySetUp]
        public IEnumerator HookDeath()
        {
            _respawns.Clear();
            foreach (var manager in Object.FindObjectsByType<RespawnManager>(FindObjectsSortMode.None))
                if (manager.enabled)
                {
                    manager.enabled = false;
                    _respawns.Add(manager);
                }

            _health = Player.GetComponent<PlayerHealth>();
            _health.OnDeath += CountDeath;
            _directional = Player.Stats.DirectionalSpikes;
            Player.Stats.DirectionalSpikes = true;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator UnhookDeath()
        {
            Time.captureDeltaTime = _captureDelta;
            _health.OnDeath -= CountDeath;
            Player.gameObject.SetActive(true);
            Player.Stats.DirectionalSpikes = _directional;
            foreach (var manager in _respawns) manager.enabled = true;
            Object.Destroy(_settings);
            yield return null;
        }

        private void CountDeath() => _deaths++;

        private Vector2 Half => Player.PlayerCollider.bounds.extents;

        /// <summary>Kutu merkezi verilen yerde olacak gövde konumu.</summary>
        private Vector2 BodyFor(Vector2 boxCenter) => boxCenter - Player.PlayerCollider.offset;

        /// <summary>Duvar dikeni: x = wallX çizgisi, sola bakar, y ∈ Origin.y ± 4.</summary>
        private SpikePath WallSpike(float wallX) => Spike(new Vector2(wallX, Origin.y), 90f, SpikeDirection.Outward);

        /// <summary>Yatay diken: y = lineY, yukarı bakar.</summary>
        private SpikePath FloorSpike(float lineY) => Spike(new Vector2(Origin.x, lineY), 0f, SpikeDirection.Outward);

        private SpikePath Spike(Vector2 position, float angle, SpikeDirection direction, Transform parent = null,
            bool deathZone = true, List<Vector2> ranges = null)
        {
            var go = new GameObject("TestSpike") { layer = 8 };
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            if (parent != null) go.transform.SetParent(parent, true);
            else Track(go);
            var spike = go.AddComponent<SpikePath>();
            spike.settings = _settings;
            spike.shape = SpikePathShape.Line;
            spike.direction = direction;
            spike.lineLength = LineLength;
            spike.taperLength = 0f;
            spike.spikeHeight = 1f;
            spike.coreThickness = 0.16f;
            if (ranges != null) spike.visibleRanges = ranges;
            spike.Rebuild();
            if (deathZone) go.AddComponent<DeathZone>();
            Physics2D.SyncTransforms();
            return spike;
        }

        /// <summary>Oyuncuyu verilen yere koyup sabit hızla sürer (yerçekimi ve girdi yok).</summary>
        private ConstantState Drive(Vector2 boxCenter, Vector2 velocity)
        {
            Teleport(BodyFor(boxCenter));
            var state = new ConstantState(Player, velocity);
            Player.TransitionToState(state);
            return state;
        }

        private IEnumerator Steps(int count, SpikePath spike = null)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForFixedUpdate();
                if (spike == null || !Player.gameObject.activeInHierarchy) continue;
                foreach (var zone in spike.GetComponents<PolygonCollider2D>())
                    _touched |= zone.IsTouching(Player.PlayerCollider);
            }
        }

        // Sağ kenarı banda 0.2 girmiş, alt ucu dikenin üst ucunun 0.2 üstünde: aşağı-sola giderken uca sürter.
        private ConstantState ClipWallSpikeEnd(out SpikePath spike)
        {
            float wallX = Origin.x + 10f;
            spike = WallSpike(wallX);
            var center = new Vector2(wallX - 0.2f - Half.x, Origin.y + LineLength * 0.5f + 0.2f + Half.y);
            return Drive(center, new Vector2(-1f, -6f));
        }

        [UnityTest]
        public IEnumerator T1_MovingAwayIntoWallSpikeEnd_Lives()
        {
            ClipWallSpikeEnd(out SpikePath spike);

            yield return Steps(30, spike);

            Assert.IsTrue(_touched, "Banda hiç değilmedi");
            Assert.AreEqual(0, _deaths);
        }

        [UnityTest]
        public IEnumerator T9_RuleOff_SameEntryDies()
        {
            Player.Stats.DirectionalSpikes = false;
            ClipWallSpikeEnd(out SpikePath spike);

            yield return Steps(30, spike);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T1b_AlwaysKills_SameEntryDies()
        {
            ClipWallSpikeEnd(out SpikePath spike);
            spike.alwaysKills = true;

            yield return Steps(30, spike);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T2_TurnsBackInsideBand_Dies()
        {
            ConstantState state = ClipWallSpikeEnd(out SpikePath spike);
            yield return Steps(5, spike);
            Assert.IsTrue(_touched, "Banda hiç değilmedi");
            Assert.AreEqual(0, _deaths, "Uzaklaşırken girişte öldü");

            state.Velocity = new Vector2(2f, 0f);
            yield return Steps(3);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T3_StopsInsideBand_Dies()
        {
            ConstantState state = ClipWallSpikeEnd(out SpikePath spike);
            yield return Steps(5, spike);
            Assert.AreEqual(0, _deaths, "Uzaklaşırken girişte öldü");

            state.Velocity = Vector2.zero;
            yield return Steps(3);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T4_HangingSpike_FromBehindLives_AtManySpeeds()
        {
            // Arkadan (alttan) girip yüzünden çıkar: hem giriş hem çıkışa denk gelen son adım sınanır.
            float lineY = Origin.y + 10f;
            SpikePath spike = FloorSpike(lineY);
            foreach (float speed in new[] { 0.3f, 1f, 2.3f, 3.7f, 5f, 8f, 11f, 17f, 23f, 31f })
            {
                float gap = 0.05f + speed * 0.0037f;
                var state = Drive(new Vector2(Origin.x, lineY - BandBack - Half.y - gap), new Vector2(0f, speed));
                float exitY = lineY + BandOut + Half.y + 0.2f;
                float deadline = Time.time + 8f;
                _touched = false;
                while (Player.PlayerRigidbody.position.y + Player.PlayerCollider.offset.y < exitY && _deaths == 0 &&
                       Time.time < deadline)
                    yield return Steps(1, spike);

                Assert.AreEqual(0, _deaths, $"Hız {speed}");
                // Hızlı geçişte de temas olmalı, yoksa sınanan bir şey yok.
                Assert.IsTrue(_touched, $"Banda değilmedi, hız {speed}");
                state.Velocity = Vector2.zero;
                yield return Steps(3);
                Assert.AreEqual(0, _deaths, $"Çıkıştan sonra, hız {speed}");
            }
        }

        [UnityTest]
        public IEnumerator T4b_HangingSpike_FallingOntoIt_Dies()
        {
            float lineY = Origin.y + 10f;
            FloorSpike(lineY);
            Drive(new Vector2(Origin.x, lineY + BandOut + Half.y + 0.3f), new Vector2(0f, -5f));

            yield return Steps(20);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T5_Swinging_StepIsRealDisplacement_CarriedAwayLives()
        {
            GameObject node = SpawnNode(Origin + new Vector2(0f, 5f));
            StartSwingFrom(node.transform.position);
            Player.AttachAnchor(ActiveArm.Right, node.transform.position, node.transform);
            yield return MoveEachFixedStep(node, new Vector2(0f, 0.06f), 40);

            Vector2 before = Player.PlayerRigidbody.position;
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(Player.TryGetFixedStep(out Vector2 step), "Adım bilinmiyor");
            Vector2 real = Player.PlayerRigidbody.position - before;
            Assert.AreEqual(real.x, step.x, 1e-3f);
            Assert.AreEqual(real.y, step.y, 1e-3f);
            Assert.Greater(step.y, 0.02f, "Node oyuncuyu yukarı taşımıyor");
            Debug.Log($"[Diken] sallanma adımı {step.y:F4}, Velocity*dt {Player.Velocity.y * Time.fixedDeltaTime:F4}");
            node.transform.position += new Vector3(0f, 0.06f);

            // Alt kenarın 0.1 altından geçen zemin dikeni: oyuncu ondan uzaklaşıyor.
            float bottom = Player.PlayerCollider.bounds.min.y;
            SpikePath spike = Spike(new Vector2(Player.PlayerRigidbody.position.x, bottom + 0.1f - BandOut), 0f,
                SpikeDirection.Outward);
            for (int i = 0; i < 20; i++)
            {
                yield return Steps(1, spike);
                node.transform.position += new Vector3(0f, 0.06f);
                Physics2D.SyncTransforms();
            }

            Assert.IsTrue(_touched, "Banda hiç değilmedi");
            Assert.AreEqual(0, _deaths);
        }

        [UnityTest]
        public IEnumerator T6_MovingSpikeCatchesUp_Dies()
        {
            // Sağa bakan diken sağa 6, önündeki oyuncu sağa 2: uzaklaşıyor ama yetişiliyor.
            float lineX = Origin.x + 10f;
            SpikePath spike = Spike(new Vector2(lineX, Origin.y), -90f, SpikeDirection.Outward);
            spike.gameObject.AddComponent<Mover>().Velocity = new Vector2(6f, 0f);
            Drive(new Vector2(lineX + BandOut + Half.x + 0.4f, Origin.y), new Vector2(2f, 0f));

            yield return Steps(30);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T6b_MovingSpikeRunsAway_StandingPlayerLives()
        {
            float lineX = Origin.x + 10f;
            SpikePath spike = Spike(new Vector2(lineX, Origin.y), -90f, SpikeDirection.Outward);
            spike.gameObject.AddComponent<Mover>().Velocity = new Vector2(-3f, 0f);
            yield return Steps(3);

            float front = spike.transform.position.x + BandOut;
            Drive(new Vector2(front - 0.3f + Half.x, Origin.y), Vector2.zero);
            yield return Steps(20, spike);

            Assert.IsTrue(_touched, "Banda hiç değilmedi");
            Assert.AreEqual(0, _deaths);
        }

        [UnityTest]
        public IEnumerator T7_HitStopInsideBand_DecisionDeferred()
        {
            ConstantState state = ClipWallSpikeEnd(out SpikePath spike);
            yield return Steps(5, spike);
            Assert.IsTrue(_touched, "Banda hiç değilmedi");

            HitStopEvents.RequestHitStop?.Invoke(0.2f);
            yield return Steps(6);
            Assert.IsTrue(Player.IsPaused, "Hit-stop başlamadı");
            Assert.IsFalse(Player.TryGetFixedStep(out _));
            Assert.AreEqual(0, _deaths, "Hit-stop'ta karar verildi");

            // Hit-stop bitince ilk adımda karar verilir: artık duruyor.
            state.Velocity = Vector2.zero;
            yield return WaitForHitStopEnd();
            yield return Steps(3);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T8a_TwoSidedPath_KillsAsBefore()
        {
            float lineY = Origin.y + 10f;
            Spike(new Vector2(Origin.x, lineY), 0f, SpikeDirection.Both);
            Drive(new Vector2(Origin.x, lineY + BandOut + Half.y - 0.1f), new Vector2(0f, 5f));

            yield return Steps(3);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T8b_AcidAndMovingBall_KillAsBefore()
        {
            foreach (bool ball in new[] { false, true })
            {
                Player.gameObject.SetActive(true);
                yield return WaitForHitStopEnd();
                yield return ResetPlayerAt(Origin);
                _deaths = 0;

                Vector2 at = Origin + new Vector2(20f, ball ? 20f : 0f);
                var zone = new GameObject(ball ? "Top" : "Asit") { layer = 8 };
                zone.transform.position = at;
                if (ball) zone.AddComponent<CircleCollider2D>().isTrigger = true;
                else zone.AddComponent<BoxCollider2D>().isTrigger = true;
                zone.AddComponent<DeathZone>();
                if (ball) zone.AddComponent<Mover>().Velocity = new Vector2(-1f, 0f);
                Track(zone);
                Physics2D.SyncTransforms();
                // Oyuncu tehlikeden uzaklaşırken girer.
                Drive(at + new Vector2(0.3f, 0f), new Vector2(5f, 0f));

                yield return Steps(3);

                Assert.AreEqual(1, _deaths, zone.name);
                Object.Destroy(zone);
            }
        }

        [UnityTest]
        public IEnumerator T_SeveralSubPaths_DieOnce()
        {
            float lineY = Origin.y + 10f;
            SpikePath spike = Spike(new Vector2(Origin.x, lineY), 0f, SpikeDirection.Outward,
                ranges: new List<Vector2> { new Vector2(0f, 4f), new Vector2(4f, 8f) });
            Assert.AreEqual(2, spike.GetComponents<PolygonCollider2D>().Length);
            int killing = 0, killed = 0;
            var zone = spike.GetComponent<DeathZone>();
            zone.Killing += _ => killing++;
            zone.Killed += _ => killed++;
            Drive(new Vector2(Origin.x, lineY + BandOut + Half.y + 0.05f), new Vector2(0f, -5f));

            yield return Steps(6);

            Assert.AreEqual(1, _deaths);
            Assert.AreEqual(1, killing);
            Assert.AreEqual(1, killed);
        }

        [UnityTest]
        public IEnumerator T_PlayerStep_InTriggerCallback_IsThisStepsDisplacement()
        {
            var zone = new GameObject("Probe") { layer = 8 };
            zone.transform.position = Origin + new Vector2(20f, 0f);
            zone.AddComponent<BoxCollider2D>().isTrigger = true;
            ((BoxCollider2D)zone.GetComponent<Collider2D>()).size = new Vector2(20f, 4f);
            var probe = zone.AddComponent<Probe>();
            Track(zone);
            var steps = new List<(Vector2 step, Vector2 position)>();
            probe.Stay = _ =>
            {
                Assert.IsTrue(Player.TryGetFixedStep(out Vector2 step));
                steps.Add((step, Player.PlayerRigidbody.position));
            };
            Drive(Origin + new Vector2(15f, 0f), new Vector2(6f, 0f));

            yield return Steps(20);

            Assert.Greater(steps.Count, 10);
            float expected = 6f * Time.fixedDeltaTime;
            for (int i = 1; i < steps.Count; i++)
            {
                Assert.AreEqual(expected, steps[i].step.x, 1e-3f, "Geri çağrıdaki adım");
                // Geri çağrıdaki gövde konumu adım sonudur: ardışık çağrılar arası fark tam bir adım.
                Assert.AreEqual(expected, steps[i].position.x - steps[i - 1].position.x, 1e-3f, "Gövde konumu");
            }
        }

        [UnityTest]
        public IEnumerator T_PlayerStep_UnknownAfterRespawnAndTeleport()
        {
            Drive(Origin, Vector2.zero);
            yield return Steps(2);
            Assert.IsTrue(Player.TryGetFixedStep(out _));

            Teleport(Origin + new Vector2(30f, 0f));
            Assert.IsFalse(Player.TryGetFixedStep(out _), "Işınlanma adım sayıldı");

            yield return Steps(2);
            Player.OnStartRespawn();
            Assert.IsFalse(Player.TryGetFixedStep(out _), "Respawn");
            yield return Steps(2);
            Assert.IsFalse(Player.TryGetFixedStep(out _), "Respawn sürerken");
            Player.OnEndRespawn();
            Assert.IsFalse(Player.TryGetFixedStep(out _), "Respawn bitti, henüz adım yok");
        }

        // ---- Hareketli dikenin adımı ----

        [UnityTest]
        public IEnumerator T_HazardStep_InterpolatedKinematicParent([Values(0.29f, 1f, 2.4f)] float stepsPerFrame) =>
            MeasureParented(RigidbodyType2D.Kinematic, stepsPerFrame);

        [UnityTest]
        public IEnumerator T_HazardStep_InterpolatedDynamicParent([Values(0.29f, 1f, 2.4f)] float stepsPerFrame) =>
            MeasureParented(RigidbodyType2D.Dynamic, stepsPerFrame);

        private IEnumerator MeasureParented(RigidbodyType2D type, float stepsPerFrame)
        {
            var parent = new GameObject("Square");
            parent.transform.position = Origin + new Vector2(0f, 10f);
            Track(parent);
            var body = parent.AddComponent<Rigidbody2D>();
            body.bodyType = type;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            SpikePath spike = Spike(Origin + new Vector2(0f, 10f), 0f, SpikeDirection.Outward, parent.transform,
                deathZone: false);
            var mover = parent.AddComponent<Mover>();
            mover.Velocity = new Vector2(6f, 0f);
            Drive(Origin + new Vector2(1f, 10f + 0.2f + Half.y), Vector2.zero);
            Time.captureDeltaTime = Time.fixedDeltaTime * stepsPerFrame;

            yield return MeasureHazard(spike, new Vector2(6f, 0f) * Time.fixedDeltaTime);
        }

        private IEnumerator MeasureHazard(SpikePath spike, Vector2 expected)
        {
            var probe = spike.gameObject.AddComponent<Probe>();
            var steps = new List<Vector2>();
            var facings = new List<Vector2>();
            int noFacing = 0;
            probe.Stay = other =>
            {
                if (!spike.TryGetContact(other.bounds, facings, out Vector2 step)) return;
                if (facings.Count == 0) noFacing++;
                steps.Add(step);
            };

            yield return Steps(16);

            Assert.Greater(steps.Count, 8, "Temas yok");
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 2; i < steps.Count; i++)
            {
                min = Mathf.Min(min, steps[i].x);
                max = Mathf.Max(max, steps[i].x);
            }

            Debug.Log($"[Diken] beklenen adım {expected.x:F4}, ölçülen {min:F4}..{max:F4} ({steps.Count} örnek)");
            Assert.AreEqual(expected.x, min, 2e-3f, "En küçük adım");
            Assert.AreEqual(expected.x, max, 2e-3f, "En büyük adım");
            Assert.AreEqual(0, noFacing, "Yüz bulunamayan temas");
        }

        [UnityTest]
        public IEnumerator T_HazardStep_MovedByTransformInUpdate([Values(0.29f, 1f, 2.4f)] float stepsPerFrame)
        {
            SpikePath spike = Spike(Origin + new Vector2(0f, 10f), 0f, SpikeDirection.Outward, deathZone: false);
            Drive(Origin + new Vector2(1f, 10f + 0.2f + Half.y), Vector2.zero);
            Time.captureDeltaTime = Time.fixedDeltaTime * stepsPerFrame;
            spike.gameObject.AddComponent<UpdateMover>().Velocity = new Vector2(3f, 0f);
            var probe = spike.gameObject.AddComponent<Probe>();
            var facings = new List<Vector2>();
            float total = 0f, firstX = float.NaN, lastX = 0f;
            probe.Stay = other =>
            {
                if (!spike.TryGetContact(other.bounds, facings, out Vector2 step)) return;
                lastX = spike.transform.position.x;
                if (float.IsNaN(firstX)) firstX = lastX;
                else total += step.x;
            };

            yield return Steps(20);

            Debug.Log($"[Diken] Update taşıması: gerçek {lastX - firstX:F4}, adımların toplamı {total:F4}");
            Assert.Greater(lastX - firstX, 0.3f);
            Assert.AreEqual(lastX - firstX, total, 2e-3f);
        }

#if UNITY_EDITOR
        // ---- Karo diken (PlayMode 10–11): RoomNew'daki Spike objesinin gerçek bileşenleri ----

        // Dikenlerin hücre içindeki boyu (karo fizik şekli).
        private const float ToothHeight = 0.375f;
        private const int SpikeRun = 8;

        /// <summary><paramref name="cell"/>'den <paramref name="along"/> yönünde <paramref name="count"/> karo boyar.</summary>
        private Tilemap SpikeTiles(Vector2 position, string tilePath, Vector2Int along, int count)
        {
            var room = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/New/Room/RoomNew.prefab");
            var grid = new GameObject("TestGrid", typeof(Grid));
            grid.transform.position = position;
            Track(grid);
            var source = room.GetComponentInChildren<SpikeTileFacings>(true);
            var go = Object.Instantiate(source.gameObject, grid.transform, false);
            var tilemap = go.GetComponent<Tilemap>();
            var tile = UnityEditor.AssetDatabase.LoadAssetAtPath<TileBase>(tilePath);
            Assert.IsNotNull(tile, tilePath);
            for (int i = 0; i < count; i++)
                tilemap.SetTile(new Vector3Int(along.x * i, along.y * i, 0), tile);
            go.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
            Physics2D.SyncTransforms();
            Assert.Greater(go.GetComponent<CompositeCollider2D>().pathCount, 0, "Composite boş");
            return tilemap;
        }

        private Tilemap SpikeTiles(Vector2 position, string name, Vector2Int along) =>
            SpikeTiles(position, $"Assets/Tiles/Spike/{name}.asset", along, SpikeRun);

        private IEnumerator TileSteps(int count, Tilemap spikes)
        {
            var composite = spikes.GetComponent<CompositeCollider2D>();
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForFixedUpdate();
                if (Player.gameObject.activeInHierarchy) _touched |= composite.IsTouching(Player.PlayerCollider);
            }
        }

        // Sola bakan karo sütunu (uçlar x = wallX); ClipWallSpikeEnd'in karo karşılığı.
        private ConstantState ClipTileSpikeEnd(out Tilemap spikes)
        {
            float wallX = Origin.x + 10f;
            spikes = SpikeTiles(new Vector2(wallX - (1f - ToothHeight), Origin.y), "left-Idle", Vector2Int.up);
            var center = new Vector2(wallX + 0.2f - Half.x, Origin.y + SpikeRun + 0.2f + Half.y);
            return Drive(center, new Vector2(-1f, -6f));
        }

        [UnityTest]
        public IEnumerator T10_1_Tile_MovingAwayIntoSpikeEnd_Lives()
        {
            ClipTileSpikeEnd(out Tilemap spikes);

            yield return TileSteps(30, spikes);

            Assert.IsTrue(_touched, "Dikene hiç değilmedi");
            Assert.AreEqual(0, _deaths);
        }

        [UnityTest]
        public IEnumerator T10_1b_Tile_RuleOff_SameEntryDies()
        {
            Player.Stats.DirectionalSpikes = false;
            ClipTileSpikeEnd(out Tilemap spikes);

            yield return TileSteps(30, spikes);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T10_2_Tile_TurnsBackInside_Dies()
        {
            ConstantState state = ClipTileSpikeEnd(out Tilemap spikes);
            yield return TileSteps(5, spikes);
            Assert.IsTrue(_touched, "Dikene hiç değilmedi");
            Assert.AreEqual(0, _deaths, "Uzaklaşırken girişte öldü");

            state.Velocity = new Vector2(2f, 0f);
            yield return TileSteps(3, spikes);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T10_3_Tile_StopsInside_Dies()
        {
            ConstantState state = ClipTileSpikeEnd(out Tilemap spikes);
            yield return TileSteps(5, spikes);
            Assert.AreEqual(0, _deaths, "Uzaklaşırken girişte öldü");

            state.Velocity = Vector2.zero;
            yield return TileSteps(3, spikes);

            Assert.AreEqual(1, _deaths);
        }

        [UnityTest]
        public IEnumerator T10_4_Tile_Hanging_FromBehindLives_AtManySpeeds()
        {
            float baseY = Origin.y + 10f;
            Tilemap spikes = SpikeTiles(new Vector2(Origin.x - SpikeRun * 0.5f, baseY), "Idle", Vector2Int.right);
            foreach (float speed in new[] { 0.3f, 1f, 2.3f, 5f, 11f, 23f, 31f })
            {
                float gap = 0.05f + speed * 0.0037f;
                var state = Drive(new Vector2(Origin.x, baseY - Half.y - gap), new Vector2(0f, speed));
                float exitY = baseY + ToothHeight + Half.y + 0.2f;
                float deadline = Time.time + 8f;
                _touched = false;
                while (Player.PlayerRigidbody.position.y + Player.PlayerCollider.offset.y < exitY && _deaths == 0 &&
                       Time.time < deadline)
                    yield return TileSteps(1, spikes);

                Assert.AreEqual(0, _deaths, $"Hız {speed}");
                Assert.IsTrue(_touched, $"Dikene değilmedi, hız {speed}");
                state.Velocity = Vector2.zero;
                yield return TileSteps(3, spikes);
                Assert.AreEqual(0, _deaths, $"Çıkıştan sonra, hız {speed}");
            }
        }

        [UnityTest]
        public IEnumerator T10_4b_Tile_Hanging_FallingOntoIt_Dies()
        {
            float baseY = Origin.y + 10f;
            Tilemap spikes = SpikeTiles(new Vector2(Origin.x - SpikeRun * 0.5f, baseY), "Idle", Vector2Int.right);
            Drive(new Vector2(Origin.x, baseY + ToothHeight + Half.y + 0.3f), new Vector2(0f, -5f));

            yield return TileSteps(20, spikes);

            Assert.AreEqual(1, _deaths);
        }

        // Zemin karosu: uzaklaşırken de, üstüne giderken de, her kenardan öldürür.
        [UnityTest]
        public IEnumerator T11_GroundTileOnSpikeLayer_KillsFromEverySide(
            [Values(0, 1, 2, 3)] int side, [Values(true, false)] bool away)
        {
            Vector2 corner = Origin + new Vector2(10f, 10f);
            SpikeTiles(corner, "Assets/GymGround.asset", Vector2Int.right, 3);
            Vector2 normal = new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }[side];
            var extent = new Vector2(1.5f, 0.5f);
            Vector2 edge = corner + extent + Vector2.Scale(normal, extent);
            float reach = Mathf.Abs(Vector2.Dot(normal, Half));
            // away: kenara 0.1 girmiş başlar ve dışarı gider; değilse 0.3 uzaktan üstüne gelir.
            Drive(edge + normal * (reach + (away ? -0.1f : 0.3f)), normal * (away ? 3f : -5f));

            yield return Steps(20);

            Assert.AreEqual(1, _deaths);
        }

        // Composite dış hat (Outlines) kenar çarpıştırıcısıdır: karonun üstünde duran oyuncuya Stay gelmeli.
        [UnityTest]
        public IEnumerator T10_Stay_StandingOverTileOutline_Arrives([Values(0.05f, 0.2f, 0.4f, 0.5f, 0.8f)] float depth)
        {
            float baseY = Origin.y + 10f;
            Tilemap spikes = SpikeTiles(new Vector2(Origin.x - SpikeRun * 0.5f, baseY), "Idle", Vector2Int.right);
            var zone = spikes.GetComponent<DeathZone>();
            zone.enabled = false;
            Object.Destroy(zone);
            int stays = 0;
            spikes.gameObject.AddComponent<Probe>().Stay = _ => stays++;
            // depth: kutunun alt kenarının diken ucundan ne kadar aşağıda olduğu; 0.4+ dikeni tümüyle kutuya alır.
            Drive(new Vector2(Origin.x, baseY + ToothHeight - depth + Half.y), Vector2.zero);

            yield return Steps(60);

            Debug.Log($"[Diken] composite Stay, derinlik {depth}: {stays}/60");
            Assert.Greater(stays, 50);
        }
#endif

        private sealed class ConstantState : IPlayerState
        {
            private readonly PlayerController _controller;
            public Vector2 Velocity;

            public ConstantState(PlayerController controller, Vector2 velocity)
            {
                _controller = controller;
                Velocity = velocity;
            }

            public void EnterState() => _controller.Velocity = Velocity;
            public void UpdateState() { }
            public void FixedUpdateState() => _controller.Velocity = Velocity;
            public void ExitState() { }
        }

        /// <summary>Platform gibi: gövde varsa MovePosition, yoksa transform; fizik adımında.</summary>
        [DefaultExecutionOrder(-100)]
        private sealed class Mover : MonoBehaviour
        {
            public Vector2 Velocity;
            private Rigidbody2D _body;
            private Vector2 _position;

            private void Start()
            {
                TryGetComponent(out _body);
                _position = transform.position;
            }

            private void FixedUpdate()
            {
                _position += Velocity * Time.fixedDeltaTime;
                if (_body != null) _body.MovePosition(_position);
                else transform.position = new Vector3(_position.x, _position.y, transform.position.z);
            }
        }

        private sealed class UpdateMover : MonoBehaviour
        {
            public Vector2 Velocity;
            private void Update() => transform.position += (Vector3)(Velocity * Time.deltaTime);
        }

        private sealed class Probe : MonoBehaviour
        {
            public Action<Collider2D> Stay;
            private void OnTriggerStay2D(Collider2D other) => Stay?.Invoke(other);
        }
    }
}
