using System.Collections;
using New_Scripts.Collectible;
using New_Scripts.Death;
using New_Scripts.Gravity;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// Peri ve cam kavanoz kuralları (docs/superpowers/specs/2026-11-29-fairy-jar-design.md). Peri ve kavanoz testin içinde kodla
    /// kurulur (prefab ile aynı bileşenler). Süreler testi kısa tutmak için ayar örneğinde kısaltılır.
    /// </summary>
    public class FairyJarRulesTests : PlayerRuleTestBase
    {
        private const float TestRespawnDelay = 0.6f;
        private const float TestFlightDuration = 0.2f;

        private FairySettingsSO MakeSettings()
        {
            var s = ScriptableObject.CreateInstance<FairySettingsSO>();
            s.RespawnDelay = TestRespawnDelay;
            s.FlightDuration = TestFlightDuration;
            return s;
        }

        /// <summary>Prefab'daki peri: trigger daire + Collectible (kendi süresi ve ölüm sıfırlaması kapalı) + SlingshotRefillEffect + Fairy.</summary>
        private Fairy SpawnFairy(Vector2 position, bool startsInJar, FairySettingsSO settings, Transform parent = null)
        {
            var go = new GameObject("Fairy_Test");
            go.SetActive(false);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            if (parent == null) Track(go);

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.3f;
            col.isTrigger = true;
            var collectible = go.AddComponent<Collectible>();
            SetField(collectible, "resetOnDeath", false);
            SetField(collectible, "respawnsAfterDelay", false);
            go.AddComponent<SlingshotRefillEffect>();
            var fairy = go.AddComponent<Fairy>();
            SetField(fairy, "settings", settings);
            SetField(fairy, "startsInJar", startsInJar);
            SetField(fairy, "mode", FairyMode.Orbit);

            go.SetActive(true);
            Physics2D.SyncTransforms();
            return fairy;
        }

        private Transform SpawnTarget(Vector2 position)
        {
            var go = new GameObject("FairyTarget_Test");
            go.transform.position = position;
            Track(go);
            return go.transform;
        }

        // ---- Review Focus 5 ----

        // Dash ile kırılan kavanozun perisi hedefe gitmez: uçup gider, toplanamaz, süre dolsa da dönmez (yalnızca kavanoz sıfırlanınca).
        [UnityTest]
        public IEnumerator DashReleasedFairyFliesAwayAndNeverReturns()
        {
            var settings = MakeSettings();
            Transform target = SpawnTarget(Origin + new Vector2(3f, 0f));
            Vector2 start = Origin + new Vector2(0f, 3f);
            Fairy fairy = SpawnFairy(start, startsInJar: true, settings);
            yield return null;

            Player.UseSlingshot();
            Assert.IsFalse(Player.CanSlingshot, "Kurulum: hak harcanmalıydı");

            fairy.Release(target, spent: true);
            float released = Time.time;
            Assert.AreEqual(FairyState.Flying, fairy.State);

            // Uçuş boyunca oyuncu periye değer: hak gelmemeli.
            while (Time.time - released < TestFlightDuration + 0.05f)
            {
                Teleport(fairy.transform.position);
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(Player.CanSlingshot, $"Giden peri hak verdi; durum {fairy.State}, t={Time.time - released:F2}");
                Assert.Greater(Vector2.Distance(fairy.transform.position, target.position), 1.5f, "Peri hedefe gitmemeli");
            }

            Assert.AreEqual(FairyState.Gone, fairy.State, "Uçuş bitince peri gitmiş olmalı");
            Assert.Greater(((Vector2)fairy.transform.position - start).y, 1f, "Peri yukarı uçup gitmeli");

            // Bekleme süresi dolsa da dönmez.
            Teleport(Origin + new Vector2(-15f, 0f));
            while (Time.time - released < TestRespawnDelay + 0.3f) yield return null;
            Assert.AreEqual(FairyState.Gone, fairy.State, "Süre dolunca dönmemeli");
            for (int i = 0; i < 5; i++)
            {
                Teleport(fairy.transform.position);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsFalse(Player.CanSlingshot, "Giden peri hak vermemeli");
        }

        // ---- Kavanoz kurulumu ----

        private static readonly Vector2 JarSize = new Vector2(0.8f, 1f);

        /// <summary>Prefab'daki kavanoz: kutu (Default katmanı, FairyJar trigger yapar) + FairyJar + içinde çocuk peri.</summary>
        private FairyJar SpawnJar(Vector2 center, Transform fairyTarget, GravityZone zone, out Fairy fairy)
        {
            var settings = MakeSettings();
            var go = new GameObject("FairyJar_Test") { layer = 0 };
            go.SetActive(false);
            go.transform.position = center;
            Track(go);
            go.AddComponent<BoxCollider2D>().size = JarSize;
            var jar = go.AddComponent<FairyJar>();
            fairy = SpawnFairy(center, startsInJar: true, settings, go.transform);
            SetField(jar, "fairy", fairy);
            SetField(jar, "fairyTarget", fairyTarget);
            SetField(jar, "zone", zone);
            SetField(jar, "settings", settings);
            SetField(jar, "surfaceMask", (LayerMask)(1 << GroundLayer));
            go.SetActive(true);
            Physics2D.SyncTransforms();
            return jar;
        }

        private GravityZone SpawnZone(Vector2 center, Vector2 size, GravityDirection direction)
        {
            var go = new GameObject("GravityZone_Test");
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = size;
            var zone = go.AddComponent<GravityZone>();
            SetField(zone, "direction", direction);
            Track(go);
            Physics2D.SyncTransforms();
            return zone;
        }

        /// <summary>Sağa dash at; dash bitip bir fizik adımı geçene kadar bekle. Sonuç: dash boyunca ve bitiş adımında alınan x yolu.</summary>
        private IEnumerator DashRight(System.Action<float> travelled = null)
        {
            float startX = Player.PlayerRigidbody.position.x;
            Player.ResetDash(); // ResetPlayerAt dash hakkını doldurmaz; önceki dash'ten boş kalmış olabilir.
            Input.LeftStick = Vector2.right;
            Input.IsDashPressed = true;
            float deadline = Time.unscaledTime + Timeout;
            bool seenDash = false;
            while (Time.unscaledTime < deadline)
            {
                yield return new WaitForFixedUpdate();
                if (Player.CurrentState is DashState)
                {
                    seenDash = true;
                    Input.IsDashPressed = false;
                }
                else if (seenDash) break;
            }
            Input.LeftStick = Vector2.zero;
            Assert.IsTrue(seenDash, "Dash başlamadı");
            travelled?.Invoke(Player.PlayerRigidbody.position.x - startX);
        }

        private IEnumerator KillAndWaitForRespawn()
        {
            Player.GetComponent<PlayerHealth>().Kill();
            float deadline = Time.unscaledTime + 8f;
            while ((!Player.gameObject.activeInHierarchy || Player.IsPaused) && Time.unscaledTime < deadline)
                yield return null;
            Assert.IsTrue(Player.gameObject.activeInHierarchy && !Player.IsPaused, "Respawn tamamlanmadı");
        }

        private static IEnumerator WaitForJar(FairyJar jar, FairyJarState state)
        {
            float deadline = Time.unscaledTime + Timeout;
            while (jar.State != state && Time.unscaledTime < deadline) yield return null;
            Assert.AreEqual(state, jar.State, "Kavanoz beklenen duruma geçmedi");
        }

        // ---- J1–J5 ----

        // J1: dash ile kırılan kavanoz slingshot hakkını hemen yeniler, peri kullanılmış hâlde uçar.
        [UnityTest]
        public IEnumerator J1_DashBreaksJarAndRefillsSlingshot()
        {
            Transform target = SpawnTarget(Origin + new Vector2(6f, 4f));
            FairyJar jar = SpawnJar(Origin + new Vector2(3f, 0f), target, null, out Fairy fairy);
            FairyState fairyAtBreak = FairyState.InJar;
            bool byDash = false;
            jar.Broken += (_, dash) => { fairyAtBreak = fairy.State; byDash = dash; };
            yield return null;

            Player.UseSlingshot();
            yield return DashRight();

            Assert.AreEqual(FairyJarState.Broken, jar.State);
            Assert.IsTrue(byDash, "Kırılma dash ile sayılmalı");
            Assert.IsTrue(Player.CanSlingshot, "Hak yenilenmeli");
            Assert.AreEqual(FairyState.Flying, fairyAtBreak, "Peri kırılınca uçmalı");
        }

        // J2: kavanoz dash'i kesmez, yavaşlatmaz.
        [UnityTest]
        public IEnumerator J2_DashSpeedUnchangedThroughJar()
        {
            float without = 0f, with = 0f;
            yield return DashRight(d => without = d);

            yield return WaitForHitStopEnd();
            yield return ResetPlayerAt(Origin);
            FairyJar jar = SpawnJar(Origin + new Vector2(3f, 0f), null, null, out _);
            yield return null;
            yield return DashRight(d => with = d);

            Assert.AreEqual(FairyJarState.Broken, jar.State, "Kurulum: kavanoz kırılmalıydı");
            Assert.That(with, Is.EqualTo(without).Within(0.05f), $"Kavanozsuz {without:F3}, kavanozla {with:F3}");
        }

        // J3: dash'siz temas kavanozu kırmaz, hak vermez; oyuncu kavanozun içinden geçer (ölüm kafaları gibi).
        [UnityTest]
        public IEnumerator J3_TouchWithoutDashPassesThroughWithoutBreaking()
        {
            FairyJar jar = SpawnJar(Origin + new Vector2(1.5f, -0.5f), null, null, out Fairy fairy);
            yield return null;
            Player.UseSlingshot();
            EnterAir(new Vector2(8f, 0f), AirEntry.Fall());
            Input.LeftStick = Vector2.right;

            var jarRect = new Rect((Vector2)jar.transform.position - JarSize / 2f, JarSize);
            float furthestLeftEdge = float.MinValue;
            bool overlapped = false;
            for (int i = 0; i < 50; i++)
            {
                yield return new WaitForFixedUpdate();
                Bounds pb = Player.PlayerCollider.bounds;
                furthestLeftEdge = Mathf.Max(furthestLeftEdge, pb.min.x);
                overlapped |= jarRect.Overlaps(new Rect(pb.min, pb.size));
            }

            Assert.AreEqual(FairyJarState.Hanging, jar.State);
            Assert.AreEqual(FairyState.InJar, fairy.State);
            Assert.IsFalse(Player.CanSlingshot, "Dash'siz temas hak vermemeli");
            Assert.IsTrue(overlapped, "Kurulum: oyuncu kavanozun içinden geçmeliydi");
            Assert.Greater(furthestLeftEdge, jarRect.xMax, "Kavanoz geçirgen olmalı: oyuncu içinden geçip öbür yana çıkmalı");
        }

        // J4 (zincirsiz kavanoz, kinematik düşüş): bölge çevrilince kavanoz düşer, zeminde kırılır; hak yenilenmez, peri canlı uçar.
        [UnityTest]
        public IEnumerator J4_FlipDropsJarAndBreaksWithoutRefill()
        {
            Vector2 jarPos = Origin + new Vector2(30f, 0f);
            GravityZone zone = SpawnZone(jarPos, new Vector2(10f, 10f), GravityDirection.Up);
            SpawnBox("JarFloor", jarPos + new Vector2(0f, -4f), new Vector2(4f, 1f), 0f);
            Transform target = SpawnTarget(jarPos + new Vector2(2f, 0f));
            FairyJar jar = SpawnJar(jarPos, target, zone, out Fairy fairy);
            bool byDash = true;
            jar.Broken += (_, dash) => byDash = dash;
            yield return null;

            Player.UseSlingshot();
            zone.Flip(); // Up → Down: kavanoz aşağı düşer.
            yield return WaitFixedSteps(2);
            Assert.AreEqual(FairyJarState.Falling, jar.State);

            yield return WaitForJar(jar, FairyJarState.Broken);
            Assert.IsFalse(byDash);
            Assert.IsFalse(Player.CanSlingshot, "Yerçekimiyle kırılma hak vermemeli");
            Assert.That(jar.transform.position.y - JarSize.y / 2f, Is.EqualTo(jarPos.y - 3.5f).Within(0.1f), "Zeminde kırılmalı");

            float deadline = Time.time + 1f;
            while (fairy.State != FairyState.Live && Time.time < deadline) yield return null;
            Assert.AreEqual(FairyState.Live, fairy.State, "Peri canlı (toplanabilir) olmalı");
        }

        // J4 (ipli kavanoz, FJB1): bölge çevrilince zincir kopmaz; kavanoz ipte yeni yönde düşer, değdiği yüzeyde kırılır, ip
        // tavanda kalır. Hak yenilenmez.
        [UnityTest]
        public IEnumerator J4_RopeJar_FallsOnRopeAndBreaksOnSurface()
        {
            Vector2 jarPos = Origin + new Vector2(30f, 0f);
            GravityZone zone = SpawnZone(jarPos, new Vector2(10f, 10f), GravityDirection.Down);
            SpawnBox("JarCeiling", jarPos + new Vector2(0f, 3.5f), new Vector2(6f, 1f), 0f); // alt yüzü y + 3
            FairyJar jar = SpawnJar(jarPos, null, zone, out _);

            jar.gameObject.SetActive(false);
            var lineGo = new GameObject("Chain");
            lineGo.transform.SetParent(jar.transform, false);
            var line = lineGo.AddComponent<LineRenderer>();
            var chain = jar.gameObject.AddComponent<FairyJarChain>();
            chain.Configure(line, (LayerMask)(1 << GroundLayer), new Vector2(0f, JarSize.y / 2f));
            var swing = jar.gameObject.AddComponent<FairyJarSwing>();
            SetField(swing, "chain", chain);
            SetField(jar, "chainVisual", lineGo);
            jar.gameObject.SetActive(true);
            Physics2D.SyncTransforms();
            Assert.IsTrue(chain.AttachToCeiling(), "Kurulum: tavan bulunmalı");

            bool byDash = true;
            jar.Broken += (_, dash) => byDash = dash;
            yield return null;
            yield return WaitFixedSteps(5);
            Assert.IsTrue(jar.RopeDriven, "Kurulum: ip düşüşü sürmeli");

            Player.UseSlingshot();
            zone.Flip(); // Down → Up: kavanoz ipte tavana doğru düşer.
            yield return WaitFixedSteps(3);
            Assert.AreEqual(FairyJarState.Falling, jar.State);
            Assert.Greater(jar.transform.position.y, jarPos.y, "Kavanoz ipte yukarı hareket etmeli");

            yield return WaitForJar(jar, FairyJarState.Broken);
            Assert.IsFalse(byDash);
            Assert.IsFalse(Player.CanSlingshot, "Yerçekimiyle kırılma hak vermemeli");
            Assert.That(jar.transform.position.y + JarSize.y / 2f, Is.EqualTo(jarPos.y + 3f).Within(0.15f), "Tavanda kırılmalı");
            Assert.IsTrue(lineGo.activeInHierarchy, "Zincir tavanda kalmalı");
        }

        // J5: ölüm kavanozu ve periyi başlangıç hâline döndürür.
        [UnityTest]
        public IEnumerator J5_DeathRestoresJar()
        {
            Vector2 jarPos = Origin + new Vector2(3f, 0f);
            FairyJar jar = SpawnJar(jarPos, SpawnTarget(Origin + new Vector2(6f, 3f)), null, out Fairy fairy);
            yield return null;
            yield return DashRight();
            Assert.AreEqual(FairyJarState.Broken, jar.State, "Kurulum: kavanoz kırılmalıydı");

            yield return KillAndWaitForRespawn();

            Assert.AreEqual(FairyJarState.Hanging, jar.State);
            Assert.AreEqual(FairyState.InJar, fairy.State);
            Assert.That(Vector2.Distance(jar.transform.position, jarPos), Is.LessThan(1e-4f));
            Assert.That(Vector2.Distance(fairy.transform.position, jarPos), Is.LessThan(1e-4f), "Peri kavanozun içine dönmeli");
        }

        // ---- Review Focus 1–3 ----

        [UnityTest]
        public IEnumerator DashGrazingJarEdgeBreaksIt()
        {
            yield return LandOnFloor();
            // Kavanozun alt kenarı oyuncu kutusunun üst kenarına 0.05 birim girer.
            float playerTop = Player.PlayerCollider.bounds.max.y;
            FairyJar jar = SpawnJar(new Vector2(Origin.x + 3f, playerTop - 0.05f + JarSize.y / 2f), null, null, out _);
            yield return null;

            yield return DashRight();

            Assert.AreEqual(FairyJarState.Broken, jar.State);
        }

        [UnityTest]
        public IEnumerator FallingJarPassesThroughPlayer()
        {
            yield return LandOnFloor();
            Vector2 jarPos = Player.PlayerRigidbody.position + new Vector2(0f, 3f);
            // Bölge yalnızca kavanozu kaplar; oyuncu dışarıda, onun yerçekimi değişmez.
            GravityZone zone = SpawnZone(jarPos, new Vector2(2f, 2f), GravityDirection.Up);
            FairyJar jar = SpawnJar(jarPos, null, zone, out _);
            yield return WaitFixedSteps(3);
            Vector2 before = Player.PlayerRigidbody.position;

            zone.Flip(); // Up → Down: kavanoz oyuncunun üstüne düşer.
            float maxShift = 0f;
            float deadline = Time.unscaledTime + Timeout;
            while (jar.State != FairyJarState.Broken && Time.unscaledTime < deadline)
            {
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(Player.gameObject.activeInHierarchy, "Oyuncu ölmemeli");
                maxShift = Mathf.Max(maxShift, Vector2.Distance(before, Player.PlayerRigidbody.position));
            }

            Assert.AreEqual(FairyJarState.Broken, jar.State, "Kavanoz zeminde kırılmalı");
            Assert.LessOrEqual(maxShift, 0.01f, "Oyuncu itilmemeli");
            Assert.Less(jar.transform.position.y, before.y, "Kavanoz oyuncunun içinden geçip zemine varmalı");
        }

        [UnityTest]
        public IEnumerator DeathWhileFallingRestoresHangingJar()
        {
            Vector2 jarPos = Origin + new Vector2(30f, 0f);
            GravityZone zone = SpawnZone(jarPos, new Vector2(10f, 10f), GravityDirection.Up);
            FairyJar jar = SpawnJar(jarPos, null, zone, out _);
            yield return null;

            zone.Flip();
            yield return WaitFixedSteps(5);
            Assert.AreEqual(FairyJarState.Falling, jar.State, "Kurulum: kavanoz düşüyor olmalı");

            yield return KillAndWaitForRespawn();
            Assert.AreEqual(FairyJarState.Hanging, jar.State);
            Assert.That(Vector2.Distance(jar.transform.position, jarPos), Is.LessThan(1e-4f));

            yield return WaitFixedSteps(30);
            Assert.AreEqual(FairyJarState.Hanging, jar.State, "Bölgenin ölüm sıfırlaması kavanozu yeniden düşürmemeli");
        }
    }
}
