using System.Collections.Generic;
using New_Scripts.Player.Nodes;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests
{
    public class NodeHaloLinkMathTests
    {
        private const float K = 0.6f;

        private static NodeHaloLinkMath.Halo Halo(int id, float x, float radius = 10f, int room = 1)
        {
            return new NodeHaloLinkMath.Halo { Id = id, Room = room, Centre = new Vector2(x, 0f), Radius = radius };
        }

        private static List<int> Select(NodeHaloLinkMath.Halo self, params NodeHaloLinkMath.Halo[] all)
        {
            var result = new int[NodeHaloLinkMath.MaxNeighbours];
            int count = NodeHaloLinkMath.SelectNeighbours(self, all, K, result);
            var ids = new List<int>();
            for (int i = 0; i < count; i++) ids.Add(all[result[i]].Id);
            return ids;
        }

        [Test]
        public void Select_IncludesOnlyHalosWithinRadiiPlusStickiness()
        {
            var self = Halo(1, 0f);
            Assert.That(Select(self, Halo(2, 20.5f), Halo(3, -20.7f)), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void Select_ExcludesItself()
        {
            var self = Halo(1, 0f);
            Assert.That(Select(self, self, Halo(2, 15f)), Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void Select_ExcludesOtherRooms()
        {
            var self = Halo(1, 0f);
            Assert.That(Select(self, Halo(2, 15f, room: 2)), Is.Empty);
        }

        [Test]
        public void Select_ExcludesConcentricHalo()
        {
            // Aynı merkezdeki ikinci halka (aynı node) birbirinin piksellerini silmesin.
            var self = Halo(1, 0f);
            Assert.That(Select(self, Halo(2, 0f, radius: 4f)), Is.Empty);
        }

        [Test]
        public void Select_KeepsTheFourNearestBySurfaceGap()
        {
            var self = Halo(1, 0f);
            var ids = Select(self, Halo(2, 18f), Halo(3, 12f), Halo(4, -16f), Halo(5, -19f), Halo(6, 14f));
            Assert.That(ids, Is.EqualTo(new[] { 3, 6, 4, 2 }));
        }

        [Test]
        public void Select_RanksABigHaloByItsEdgeNotItsCentre()
        {
            var self = Halo(1, 0f);
            var ids = Select(self, Halo(2, 12f, radius: 2f), Halo(3, 15f, radius: 10f));
            Assert.That(ids, Is.EqualTo(new[] { 3, 2 }));
        }
    }
}
