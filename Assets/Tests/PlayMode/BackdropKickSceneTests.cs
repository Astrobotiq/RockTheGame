using System.Collections;
using New_Scripts.Background;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RockTheGame.Tests.PlayMode
{
    /// <summary>Oda havasi ilk acilan sahnede degil, arka planli her sahne yuklemesinde dogar.</summary>
    public class BackdropKickSceneTests
    {
        [UnityTest]
        public IEnumerator LoadingBackdropScene_SpawnsExactlyOneKick()
        {
            // Oyundaki MainMenu gibi arka plansiz sahneden basla; onceki testler NewScene'i acik birakir.
            Scene previous = SceneManager.GetSceneByName("NewScene");
            if (previous.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("BackdropKickSceneTests"));
                yield return SceneManager.UnloadSceneAsync(previous);
            }
            Assert.IsNull(Object.FindFirstObjectByType<LevelBackdropStyle>(FindObjectsInactive.Include));

            for (int load = 0; load < 2; load++)
            {
                SceneManager.LoadScene("NewScene");
                yield return null;
                yield return null;

                Assert.AreEqual(1, Object.FindObjectsByType<BackdropKick>(FindObjectsSortMode.None).Length, "yukleme " + load);
                Assert.AreEqual(1f, Shader.GetGlobalFloat("_BackdropKickOn"), "yukleme " + load);
            }
        }
    }
}
