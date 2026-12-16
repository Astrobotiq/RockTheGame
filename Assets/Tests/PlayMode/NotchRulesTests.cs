using System.Collections;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>
    /// docs/tek-kare-bosluk-plani.md: oyuncu tam boyundaki (1 karelik) boşluklara girmez.
    /// Zemin odalardaki gibi Outlines composite'tir; düz BoxCollider'la gömülme görünmez.
    /// </summary>
    public class NotchRulesTests : PlayerRuleTestBase
    {
        private static float Floor => Origin.y - 1f;
        private static float WallX => Origin.x + 2f;

        private float _maxX;
        private float _maxTop;
        private bool _overlapped;

        [UnityTest]
        public IEnumerator Walking_IntoOneTileNotch_StaysOutside()
        {
            SpawnNotchWall(0f, 1f);
            yield return WaitForGround();

            Input.LeftStick = Vector2.right;
            yield return Observe(50);

            AssertStayedOutOfWall();
        }

        [UnityTest]
        public IEnumerator Dashing_IntoOneTileNotch_StaysOutside()
        {
            SpawnNotchWall(0.2f, 1f);
            yield return WaitForGround();

            Input.LeftStick = Vector2.right;
            Input.IsDashPressed = true;
            ApplyInputNow();
            Input.IsDashPressed = false;
            Assert.IsInstanceOf<DashState>(Player.CurrentState, "Dash başlamadı");
            yield return WaitForHitStopEnd();
            Input.LeftStick = Vector2.zero;
            yield return Observe(50);

            AssertStayedOutOfWall();
        }

        [UnityTest]
        public IEnumerator Jumping_NearOneTileChimney_StaysOutside()
        {
            float cx = Origin.x;
            float ceiling = Floor + 2.5f;
            SpawnChimney(cx, ceiling);
            Teleport(new Vector2(cx + 0.2f, Origin.y));
            yield return WaitForGround();

            Input.IsJumpHeld = true;
            yield return PressJump();
            yield return Observe(50);

            Assert.GreaterOrEqual(_maxTop, ceiling - 0.1f, "Zıplama tavana ulaşmadı, senaryo boşa");
            Assert.LessOrEqual(_maxTop, ceiling + 0.01f, $"Oyuncu bacaya girdi: üst kenar tavandan {_maxTop - ceiling} yukarıda");
            Assert.IsFalse(_overlapped, "Oyuncu kutusu zeminle çakıştı");
        }

        [UnityTest]
        public IEnumerator Walking_IntoTwoTileNotch_GetsInside()
        {
            SpawnNotchWall(0f, 2f);
            yield return WaitForGround();

            Input.LeftStick = Vector2.right;
            yield return Observe(50);

            Assert.GreaterOrEqual(Player.PlayerRigidbody.position.x, WallX + 0.4f, "2 karelik girintiye girilemedi");
            Assert.IsFalse(_overlapped, "Oyuncu kutusu zeminle çakıştı");
        }

        /// <summary>Girinti ağzında tutunma: merkez ışını kenarı ıskalayıp girintinin arka duvarını görür.</summary>
        [UnityTest]
        public IEnumerator Grabbing_AtOneTileNotchLip_DoesNotSnapInside()
        {
            SpawnNotchWall(3f, 1f);
            Teleport(new Vector2(WallX - 0.52f, Floor + 3.45f));
            Input.IsRightBumperHeld = true;
            Player.TransitionToState(new ClimbState(Player, 1));

            yield return Observe(20);

            AssertStayedOutOfWall();
        }

        private void AssertStayedOutOfWall()
        {
            Assert.LessOrEqual(_maxX + 0.5f, WallX + 0.01f, $"Oyuncu duvar yüzeyini {_maxX + 0.5f - WallX} geçti");
            Assert.IsFalse(_overlapped, "Oyuncu kutusu zeminle çakıştı");
        }

        /// <summary>Her fizik adımından sonra en uç konumu ve zeminle çakışmayı kaydeder.</summary>
        private IEnumerator Observe(int steps)
        {
            var box = Player.GetComponent<BoxCollider2D>();
            _maxX = _maxTop = float.MinValue;
            _overlapped = false;
            for (int i = 0; i < steps; i++)
            {
                yield return new WaitForFixedUpdate();
                Vector2 center = Player.PlayerRigidbody.position + box.offset;
                _maxX = Mathf.Max(_maxX, center.x);
                _maxTop = Mathf.Max(_maxTop, center.y + box.size.y / 2f);
                if (Physics2D.OverlapBox(center, box.size - Vector2.one * 0.005f, 0f, 1 << GroundLayer) != null)
                    _overlapped = true;
            }
        }

        /// <summary>Zemin ve sağda, tabanı zeminden <paramref name="bottom"/> yukarıda 1 kare derin girintili duvar.</summary>
        private void SpawnNotchWall(float bottom, float height)
        {
            float notchTop = Floor + bottom + height;
            SpawnOutlinedBlocks(
                new Rect(Origin.x - 10f, Floor - 1f, 15f, 1f),
                // Parçalar birleşimde delik kalmasın diye üst üste biner.
                new Rect(WallX, Floor - 0.5f, 3f, bottom + 0.5f),
                new Rect(WallX + 1f, Floor - 0.5f, 2f, notchTop - Floor + 1f),
                new Rect(WallX, notchTop, 3f, 5f));
        }

        /// <summary>Zemin ve tavanda, ortası <paramref name="cx"/> olan 1 kare genişliğinde baca.</summary>
        private void SpawnChimney(float cx, float ceiling) => SpawnOutlinedBlocks(
            new Rect(cx - 10f, Floor - 1f, 20f, 1f),
            new Rect(cx - 5f, ceiling, 4.5f, 4f),
            new Rect(cx + 0.5f, ceiling, 4.5f, 4f),
            new Rect(cx - 1f, ceiling + 3f, 2f, 1f));

        private void SpawnOutlinedBlocks(params Rect[] blocks)
        {
            var root = new GameObject("OutlinedBlocks") { layer = GroundLayer };
            Track(root);
            root.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var composite = root.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Outlines;

            foreach (var block in blocks)
            {
                if (block.height <= 0f) continue;
                var child = new GameObject("Block") { layer = GroundLayer };
                child.transform.SetParent(root.transform);
                child.transform.position = block.center;
                var box = child.AddComponent<BoxCollider2D>();
                box.size = block.size;
                box.compositeOperation = Collider2D.CompositeOperation.Merge;
            }

            Physics2D.SyncTransforms();
        }
    }
}
