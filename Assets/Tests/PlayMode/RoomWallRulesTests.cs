using System.Collections;
using New_Scripts.LevelChange;
using New_Scripts.Player.States;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Kapalı çıkış işareti (Wall): oyuncuyu durdurur ama tırmanılmaz. docs/oda-gecis-uygulama-plani.md → OG4.</summary>
    public class RoomWallRulesTests : PlayerRuleTestBase
    {
        private GameObject SpawnRoomWall(float leftX)
        {
            var go = new GameObject("RoomWallTest");
            go.transform.position = new Vector2(leftX + 1f, Player.PlayerRigidbody.position.y);
            go.AddComponent<BoxCollider2D>().size = new Vector2(2f, 60f);
            go.AddComponent<RoomExitMarker>().Configure(ExitMarkerMode.Wall);
            Physics2D.SyncTransforms();
            return go;
        }

        [UnityTest]
        public IEnumerator MarkerWall_PlayerCannotPass()
        {
            SpawnFloor(Player.PlayerRigidbody.position.y - 1f);
            yield return WaitForGround();

            float wallX = Player.PlayerRigidbody.position.x + 4f;
            var wall = SpawnRoomWall(wallX);
            Input.LeftStick = Vector2.right;
            yield return new WaitForSeconds(1.5f);

            float x = Player.PlayerRigidbody.position.x;
            Object.Destroy(wall);
            Assert.Less(x, wallX, "oyuncu görünmez duvarı geçmemeli");
            Assert.Greater(x, Origin.x + 1f, "ön koşul: oyuncu duvara doğru yürümüş olmalı");
        }

        [UnityTest]
        public IEnumerator MarkerWall_NotClimbable()
        {
            SpawnFloor(Player.PlayerRigidbody.position.y - 1f);
            yield return WaitForGround();

            var wall = SpawnRoomWall(Player.PlayerRigidbody.position.x + WallTouchOffset);
            Input.LeftStick = Vector2.right;
            Input.IsRightBumperHeld = true; // tırmanma tuşu
            yield return new WaitForSeconds(0.6f);

            var state = Player.CurrentState;
            bool touching = Player.IsTouchingRightWall;
            Object.Destroy(wall);
            Assert.IsNotInstanceOf<ClimbState>(state, "duvara tırmanılmamalı");
            Assert.IsFalse(Player.IsWallSliding, "duvara yapışılmamalı");
            Assert.IsFalse(touching, "duvar sensörü RoomWall'u görmemeli");
        }
    }
}
