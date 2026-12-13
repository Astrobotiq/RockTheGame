using System.Collections.Generic;
using New_Scripts.Editor;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class NodeRangeMathTests
    {
        [Test]
        public void LinksOnlyPairsWithinTwiceTheRadius()
        {
            var nodes = new List<Vector2> { new Vector2(0f, 0f), new Vector2(20f, 0f), new Vector2(55f, 0f) };

            CollectionAssert.AreEqual(new[] { (0, 1) }, NodeRangeMath.LinkedPairs(nodes, 15f));
        }

        [Test]
        public void PairExactlyTwiceTheRadiusApartIsLinked()
        {
            var nodes = new List<Vector2> { new Vector2(0f, 0f), new Vector2(12f, 16f) };

            CollectionAssert.AreEqual(new[] { (0, 1) }, NodeRangeMath.LinkedPairs(nodes, 10f));
        }

        [Test]
        public void PairsComeInIndexOrder()
        {
            var nodes = new List<Vector2> { new Vector2(2f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f) };

            CollectionAssert.AreEqual(new[] { (0, 1), (0, 2), (1, 2) }, NodeRangeMath.LinkedPairs(nodes, 5f));
        }

        [Test]
        public void FewerThanTwoNodesGiveNoPairs()
        {
            Assert.IsEmpty(NodeRangeMath.LinkedPairs(new List<Vector2>(), 15f));
            Assert.IsEmpty(NodeRangeMath.LinkedPairs(new List<Vector2> { Vector2.zero }, 15f));
        }
    }
}
