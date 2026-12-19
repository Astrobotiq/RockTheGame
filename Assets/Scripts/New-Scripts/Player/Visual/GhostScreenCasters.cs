using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Sahnede açık hayalet ekranı var mı (docs/systems/ghost-screen.md). <see cref="GhostOutlineCasters"/> kalıbı:
    /// CRT tarafı (Assembly-CSharp) ekranı kuran assembly'yi göremez; ekran yokken iki ek geçiş hiç eklenmez.
    /// </summary>
    public static class GhostScreenCasters
    {
        private static readonly List<GameObject> Casters = new List<GameObject>();

        public static void Register(GameObject screen)
        {
            if (!Casters.Contains(screen)) Casters.Add(screen);
        }

        public static void Unregister(GameObject screen) => Casters.Remove(screen);

        public static bool Any
        {
            get
            {
                for (int i = Casters.Count - 1; i >= 0; i--)
                {
                    // Yok edilenler burada ayıklanır (EditMode'da OnDestroy çalışmaz).
                    if (Casters[i] == null) Casters.RemoveAt(i);
                    else if (Casters[i].activeInHierarchy) return true;
                }
                return false;
            }
        }
    }
}
