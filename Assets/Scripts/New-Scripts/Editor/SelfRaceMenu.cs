using New_Scripts.SelfRace;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>Editörde kayıt hayaleti dosyalarını temizler (oda 24'ü yeniden kaydetmeden oda 25'i hayaletsiz denemek için).</summary>
    public static class SelfRaceMenu
    {
        [MenuItem("Tools/Kendine Karşı Yarış/Kayıtları sil")]
        private static void DeleteRecordings()
        {
            var store = new SelfRaceStore();
            int count = store.DeleteAll();
            Debug.Log($"[SelfRace] {count} kayıt silindi ({store.Directory}).");
        }

        [MenuItem("Tools/Kendine Karşı Yarış/Kayıt klasörünü aç")]
        private static void OpenFolder()
        {
            var store = new SelfRaceStore();
            System.IO.Directory.CreateDirectory(store.Directory);
            EditorUtility.RevealInFinder(store.Directory);
        }
    }
}
