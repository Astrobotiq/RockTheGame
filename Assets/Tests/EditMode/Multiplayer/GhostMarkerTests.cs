using NUnit.Framework;
using New_Scripts.Multiplayer.Ghost;
using UnityEngine;

namespace RockTheGame.Tests.Multiplayer
{
    /// <summary>KR7: kayıt hayaletinin kronometre işareti. Yalnız istenen hayalette olur, hayaletle açılıp kapanır, ters yerçekiminde baş tarafına geçer.</summary>
    public class GhostMarkerTests
    {
        private GameObject _source;
        private SpriteRenderer _body;
        private Animator _animator;
        private GhostView _ghost;
        private Texture2D _texture;

        [SetUp]
        public void SetUp()
        {
            _source = new GameObject("FakePlayer");
            var bodyGo = new GameObject("Animation");
            bodyGo.transform.SetParent(_source.transform, false);
            _body = bodyGo.AddComponent<SpriteRenderer>();
            _body.sortingLayerName = "Player";
            _body.sortingOrder = 5;
            _texture = new Texture2D(16, 16);
            _body.sprite = Sprite.Create(_texture, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0f), 16f); // 1 birimlik, ayak pivotlu
            _animator = bodyGo.AddComponent<Animator>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_ghost != null) Object.DestroyImmediate(_ghost.gameObject);
            for (var go = GameObject.Find("[MP Ghost Afterimages]"); go != null; go = GameObject.Find("[MP Ghost Afterimages]"))
                Object.DestroyImmediate(go);
            Object.DestroyImmediate(_source);
            Object.DestroyImmediate(_texture);
        }

        private GhostView Create(bool withMarker) =>
            _ghost = GhostView.CreateFrom(_body, _animator, role: GhostRole.Recording, withMarker: withMarker);

        [Test]
        public void CreateFrom_DefaultHasNoMarker_RivalUnchanged()
        {
            Create(false);
            Assert.IsNull(_ghost.Marker);
            Assert.IsNull(_ghost.transform.Find(GhostMarker.ObjectName));
        }

        [Test]
        public void CreateFrom_WithMarker_IsChildWithGhostSorting_HiddenUntilShown()
        {
            Create(true);
            Assert.IsNotNull(_ghost.Marker);
            Assert.AreEqual(_ghost.transform, _ghost.Marker.transform.parent);
            Assert.AreEqual(5 - GhostView.SortingOrderOffset, _ghost.Marker.Renderer.sortingOrder);
            Assert.AreEqual(_body.sortingLayerID, _ghost.Marker.Renderer.sortingLayerID);
            Assert.IsFalse(_ghost.Marker.Renderer.enabled);
        }

        [Test]
        public void MarkerFollowsGhostVisibility()
        {
            Create(true);
            _ghost.SetVisible(true);
            _ghost.Apply(new GhostPose { Position = Vector2.zero });
            _ghost.TickEffects(0.016f);
            Assert.IsTrue(_ghost.Marker.IsShown);
            Assert.IsTrue(_ghost.Marker.Renderer.enabled);

            _ghost.SetVisible(false);
            Assert.IsFalse(_ghost.Marker.IsShown);
            Assert.IsFalse(_ghost.Marker.Renderer.enabled);

            _ghost.SetVisible(true);
            _ghost.Apply(new GhostPose { Position = Vector2.zero, IsHidden = true }); // rakip/kayıt ölü: hayalet görünmez
            _ghost.TickEffects(0.016f);
            Assert.IsFalse(_ghost.Marker.Renderer.enabled);
        }

        [Test]
        public void Marker_GravityFlipped_MovesToHeadSideAndStaysUpright()
        {
            Create(true);
            _ghost.SetVisible(true);
            _ghost.Apply(new GhostPose { Position = new Vector2(2f, 3f) });
            _ghost.TickEffects(0.016f);
            Bounds ghostBody = _ghost.transform.Find("Visual/Body").GetComponent<SpriteRenderer>().bounds;
            Assert.Greater(_ghost.Marker.transform.position.y, ghostBody.max.y, "baş tepesinin üstünde");

            _ghost.Apply(new GhostPose { Position = new Vector2(2f, 3f), GravityFlipped = true });
            _ghost.TickEffects(0.016f);
            ghostBody = _ghost.transform.Find("Visual/Body").GetComponent<SpriteRenderer>().bounds;
            Assert.Less(_ghost.Marker.transform.position.y, ghostBody.min.y, "ters yerçekiminde başın altında");
            Assert.AreEqual(Quaternion.identity, _ghost.Marker.transform.rotation);
        }

        [Test]
        public void Math_BobIsOnePixelStep()
        {
            Assert.AreEqual(0, GhostMarkerMath.BobPixels(0.1f, 0.6f));
            Assert.AreEqual(1, GhostMarkerMath.BobPixels(0.7f, 0.6f));
            Assert.AreEqual(0, GhostMarkerMath.BobPixels(1.3f, 0.6f));
            Assert.AreEqual(0, GhostMarkerMath.BobPixels(5f, 0f));
        }

        [Test]
        public void Math_PopStartsSmallOvershootsAndSettlesAtOne()
        {
            Assert.AreEqual(0f, GhostMarkerMath.PopScale(0f, 0.22f));
            Assert.Greater(GhostMarkerMath.PopScale(0.1f, 0.22f), 1f);
            Assert.AreEqual(1f, GhostMarkerMath.PopScale(0.3f, 0.22f));
        }

        [Test]
        public void Math_PositionIsAboveOrBelowHead()
        {
            Vector2 up = GhostMarkerMath.Position(1f, 5f, false, 0.2f, 0.1f, 0.6f);
            Assert.AreEqual(5.3f, up.y, 1e-5f);
            Vector2 down = GhostMarkerMath.Position(1f, 5f, true, 0.2f, 0.1f, 0.6f);
            Assert.AreEqual(5f - 0.3f - 0.6f, down.y, 1e-5f);
        }

        [Test]
        public void Sprite_MatchesMockupGridSize()
        {
            Sprite sprite = GhostMarkerSprite.Build(Color.black, Color.white, Color.gray, 15f, out Texture2D texture);
            try
            {
                Assert.AreEqual(9, GhostMarkerSprite.GlyphColumns);
                Assert.AreEqual(10, GhostMarkerSprite.GlyphRows);
                Assert.AreEqual(12, texture.width);
                Assert.AreEqual(13, texture.height);
                Assert.AreEqual(FilterMode.Point, texture.filterMode);
            }
            finally { Object.DestroyImmediate(sprite); Object.DestroyImmediate(texture); }
        }
    }
}
