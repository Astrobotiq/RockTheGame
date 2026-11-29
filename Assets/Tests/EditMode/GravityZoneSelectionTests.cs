using New_Scripts.Gravity;
using NUnit.Framework;

namespace RockTheGame.Tests
{
    /// <summary>Yercekimi bolgesi onceligi: en son girilen ve hala icinde olunan kazanir (docs/yercekimi-alani-plani.md GF5).</summary>
    public class GravityZoneSelectionTests
    {
        private readonly object _a = new object();
        private readonly object _b = new object();
        private GravityZoneSelection<object> _selection;

        [SetUp]
        public void SetUp() => _selection = new GravityZoneSelection<object>();

        private object Active() => _selection.TryGetActive(out object zone) ? zone : null;

        [Test]
        public void Empty_HasNoActive() => Assert.IsFalse(_selection.TryGetActive(out _));

        [Test]
        public void LastEntered_Wins()
        {
            _selection.Enter(_a);
            _selection.Enter(_b);
            Assert.AreSame(_b, Active());
        }

        [Test]
        public void ExitLast_FallsBackToPrevious()
        {
            _selection.Enter(_a);
            _selection.Enter(_b);
            _selection.Exit(_b);
            Assert.AreSame(_a, Active());
        }

        [Test]
        public void ReEnter_MovesToTop()
        {
            _selection.Enter(_a);
            _selection.Enter(_b);
            _selection.Enter(_a);
            Assert.AreSame(_a, Active());
            Assert.AreEqual(2, _selection.Items.Count);
        }

        [Test]
        public void ExitUnknown_NoOp()
        {
            _selection.Enter(_a);
            _selection.Exit(_b);
            Assert.AreSame(_a, Active());
        }

        [Test]
        public void Clear_RemovesAll()
        {
            _selection.Enter(_a);
            _selection.Clear();
            Assert.IsFalse(_selection.TryGetActive(out _));
        }

        [Test]
        public void Direction_MapsToSign()
        {
            Assert.AreEqual(1, GravityDirection.Down.ToSign());
            Assert.AreEqual(-1, GravityDirection.Up.ToSign());
        }
    }
}
