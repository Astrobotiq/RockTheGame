using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using New_Scripts.Platform;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// docs/bozulmamali-davranislar.md kurallarini gercek oyuncuyla sinar: NewScene yuklenir, oyuncu
    /// odalardan uzak bir alana tasinir, girdi FakeInput ile verilir ve geometri testin kendisi kurar.
    /// </summary>
    public abstract class PlayerRuleTestBase
    {
        protected const int GroundLayer = 6;
        protected const int GrappleLayer = 7;
        protected const float Timeout = 3f;

        /// <summary>Oyuncu kutusu 1x1; sensorler 0.04 birim uzagi gorur.</summary>
        protected const float WallTouchOffset = 0.53f;

        protected static readonly Vector2 Origin = new Vector2(5000f, 5000f);

        private readonly List<GameObject> _spawned = new List<GameObject>();

        protected PlayerController Player { get; private set; }
        protected FakeInput Input { get; private set; }

        // Testlerdeki zıplamalar tuşa dokunarak yapılır ve tam zıplama bekler: kısa zıplama testte kapalı
        // (açık halini AirEntryRulesTests.H1_ShortHopEnabled_ReleasedIsLower ölçer), sonunda asset'in değeri geri yüklenir.
        private bool _shortHopEnabled;

        // Kurallar normal modda sınanır; geliştiricinin kayıtlı nişan modu test sonunda geri yazılır.
        private SavedModePrefs _modePrefs;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (Object.FindFirstObjectByType<PlayerController>() == null)
            {
                SceneManager.LoadScene("NewScene");
                yield return null;
                yield return new WaitForSeconds(0.5f);
            }

            Player = Object.FindFirstObjectByType<PlayerController>();
            Assert.IsNotNull(Player, "NewScene icinde PlayerController bulunamadi");

            Input = new FakeInput();
            var inputField = typeof(PlayerController).GetField("<Input>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(inputField, "PlayerController.Input alani bulunamadi");
            inputField.SetValue(Player, Input);

            _shortHopEnabled = Player.Stats.ShortHopEnabled;
            Player.Stats.ShortHopEnabled = false;
            // Sallanma vitesi (SV): testler vites 4'te (dünya yerçekimi) koşar, oyunun varsayılanı 3 olsa da; vites testleri kendi kurar, TearDown geri alır.
            SwingGear.Configure(Player.Stats.SwingGearScales, SwingGear.MaxLevel);
            _modePrefs = SavedModePrefs.Capture();
            GameplaySettingsSO.Instance.NodeAimMode = NodeAimMode.Classic;
            GameplaySettingsSO.Instance.SwingStickMode = SwingStickMode.EachArm;

            yield return WaitForHitStopEnd();
            yield return ResetPlayerAt(Origin);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Player.Stats.ShortHopEnabled = _shortHopEnabled;
            _modePrefs.Restore();
            SwingGear.Reset();
            Input.Clear();
            foreach (var go in _spawned)
                if (go != null) Object.Destroy(go);
            _spawned.Clear();

            yield return WaitForHitStopEnd();
            yield return ResetPlayerAt(Origin);
        }

        // ---- Oyuncu ----

        protected IEnumerator ResetPlayerAt(Vector2 position)
        {
            Player.OnStartRespawn();
            Teleport(position);
            Player.OnEndRespawn();
            Player.ResetWallSlideTime();
            yield return null;
        }

        protected void Teleport(Vector2 position)
        {
            Player.PlayerRigidbody.position = position;
            Player.transform.position = position;
            Physics2D.SyncTransforms();
        }

        protected IEnumerator WaitForHitStopEnd()
        {
            var manager = Object.FindFirstObjectByType<HitStopManager>();
            if (manager == null) yield break;

            var field = typeof(HitStopManager).GetField("_isHitStopActive",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "HitStopManager._isHitStopActive alani bulunamadi");

            float deadline = Time.unscaledTime + Timeout;
            while ((bool)field.GetValue(manager) && Time.unscaledTime < deadline)
                yield return null;
        }

        protected IEnumerator WaitForState<T>() where T : IPlayerState
        {
            float deadline = Time.unscaledTime + Timeout;
            while (!(Player.CurrentState is T) && Time.unscaledTime < deadline)
                yield return null;

            Assert.IsInstanceOf<T>(Player.CurrentState, "Beklenen duruma gecilmedi");
        }

        // Yer/hava sorusu durum tipine değil PlayerController'a sorulur: Aşama 2'de (NormalState) testler değişmez.

        protected IEnumerator WaitForGround()
        {
            float deadline = Time.unscaledTime + Timeout;
            while (!Player.IsInNormalGround && Time.unscaledTime < deadline)
                yield return null;
            AssertOnGround("Yere inilmedi");
        }

        protected IEnumerator WaitForAir()
        {
            float deadline = Time.unscaledTime + Timeout;
            while (!Player.IsInNormalAir && Time.unscaledTime < deadline)
                yield return null;
            AssertInAir("Havaya gecilmedi");
        }

        protected void AssertOnGround(string message = null) =>
            Assert.IsTrue(Player.IsInNormalGround, $"{message ?? "Yerde olmali"}; durum {Player.CurrentState?.GetType().Name}");

        protected void AssertInAir(string message = null) =>
            Assert.IsTrue(Player.IsInNormalAir, $"{message ?? "Havada olmali"}; durum {Player.CurrentState?.GetType().Name}");

        /// <summary>Oyuncuyu verilen hız ve havaya giriş profiliyle doğrudan havaya sokar.</summary>
        protected void EnterAir(Vector2 velocity, New_Scripts.Player.States.AirEntry entry) =>
            Player.TransitionToState(new New_Scripts.Player.States.NormalState(Player, velocity, entry));

        protected IEnumerator WaitWhileState<T>() where T : IPlayerState
        {
            float deadline = Time.unscaledTime + Timeout;
            while (Player.CurrentState is T && Time.unscaledTime < deadline)
                yield return null;

            Assert.IsNotInstanceOf<T>(Player.CurrentState,
                $"Durumdan cikilmadi; konum farki {Player.PlayerRigidbody.position - Origin}, hiz {Player.Velocity}");
        }

        protected IEnumerator WaitFixedSteps(int count)
        {
            for (int i = 0; i < count; i++)
                yield return new WaitForFixedUpdate();
            yield return null;
        }

        /// <summary>Hareketli node: her fizik adımından sonra node'u <paramref name="step"/> kadar kaydırır.</summary>
        protected IEnumerator MoveEachFixedStep(GameObject node, Vector2 step, int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForFixedUpdate();
                node.transform.position += (Vector3)step;
                Physics2D.SyncTransforms();
            }
            yield return null;
        }

        // ---- Kare hızından bağımsız girdi ----
        // Girdi değiştirip `yield return null` demek araya kare hızına göre 0..n fizik adımı sokar. Anın önemli olduğu
        // testler girdiyi ApplyInputNow ile hemen işletir ve adımları kendi gövdesinde WaitForFixedUpdate ile sayar:
        // yardımcı coroutine'den dönüş de bir kare (dolayısıyla fizik adımı) harcayabilir.

        /// <summary>Update'i beklemeden o anki durumun girdisini işler.</summary>
        protected void ApplyInputNow()
        {
            // PlayerController.Update'teki dash basış mandalı (D7 buffer'ı): durum doğrudan çağrılınca da işlesin.
            if (Input.IsDashPressed)
            {
                var field = typeof(PlayerController).GetField("<DashBufferTimer>k__BackingField",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field, "PlayerController.DashBufferTimer alani bulunamadi");
                field.SetValue(Player, Player.Stats.DashBufferTime);
            }
            Player.CurrentState.UpdateState();
        }

        /// <summary>Var olan node'a sag kolla ayni anda tutunur: araya kare ve fizik adimi girmez.</summary>
        protected void GrabNowWithRight(GameObject node)
        {
            Input.RightStick = ((Vector2)node.transform.position - Player.PlayerRigidbody.position).normalized;
            Input.IsRightTriggerHeld = true;
            ApplyInputNow();
            Assert.IsInstanceOf<New_Scripts.Player.States.SwingingState>(Player.CurrentState, "Tutunulamadi");
        }

        protected IEnumerator PressDash()
        {
            Input.IsDashPressed = true;
            yield return null;
            Input.IsDashPressed = false;
        }

        protected IEnumerator PressJump()
        {
            Input.IsJumpPressed = true;
            yield return null;
            Input.IsJumpPressed = false;
        }

        // ---- Durum kurulumu ----

        protected IEnumerator LandOnFloor()
        {
            SpawnFloor(Player.PlayerRigidbody.position.y - 1f);
            yield return WaitForGround();
        }

        protected IEnumerator GrabWithRight(Vector2 nodePosition)
        {
            SpawnNode(nodePosition);
            Input.RightStick = (nodePosition - Player.PlayerRigidbody.position).normalized;
            Input.IsRightTriggerHeld = true;
            yield return WaitForState<New_Scripts.Player.States.SwingingState>();
        }

        protected IEnumerator GrabWithLeft(Vector2 nodePosition)
        {
            SpawnNode(nodePosition);
            Input.LeftStick = (nodePosition - Player.PlayerRigidbody.position).normalized;
            Input.IsLeftTriggerHeld = true;
            yield return WaitForState<New_Scripts.Player.States.SwingingState>();
        }

        /// <summary>Var olan node'a sag kolla gercek cast: node spawn etmez.</summary>
        protected IEnumerator GrabExistingWithRight(GameObject node)
        {
            Input.RightStick = ((Vector2)node.transform.position - Player.PlayerRigidbody.position).normalized;
            Input.IsRightTriggerHeld = true;
            yield return WaitForState<New_Scripts.Player.States.SwingingState>();
        }

        /// <summary>Var olan node'a sol kolla gercek cast: node spawn etmez.</summary>
        protected IEnumerator GrabExistingWithLeft(GameObject node)
        {
            Input.LeftStick = ((Vector2)node.transform.position - Player.PlayerRigidbody.position).normalized;
            Input.IsLeftTriggerHeld = true;
            yield return WaitForState<New_Scripts.Player.States.SwingingState>();
        }

        /// <summary>Oyuncunun anchor etrafinda <paramref name="steps"/> fizik adiminda biriktirdigi isaretli aci (CCW pozitif).</summary>
        protected IEnumerator MeasureRotation(Vector2 anchor, int steps, System.Action<float> result)
        {
            Vector2 previous = Player.PlayerRigidbody.position - anchor;
            float total = 0f;
            for (int i = 0; i < steps; i++)
            {
                yield return new WaitForFixedUpdate();
                Vector2 current = Player.PlayerRigidbody.position - anchor;
                total += Vector2.SignedAngle(previous, current);
                previous = current;
            }
            result(total);
        }

        /// <summary>Oyuncu tepki vermeden ipe tutunmus olarak baslar: oyuncu hemen durumuna gecer.</summary>
        protected void StartSwingFrom(Vector2 anchor)
        {
            Player.RightAnchor = anchor;
            Input.IsRightTriggerHeld = true;
            Player.TransitionToState(new New_Scripts.Player.States.SwingingState(Player, ActiveArm.Right));
        }

        protected IEnumerator ClimbRightWall()
        {
            SpawnWall(Player.PlayerRigidbody.position.x + WallTouchOffset);
            Input.IsRightBumperHeld = true;
            yield return WaitForState<New_Scripts.Player.States.ClimbState>();
        }

        protected IEnumerator SlideOnRightWall()
        {
            SpawnWall(Player.PlayerRigidbody.position.x + WallTouchOffset);
            Input.LeftStick = Vector2.right;
            yield return WaitForWallSlide();
        }

        /// <summary>Kayma CM9'dan beri NormalState'in bayrağı (W11), ayrı durum değil.</summary>
        protected IEnumerator WaitForWallSlide()
        {
            float deadline = Time.unscaledTime + Timeout;
            while (!Player.IsWallSliding && Time.unscaledTime < deadline)
                yield return null;

            Assert.IsTrue(Player.IsWallSliding, $"Duvarda kaymaya baslanmadi; durum {Player.CurrentState.GetType().Name}");
        }

        protected IEnumerator TouchLaunchPad()
        {
            var clone = SpawnLaunchPad(Player.PlayerRigidbody.position);
            Teleport(LaunchPadTouchPoint(clone));

            yield return WaitFixedSteps(3);
        }

        /// <summary>Pedin algılama kutusunun merkezi: oyuncu buradayken pad fırlatır.</summary>
        protected static Vector2 LaunchPadTouchPoint(LaunchPad pad)
        {
            var offset = typeof(LaunchPad).GetField("detectionOffset", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(offset, "LaunchPad.detectionOffset alani bulunamadi");
            return pad.transform.TransformPoint((Vector2)offset.GetValue(pad));
        }

        /// <summary>Düz (yukarı bakan) bir pad'i verilen yere kopyalar; TearDown siler.</summary>
        protected LaunchPad SpawnLaunchPad(Vector2 position)
        {
            LaunchPad source = null;
            // Hep ayni ped (oda 13'un tek, duz pedi): sahnedeki ucgen/daire pedler kopyalaninca oyuncuyu firlatmiyor
            // ve FindObjectsByType sirasi belirsiz.
            foreach (var pad in Object.FindObjectsByType<LaunchPad>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (pad.transform.root.name != "RoomNew-13") continue;
                source = pad;
                break;
            }
            Assert.IsNotNull(source, "NewScene'de oda 13'un LaunchPad'i bulunamadi");

            var clone = Object.Instantiate(source, position, Quaternion.identity);
            _spawned.Add(clone.gameObject);
            clone.gameObject.SetActive(true);
            Physics2D.SyncTransforms();
            return clone;
        }

        // ---- Geometri ----

        /// <summary>Ust yuzeyi verilen yukseklikte olan genis zemin.</summary>
        protected GameObject SpawnFloor(float topY)
        {
            return SpawnBox("Floor", new Vector2(Player.PlayerRigidbody.position.x, topY - 0.5f), new Vector2(60f, 1f), 0f);
        }

        /// <summary>Alt yuzeyi verilen yukseklikte olan genis tavan (SpawnFloor'un aynasi).</summary>
        protected GameObject SpawnCeiling(float bottomY)
        {
            return SpawnBox("Ceiling", new Vector2(Player.PlayerRigidbody.position.x, bottomY + 0.5f), new Vector2(60f, 1f), 0f);
        }

        /// <summary>Sol yuzeyi verilen x'te olan dik duvar.</summary>
        protected GameObject SpawnWall(float leftX, float topY = float.NaN)
        {
            float y = Player.PlayerRigidbody.position.y;
            float top = float.IsNaN(topY) ? y + 30f : topY;
            float height = top - (y - 30f);
            return SpawnBox("Wall", new Vector2(leftX + 1f, top - height / 2f), new Vector2(2f, height), 0f);
        }

        /// <summary>Alt ucu verilen yukseklikte olan, yukari uzanan dik duvar (SpawnWall'un aynasi; ters yercekimi kenari).</summary>
        protected GameObject SpawnWallHanging(float leftX, float bottomY)
        {
            const float height = 60f;
            return SpawnBox("Wall", new Vector2(leftX + 1f, bottomY + height / 2f), new Vector2(2f, height), 0f);
        }

        protected GameObject SpawnBox(string name, Vector2 center, Vector2 size, float rotationZ)
        {
            var go = new GameObject(name) { layer = GroundLayer };
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, rotationZ));
            go.AddComponent<BoxCollider2D>().size = size;
            _spawned.Add(go);
            Physics2D.SyncTransforms();
            return go;
        }

        /// <summary>Testin kendi kurdugu objeyi TearDown'da silinecekler listesine ekler.</summary>
        protected void Track(GameObject go) => _spawned.Add(go);

        protected GameObject SpawnNode(Vector2 position)
        {
            var go = new GameObject("Node") { layer = GrappleLayer };
            go.transform.position = position;
            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.3f;
            collider.isTrigger = true;
            _spawned.Add(go);
            Physics2D.SyncTransforms();
            return go;
        }

        protected static void SetField(object target, string name, object value)
        {
            var f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, name);
            f.SetValue(target, value);
        }

        protected sealed class FakeInput : IInputReader
        {
            public Vector2 LeftStick { get; set; }
            public Vector2 RightStick { get; set; }
            public bool IsLeftTriggerHeld { get; set; }
            public bool IsRightTriggerHeld { get; set; }
            public bool IsJumpPressed { get; set; }
            public bool IsJumpHeld { get; set; }
            public bool IsDashPressed { get; set; }
            public bool IsLeftBumperHeld { get; set; }
            public bool IsRightBumperHeld { get; set; }

            public void Clear()
            {
                LeftStick = RightStick = Vector2.zero;
                IsLeftTriggerHeld = IsRightTriggerHeld = false;
                IsJumpPressed = IsJumpHeld = IsDashPressed = false;
                IsLeftBumperHeld = IsRightBumperHeld = false;
            }
        }
    }
}
