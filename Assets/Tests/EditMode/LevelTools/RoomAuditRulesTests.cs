using System.Collections.Generic;
using New_Scripts.Editor;
using New_Scripts.LevelChange;
using NUnit.Framework;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

namespace RockTheGame.Tests
{
    public class RoomAuditRulesTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _created) Object.DestroyImmediate(go);
            _created.Clear();
        }

        private GameObject Make(string name, Vector2 position = default)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            _created.Add(go);
            return go;
        }

        // ---- AnahtarBağsız ----

        [TestCase(0, 0, true)]
        [TestCase(3, 1, true)]
        [TestCase(3, 0, false)]
        public void KeyBinding_EmptyMissingOrNoDoor_Caught(int keys, int missing, bool hasDoor)
        {
            Assert.That(RoomAuditRules.KeyBindingProblem(keys, missing, hasDoor), Is.Not.Null);
        }

        [Test]
        public void KeyBinding_KeysAndDoorSet_NoWarning()
        {
            Assert.That(RoomAuditRules.KeyBindingProblem(3, 0, true), Is.Null);
        }

        // ---- OlayKopuk ----

        private Room RoomWithEvent()
        {
            var room = Make("room").AddComponent<Room>();
            room.OnRoomEntered = new UnityEvent();
            return room;
        }

        [Test]
        public void BrokenCalls_DestroyedTarget_Caught()
        {
            Room room = RoomWithEvent();
            GameObject target = Make("target");
            UnityEventTools.AddBoolPersistentListener(room.OnRoomEntered, target.SetActive, true);
            Object.DestroyImmediate(target);

            Assert.That(RoomAuditRules.BrokenCalls(room, "OnRoomEntered"), Has.Count.EqualTo(1));
        }

        [Test]
        public void BrokenCalls_MissingMethod_Caught()
        {
            Room room = RoomWithEvent();
            UnityEventTools.AddBoolPersistentListener(room.OnRoomEntered, Make("target").SetActive, true);
            var serialized = new UnityEditor.SerializedObject(room);
            serialized.FindProperty("OnRoomEntered.m_PersistentCalls.m_Calls.Array.data[0].m_MethodName").stringValue = "YokBöyleMetot";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(RoomAuditRules.BrokenCalls(room, "OnRoomEntered"), Has.Count.EqualTo(1));
        }

        [Test]
        public void BrokenCalls_ValidCalls_NoWarning()
        {
            Room room = RoomWithEvent();
            GameObject target = Make("target");
            UnityEventTools.AddBoolPersistentListener(room.OnRoomEntered, target.SetActive, true);
            UnityEventTools.AddVoidPersistentListener(room.OnRoomEntered, room.Sleep);
            UnityEventTools.AddStringPersistentListener(room.OnRoomEntered, target.SendMessage, "x");

            Assert.That(RoomAuditRules.BrokenCalls(room, "OnRoomEntered"), Is.Empty);
        }

        // ---- DinamikDışı ----

        [Test]
        public void OutsideDynamicContent_StrategyOutside_Caught()
        {
            var names = RoomAuditRules.OutsideDynamicContent(true, new[] { ("içeride", true), ("dışarıda", false) });
            Assert.That(names, Is.EqualTo(new[] { "dışarıda" }));
        }

        [Test]
        public void OutsideDynamicContent_AllInsideOrNotAssigned_NoWarning()
        {
            Assert.That(RoomAuditRules.OutsideDynamicContent(true, new[] { ("içeride", true) }), Is.Empty);
            Assert.That(RoomAuditRules.OutsideDynamicContent(false, new[] { ("dışarıda", false) }), Is.Empty);
        }

        // ---- CheckpointTehlikede ----

        private static readonly Vector2[] Square = { new Vector2(0, 0), new Vector2(4, 0), new Vector2(4, 4), new Vector2(0, 4) };

        private static bool InHazard(float x, float y, params HazardArea[] areas) =>
            RoomAuditRules.InHazard(new Vector2(x, y), areas);

        [Test]
        public void InHazard_FilledPolygonCircleAndThickLine_Caught()
        {
            Assert.That(InHazard(2, 2, new HazardArea(new[] { Square }, 0f, true)), "çokgen içi");
            Assert.That(InHazard(1, 0, new HazardArea(new[] { new[] { Vector2.zero } }, 1.25f, false)), "daire");
            Assert.That(InHazard(5, 0.5f, new HazardArea(new[] { new[] { Vector2.zero, new Vector2(10, 0) } }, 0.8f, false)), "kalın çizgi");
        }

        [Test]
        public void InHazard_Outside_NoWarning()
        {
            Assert.That(InHazard(5, 2, new HazardArea(new[] { Square }, 0f, true)), Is.False, "çokgen dışı");
            Assert.That(InHazard(2, 0, new HazardArea(new[] { new[] { Vector2.zero } }, 1.25f, false)), Is.False, "daire dışı");
            // Dolu olmayan yol (SpikePath halkası): içi tehlike değil.
            Assert.That(InHazard(2, 2, new HazardArea(new[] { Square }, 0.3f, false)), Is.False, "halkanın içi");
        }

        [Test]
        public void InHazard_HoleInOutline_NoWarning()
        {
            var hole = new[] { new Vector2(1, 1), new Vector2(3, 1), new Vector2(3, 3), new Vector2(1, 3) };
            var ring = new HazardArea(new[] { Square, hole }, 0f, true);
            Assert.That(InHazard(2, 2, ring), Is.False);
            Assert.That(InHazard(0.5f, 2, ring), Is.True);
        }

        [Test]
        public void HazardAreas_BoxAndCircleColliders_WorldSpace()
        {
            var box = Make("box", new Vector2(5000, 5000)).AddComponent<BoxCollider2D>();
            box.size = new Vector2(4, 2);
            var circle = Make("circle", new Vector2(5100, 5000)).AddComponent<CircleCollider2D>();
            circle.radius = 2f;
            Physics2D.SyncTransforms();

            var areas = new List<HazardArea>();
            RoomAuditRules.AddHazardAreas(box, areas);
            RoomAuditRules.AddHazardAreas(circle, areas);

            Assert.That(RoomAuditRules.InHazard(new Vector2(5001.5f, 5000.5f), areas), "kutu içi");
            Assert.That(RoomAuditRules.InHazard(new Vector2(5101.5f, 5000f), areas), "daire içi");
            Assert.That(RoomAuditRules.InHazard(new Vector2(5003f, 5000f), areas), Is.False);
            Assert.That(RoomAuditRules.InHazard(new Vector2(1.5f, 0.5f), areas), Is.False, "yerel koordinat sızmamalı");
        }

        [Test]
        public void HazardAreas_OutlineComposite_InteriorIsHazard()
        {
            // Diken tilemap'leri gibi: Outlines bileşik collider yalnız dış çizgi verir.
            GameObject root = Make("composite", new Vector2(6000, 6000));
            root.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var composite = root.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Outlines;
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(6, 6);
            box.compositeOperation = Collider2D.CompositeOperation.Merge;
            composite.GenerateGeometry();
            Physics2D.SyncTransforms();

            var areas = new List<HazardArea>();
            RoomAuditRules.AddHazardAreas(composite, areas);

            Assert.That(RoomAuditRules.InHazard(new Vector2(6000, 6000), areas), "içi");
            Assert.That(RoomAuditRules.InHazard(new Vector2(6004, 6000), areas), Is.False);
        }

        // ---- NodeDışarıda ----

        private static readonly RoomShape LRoom = new RoomShape(1, new[] { new Rect(0, 0, 10, 10), new Rect(10, 0, 10, 4) });

        [Test]
        public void NodesOutside_NodeBeyondShape_Caught()
        {
            var names = RoomAuditRules.NodesOutside(LRoom, new[] { ("içeride", new Vector2(5, 5)), ("dışarıda", new Vector2(15, 8)) });
            Assert.That(names, Is.EqualTo(new[] { "dışarıda" }));
        }

        [Test]
        public void NodesOutside_NodeInExtraArea_NoWarning()
        {
            Assert.That(RoomAuditRules.NodesOutside(LRoom, new[] { ("ek alanda", new Vector2(15, 2)) }), Is.Empty);
        }
    }
}
