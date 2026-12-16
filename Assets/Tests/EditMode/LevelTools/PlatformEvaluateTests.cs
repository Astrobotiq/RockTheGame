using System.Reflection;
using New_Scripts.Platform;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    /// <summary>
    /// Zaman kaydırıcı (OA19): önizleme ve oyun tek zaman eşlemesini kullanır. Edit modda Awake çalışmadığı için
    /// Transform'lu stratejilerin uçları sahneden okuduğu da burada denetlenir.
    /// </summary>
    public class PlatformEvaluateTests
    {
        private GameObject _platform;
        private GameObject _start;
        private GameObject _end;

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in new[] { _platform, _start, _end })
                if (go != null) Object.DestroyImmediate(go);
        }

        private PlatformController Create<T>(out T strategy) where T : MovementStrategy
        {
            _platform = new GameObject("Platform");
            _platform.transform.position = new Vector3(3f, 2f, 0f);
            _start = new GameObject("Start");
            _start.transform.position = new Vector3(1f, 1f, 0f);
            _end = new GameObject("End");
            _end.transform.position = new Vector3(9f, 5f, 0f);

            var controller = _platform.AddComponent<PlatformController>();
            strategy = _platform.AddComponent<T>();
            Set(controller, "movementStrategy", strategy);
            return controller;
        }

        private static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, $"{target.GetType().Name}.{field} alanı bulunamadı");
            info.SetValue(target, value);
        }

        private static void AssertSameAsStrategy(PlatformController controller, MovementStrategy strategy)
        {
            foreach (float t in new[] { 0f, 0.37f, 2.5f })
            {
                Assert.AreEqual(strategy.GetPositionAtTime(t), controller.EvaluatePosition(t), $"konum, t = {t}");
                Assert.AreEqual(strategy.GetRotationAtTime(t), controller.EvaluateRotation(t), $"açı, t = {t}");
            }
        }

        [Test]
        public void LinearPingPong_MatchesStrategy()
        {
            PlatformController controller = Create(out LinearPingPongStrategy strategy);
            Set(strategy, "endPoint", new Vector2(10f, 0f));
            Set(strategy, "period", 4f);

            AssertSameAsStrategy(controller, strategy);
        }

        [Test]
        public void SinePingPong_MatchesStrategy()
        {
            PlatformController controller = Create(out SinePingPongStrategy strategy);
            Set(strategy, "endPoint", new Vector2(10f, 0f));

            AssertSameAsStrategy(controller, strategy);
        }

        [Test]
        public void TransformPingPong_MatchesStrategy_AndReadsTransformsInEditMode()
        {
            PlatformController controller = Create(out TransformPingPongStrategy strategy);
            Set(strategy, "startTransform", _start.transform);
            Set(strategy, "endTransform", _end.transform);
            Set(strategy, "period", 4f);

            AssertSameAsStrategy(controller, strategy);
            Assert.AreEqual(new Vector2(9f, 5f), controller.EvaluatePosition(2f));

            _end.transform.position = new Vector3(1f, 7f, 0f);
            Assert.AreEqual(new Vector2(1f, 7f), controller.EvaluatePosition(2f), "uç taşınınca önbellek bayatlamaz");
        }

        [Test]
        public void AcceleratingPingPong_MatchesStrategy()
        {
            PlatformController controller = Create(out AcceleratingPingPongStrategy strategy);
            Set(strategy, "startTransform", _start.transform);
            Set(strategy, "endTransform", _end.transform);

            AssertSameAsStrategy(controller, strategy);
            Assert.AreEqual(new Vector2(9f, 5f), controller.EvaluatePosition(2f));
        }

        [Test]
        public void Circular_MatchesStrategy_AndFollowsMovedPlatformInEditMode()
        {
            PlatformController controller = Create(out CircularMovementStrategy strategy);
            Set(strategy, "radius", 5f);
            Set(strategy, "period", 4f);
            Set(strategy, "keepUpright", false);

            AssertSameAsStrategy(controller, strategy);
            Assert.AreEqual(new Vector2(8f, 2f), controller.EvaluatePosition(0f));

            _platform.transform.position = new Vector3(20f, 2f, 0f);
            Assert.AreEqual(new Vector2(25f, 2f), controller.EvaluatePosition(0f), "merkez edit modda önbelleğe yazılmaz");
        }

        [Test]
        public void NoStrategy_StaysInPlace()
        {
            PlatformController controller = Create(out LinearPingPongStrategy strategy);
            Set(controller, "movementStrategy", null);

            Assert.AreEqual(new Vector2(3f, 2f), controller.EvaluatePosition(2.5f));
            Assert.IsNull(controller.EvaluateRotation(2.5f));
        }
    }
}
