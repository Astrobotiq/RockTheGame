using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Sahnede kontur isteyen hayalet var mı. Hayalet konturu feature'ı (Assembly-CSharp) Multiplayer assembly'sini
    /// göremez; hayaletler burada kayıt olur, hayalet yokken maske ve tam ekran halka hiç çalışmaz.
    /// </summary>
    public static class GhostOutlineCasters
    {
        private static readonly List<GameObject> Casters = new List<GameObject>();

        public static void Register(GameObject ghost) => Casters.Add(ghost);

        public static bool Any
        {
            get
            {
                // Yok edilen hayaletler burada ayıklanır (EditMode'da OnDestroy çalışmaz).
                for (int i = Casters.Count - 1; i >= 0; i--)
                    if (Casters[i] == null) Casters.RemoveAt(i);
                return Casters.Count > 0;
            }
        }
    }
}
