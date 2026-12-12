using System.Collections;
using New_Scripts.Audio;
using New_Scripts.LevelDesign;
using New_Scripts.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Vites kolu (docs/sallanma-vitesi-plani.md SV2): tutamağa dash'le değişir, dash'siz temas ve yatay dash değiştirmez.</summary>
    public class SwingGearLeverTests : PlayerRuleTestBase
    {
        private const string PrefabPath = "Assets/Prefab/New/LevelDesign/SwingGearLever.prefab";
        private const string SfxChannelPath = "Assets/Audio/SO/Play-StopEvents/SFX-Play.asset";
        private BoxCollider2D _handle;
        private Vector2 _center;

        private IEnumerator Build()
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
#else
            GameObject prefab = null;
#endif
            Assert.IsNotNull(prefab, "SwingGearLever prefab'ı bulunamadı");
            var lever = Object.Instantiate(prefab, Origin + new Vector2(8f, -3f), Quaternion.identity);
            Track(lever);
            _handle = lever.GetComponentInChildren<BoxCollider2D>();
            Physics2D.SyncTransforms();
            yield return WaitFixedSteps(2);
            _center = _handle.bounds.center;
        }

        private IEnumerator DashFrom(Vector2 offset, Vector2 stick)
        {
            yield return ResetPlayerAt(_center + offset);
            Player.Velocity = Vector2.zero;
            Input.LeftStick = stick;
            yield return PressDash();
            yield return WaitFixedSteps(25);
            Input.LeftStick = Vector2.zero;
        }

        private void SetGear(int level) { while (SwingGear.Level != level) SwingGear.Shift(level - SwingGear.Level); }

        [UnityTest]
        public IEnumerator DashDownFromAbove_LowersGear()
        {
            yield return Build();
            yield return DashFrom(new Vector2(0f, 1.8f), Vector2.down);
            Assert.AreEqual(3, SwingGear.Level);
        }

        [UnityTest]
        public IEnumerator DashUpFromBelow_RaisesGear()
        {
            SetGear(2);
            yield return Build();
            yield return DashFrom(new Vector2(0f, -1.8f), Vector2.up);
            Assert.AreEqual(3, SwingGear.Level);
        }

        [UnityTest]
        public IEnumerator HorizontalDash_Changes_Nothing()
        {
            SetGear(2);
            yield return Build();
            yield return DashFrom(new Vector2(-3f, 0f), Vector2.right);
            Assert.AreEqual(2, SwingGear.Level);
        }

        [UnityTest]
        public IEnumerator LandingOnTop_WithoutDash_Changes_Nothing()
        {
            SetGear(2);
            yield return Build();
            yield return ResetPlayerAt(_center + new Vector2(0f, 2.5f));
            yield return WaitFixedSteps(40);
            Assert.AreEqual(2, SwingGear.Level);
        }

        [UnityTest]
        public IEnumerator Gear1_DashUpFromFloorUnderHandle_RaisesGear()
        {
            SetGear(1);
            yield return Build();
            float floorTop = _handle.transform.root.position.y; // metronom yere oturur: kök = zemin
            Assert.Greater(_handle.bounds.min.y - floorTop, 1.2f, "vites 1'in altında oyuncuya yer kalmalı");
            yield return ResetPlayerAt(new Vector2(_center.x, floorTop + 0.5f));
            SpawnFloor(floorTop);
            yield return WaitForGround();
            Input.LeftStick = Vector2.up;
            yield return PressDash();
            yield return WaitFixedSteps(25);
            Input.LeftStick = Vector2.zero;
            Assert.AreEqual(2, SwingGear.Level);
        }

        [UnityTest]
        public IEnumerator Pendulum_Ticks_OnlyWhenPlayerIsNear()
        {
            AudioCuePlayEventChannelSO channel = null;
#if UNITY_EDITOR
            channel = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioCuePlayEventChannelSO>(SfxChannelPath);
#endif
            Assert.IsNotNull(channel, "SFX kanalı bulunamadı");
            int ticks = 0;
            System.Action<AudioCueSO, AudioCuePlayParams> count = (cue, _) => { if (cue.name == "SwingGear-Tick") ticks++; };
            channel.OnPlayRequested += count;
            try
            {
                yield return Build();
                SpawnFloor(_handle.transform.root.position.y);
                yield return ResetPlayerAt(_center + new Vector2(-3f, -6f));
                yield return new WaitForSeconds(1.5f); // vites 4: 1.24 sn'de iki uç
                Assert.GreaterOrEqual(ticks, 2, "yakında tik çalmalı");

                yield return ResetPlayerAt(_center + new Vector2(100f, 0f));
                yield return new WaitForSeconds(0.1f);
                ticks = 0;
                yield return new WaitForSeconds(1.5f);
                Assert.AreEqual(0, ticks, "uzakta tik çalmamalı");
            }
            finally
            {
                channel.OnPlayRequested -= count;
            }
        }

        [UnityTest]
        public IEnumerator Limits_Stop()
        {
            yield return Build();
            yield return DashFrom(new Vector2(0f, -1.8f), Vector2.up);
            Assert.AreEqual(4, SwingGear.Level, "vites 4'te yukarı dash değiştirmez");

            SetGear(1);
            yield return new WaitForSeconds(1f);
            _center = _handle.bounds.center;
            yield return DashFrom(new Vector2(0f, 1.8f), Vector2.down);
            Assert.AreEqual(1, SwingGear.Level, "vites 1'de aşağı dash değiştirmez");
        }
    }
}
