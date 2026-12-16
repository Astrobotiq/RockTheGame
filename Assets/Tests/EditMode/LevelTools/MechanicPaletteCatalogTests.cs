using System.Linq;
using New_Scripts.Editor;
using NUnit.Framework;
using UnityEngine;

namespace RockTheGame.Tests.LevelTools
{
    public class MechanicPaletteCatalogTests
    {
        private const string Root = "Assets/Prefab/New/";

        [Test]
        public void Group_UsesFirstFolderAfterRoot_InListedOrder()
        {
            var groups = MechanicPaletteCatalog.Group(new[]
            {
                Root + "Gravity/GravityZone.prefab",
                Root + "Platforms/JumpPad/LaunchPad.prefab",
                Root + "Node/Node-Normal.prefab",
                Root + "Death/HazardCore/HazardAcid_Circle.prefab",
                Root + "Platforms/MovingPlatform.prefab",
            });

            CollectionAssert.AreEqual(new[] { "Node", "Platforms", "Death", "Gravity" }, groups.Select(g => g.group).ToArray());
            CollectionAssert.AreEqual(
                new[] { Root + "Platforms/JumpPad/LaunchPad.prefab", Root + "Platforms/MovingPlatform.prefab" },
                groups[1].paths.ToArray());
        }

        [Test]
        public void Group_SkipsUnlistedFoldersRoomsMetaAndLooseFiles()
        {
            var groups = MechanicPaletteCatalog.Group(new[]
            {
                Root + "Room/RoomNew.prefab",
                Root + "Room/Test/RoomNew-AcidTest.prefab",
                Root + "VFX/FX_AcidFog.prefab",
                Root + "Ghost.prefab",
                Root + "Node/Node-Normal.prefab.meta",
                "Assets/Other/Node/Node-Normal.prefab",
            });

            Assert.IsEmpty(groups);
        }

        [Test]
        public void Group_PutsStampsInLastGroup_AndSkipsOtherLevelDesignPrefabs()
        {
            var groups = MechanicPaletteCatalog.Group(new[]
            {
                Root + "LevelDesign/Stamps/Zincir.prefab",
                Root + "LevelDesign/ReachProbe.prefab",
                Root + "Node/Node-Normal.prefab",
            });

            CollectionAssert.AreEqual(new[] { "Node", "Damgalar" }, groups.Select(g => g.group).ToArray());
            CollectionAssert.AreEqual(new[] { Root + "LevelDesign/Stamps/Zincir.prefab" }, groups[1].paths.ToArray());
        }

        [Test]
        public void Group_NamesBauhausGroups_IncludesSubfolders_BeforeStamps()
        {
            var groups = MechanicPaletteCatalog.Group(new[]
            {
                Root + "LevelDesign/Stamps/Zincir.prefab",
                Root + "Bauhaus/Background/Kemer/Kemer_Red.prefab",
                Root + "Bauhaus/Background/Daire/Daire_Blue.prefab",
                Root + "Bauhaus/Platform/Bauhaus_Kare_Ink.prefab",
                Root + "Gravity/GravityZone.prefab",
            });

            CollectionAssert.AreEqual(new[] { "Gravity", "Bauhaus blokları", "Bauhaus arka plan", "Damgalar" },
                groups.Select(g => g.group).ToArray());
            CollectionAssert.AreEqual(
                new[] { Root + "Bauhaus/Background/Daire/Daire_Blue.prefab", Root + "Bauhaus/Background/Kemer/Kemer_Red.prefab" },
                groups[2].paths.ToArray());
        }

        [Test]
        public void SnapToHalf_RoundsBothAxes()
        {
            Assert.AreEqual(new Vector2(1.5f, -0.5f), MechanicPaletteCatalog.SnapToHalf(new Vector2(1.26f, -0.74f)));
        }

        [Test]
        public void PushRecent_PutsNewestFirstWithoutDuplicates()
        {
            var recent = MechanicPaletteCatalog.PushRecent(new[] { "a", "b", "c" }, "b");

            CollectionAssert.AreEqual(new[] { "b", "a", "c" }, recent);
        }

        [Test]
        public void PushRecent_KeepsEight()
        {
            var recent = MechanicPaletteCatalog.PushRecent(new[] { "1", "2", "3", "4", "5", "6", "7", "8" }, "9");

            CollectionAssert.AreEqual(new[] { "9", "1", "2", "3", "4", "5", "6", "7" }, recent);
        }

        [Test]
        public void Matches_SearchesPrefabNameIgnoringCase()
        {
            const string path = Root + "Node/Node-Spiral.prefab";

            Assert.IsTrue(MechanicPaletteCatalog.Matches(path, "spiral"));
            Assert.IsTrue(MechanicPaletteCatalog.Matches(path, "  "));
            Assert.IsFalse(MechanicPaletteCatalog.Matches(path, "prefab"));
        }
    }
}
