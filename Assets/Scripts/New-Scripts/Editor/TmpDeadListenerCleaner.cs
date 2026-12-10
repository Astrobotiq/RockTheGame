using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Unity'nin prefab birleştirmesi (ör. sahnede kopyası duran bir varyanttan tutorial yazısını silmek)
    /// sahnedeki TextMeshPro'ları OnDestroy çağırmadan yok ediyor. Bu yazıların TMPro_EventManager
    /// abonelikleri listede kalıyor; sonraki font yenilemesinde TMP her kare MissingReferenceException atıyor.
    /// Her prefab kopyası güncellendiğinde bu ölü abonelikleri listelerden çıkarır. Yalnızca editörde çalışır.
    /// </summary>
    [InitializeOnLoad]
    internal static class TmpDeadListenerCleaner
    {
        private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool _cleanQueued;

        static TmpDeadListenerCleaner()
        {
            PrefabUtility.prefabInstanceUpdated += OnPrefabInstanceUpdated;
        }

        private static void OnPrefabInstanceUpdated(UnityEngine.GameObject instance)
        {
            RemoveDeadListeners();

            // Birleştirme aynı karede birden çok kopyayı güncelleyebilir; bir kez de sonradan süpür.
            if (_cleanQueued) return;
            _cleanQueued = true;
            EditorApplication.delayCall += () =>
            {
                _cleanQueued = false;
                RemoveDeadListeners();
            };
        }

        /// <summary>Hedefi yok edilmiş TMP olay aboneliklerini siler, silinen sayıyı döndürür.</summary>
        internal static int RemoveDeadListeners()
        {
            int removed = 0;
            foreach (FieldInfo field in typeof(TMPro_EventManager).GetFields(BindingFlags.Static | BindingFlags.Public))
            {
                object fastAction = field.GetValue(null);
                if (fastAction == null) continue;

                FieldInfo delegatesField = fastAction.GetType().GetField("delegates", InstanceFields);
                MethodInfo removeMethod = fastAction.GetType().GetMethod("Remove");
                if (delegatesField == null || removeMethod == null) continue;

                var dead = new List<Delegate>();
                foreach (object item in (IEnumerable)delegatesField.GetValue(fastAction))
                {
                    var listener = (Delegate)item;
                    // Unity nesnesi yok edilmişse C# referansı durur ama == null true döner.
                    if (listener.Target is UnityEngine.Object target && target == null)
                        dead.Add(listener);
                }

                foreach (Delegate listener in dead)
                    removeMethod.Invoke(fastAction, new object[] { listener });
                removed += dead.Count;
            }
            return removed;
        }
    }
}
