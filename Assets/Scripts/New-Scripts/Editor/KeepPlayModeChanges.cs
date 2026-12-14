using System;
using System.Collections.Generic;
using System.Linq;
using New_Scripts.Death;
using New_Scripts.Platform;
using New_Scripts.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace New_Scripts.Editor
{
    /// <summary>Tutulan değerler: Play'den çıkışta (ve domain reload'da) sağ çıkar, diske yazılmaz.</summary>
    internal class KeptPlayChanges : ScriptableSingleton<KeptPlayChanges>
    {
        [Serializable]
        public class Entry
        {
            public string id;
            public string type;
            public string label;
            public string json;
        }

        public List<Entry> entries = new List<Entry>();
    }

    /// <summary>
    /// Play'deki değişikliği sakla: seçilen objenin Transform'u ve izin listesindeki bileşenleri Play'de anlık
    /// görüntülenir, Play'den çıkınca tek Undo adımıyla edit moddaki objeye yazılır. Sahne kaydedilmez.
    /// Belge: docs/systems/level-tools.md.
    /// </summary>
    [InitializeOnLoad]
    public static class KeepPlayModeChanges
    {
        private const string Title = "Play değişikliğini tut";
        private const string Prefix = "[Play değişikliği] ";
        private const string MainMenu = "Rock The Game/Oda araçları/" + Title;
        private const string HierarchyMenu = "GameObject/Rock The Game/Oda araçları/" + Title;
        private const string InspectorMenu = "CONTEXT/Component/" + Title;

        public struct Snapshot
        {
            public Component component;
            public string json;
        }

        static KeepPlayModeChanges()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        /// <summary>Çalışma anı durumu taşımayan, Play'den geri yazılabilecek bileşenler.</summary>
        public static bool IsAllowed(Type type) =>
            type == typeof(Transform)
            || typeof(MovementStrategy).IsAssignableFrom(type)
            || typeof(PlatformController).IsAssignableFrom(type)
            || typeof(SpikePath).IsAssignableFrom(type)
            || typeof(CameraOverrideZone).IsAssignableFrom(type);

        /// <summary>Objenin (çocukları değil) izinli bileşenlerinin şu anki serileştirilmiş değerleri.</summary>
        public static List<Snapshot> Capture(GameObject go)
        {
            var snapshots = new List<Snapshot>();
            foreach (Component component in go.GetComponents<Component>())
                if (component != null && IsAllowed(component.GetType()))
                    snapshots.Add(new Snapshot { component = component, json = EditorJsonUtility.ToJson(component) });
            return snapshots;
        }

        /// <summary>Görüntüleri tek Undo adımıyla yazar; değeri değişen obje sayısını döndürür. Kaydetmez.</summary>
        public static int Apply(IReadOnlyList<Snapshot> held)
        {
            var changed = new HashSet<GameObject>();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Title);

            foreach (Snapshot snapshot in held)
            {
                Component component = snapshot.component;
                if (component == null || EditorJsonUtility.ToJson(component) == snapshot.json) continue;

                Undo.RecordObject(component, Title);
                Overwrite(component, snapshot.json);
                // Yalnız override kaydı: prefab'a Apply kullanıcının.
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                EditorUtility.SetDirty(component);
                if (component is SpikePath spikes && spikes.isActiveAndEnabled) spikes.Rebuild();
                if (!EditorSceneManager.IsPreviewScene(component.gameObject.scene))
                    EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
                changed.Add(component.gameObject);
            }

            Undo.CollapseUndoOperations(group);
            Undo.IncrementCurrentGroup();
            return changed.Count;
        }

        /// <summary>
        /// Play'de tutulan kimlik edit moddaki bu objenin mi. Play sahnesi prefab bağlantısını taşımaz: prefab
        /// örneğindeki obje orada (hedef XOR prefab) kimliğiyle, prefab alanı 0 olarak görünür.
        /// </summary>
        public static bool SameObject(ulong editObject, ulong editPrefab, ulong heldObject, ulong heldPrefab)
        {
            if (editObject == heldObject && editPrefab == heldPrefab) return true;
            return heldPrefab == 0 && ((editObject ^ editPrefab) & 0x7fffffffffffffffUL) == heldObject;
        }

        /// <summary>
        /// JSON sahne objesine referansı yazamıyor (instanceID 0 çıkıyor): referanslar edit moddaki hâlinde
        /// bırakılır. Asset referansları Play'deki değeri alır.
        /// </summary>
        private static void Overwrite(Component component, string json)
        {
            var references = new List<(string path, Object value)>();
            SerializedProperty property = new SerializedObject(component).GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                    references.Add((property.propertyPath, property.objectReferenceValue));

            EditorJsonUtility.FromJsonOverwrite(json, component);

            var serialized = new SerializedObject(component);
            foreach ((string path, Object before) in references)
            {
                SerializedProperty now = serialized.FindProperty(path);
                if (now == null || now.objectReferenceValue == before) continue;
                Object value = now.objectReferenceValue;
                bool fromAsset = value != null ? EditorUtility.IsPersistent(value)
                    : before != null && EditorUtility.IsPersistent(before);
                if (!fromAsset) now.objectReferenceValue = before;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Hold(GameObject go)
        {
            if (!EditorApplication.isPlaying || go == null) return;
            if (EditorUtility.IsPersistent(go) || PrefabStageUtility.GetPrefabStage(go) != null)
            {
                Debug.LogWarning($"{Prefix}'{go.name}' sahne objesi değil, atlandı.", go);
                return;
            }

            var entries = new List<KeptPlayChanges.Entry>();
            var names = new List<string>();
            foreach (Snapshot snapshot in Capture(go))
            {
                GlobalObjectId id = GlobalObjectId.GetGlobalObjectIdSlow(snapshot.component);
                if (id.targetObjectId == 0)
                {
                    Debug.LogWarning($"{Prefix}'{go.name}' Play'de yaratılmış (edit modda karşılığı yok), atlandı.", go);
                    return;
                }

                Type type = snapshot.component.GetType();
                names.Add(type.Name);
                entries.Add(new KeptPlayChanges.Entry
                {
                    id = id.ToString(),
                    type = type.AssemblyQualifiedName,
                    label = $"{go.name} / {type.Name}",
                    json = snapshot.json
                });
            }

            // Aynı obje yeniden tutulursa son değer geçerli.
            List<KeptPlayChanges.Entry> kept = KeptPlayChanges.instance.entries;
            kept.RemoveAll(old => entries.Any(e => e.id == old.id));
            kept.AddRange(entries);
            Debug.Log($"{Prefix}'{go.name}' tutuldu: {string.Join(", ", names)}. " +
                      "Play'den çıkınca uygulanacak.", go);
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) KeptPlayChanges.instance.entries.Clear();
            else if (change == PlayModeStateChange.EnteredEditMode) ApplyKept();
        }

        private static void ApplyKept()
        {
            List<KeptPlayChanges.Entry> kept = KeptPlayChanges.instance.entries;
            if (kept.Count == 0) return;

            var held = new List<Snapshot>();
            foreach (KeptPlayChanges.Entry entry in kept)
            {
                Component component = Resolve(entry);
                if (component != null) held.Add(new Snapshot { component = component, json = entry.json });
                else Debug.LogWarning($"{Prefix}{entry.label}: edit modda karşılığı bulunamadı (Play'de yaratılmış olabilir), atlandı.");
            }

            kept.Clear();
            int count = Apply(held);
            Debug.Log(count > 0
                ? $"{Prefix}{count} obje güncellendi, kaydetmeyi unutma."
                : $"{Prefix}Tutulan değerler sahnedekiyle aynı, bir şey değişmedi.");
        }

        private static Component Resolve(KeptPlayChanges.Entry entry)
        {
            Type type = Type.GetType(entry.type);
            if (type == null || !GlobalObjectId.TryParse(entry.id, out GlobalObjectId held)) return null;

            var direct = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(held) as Component;
            if (direct != null && direct.GetType() == type) return direct;

            foreach (Object candidate in Object.FindObjectsByType(type, FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                GlobalObjectId id = GlobalObjectId.GetGlobalObjectIdSlow(candidate);
                if (candidate.GetType() == type && id.assetGUID == held.assetGUID &&
                    SameObject(id.targetObjectId, id.targetPrefabId, held.targetObjectId, held.targetPrefabId))
                    return (Component)candidate;
            }

            return null;
        }

        [MenuItem(InspectorMenu)]
        private static void HoldFromInspector(MenuCommand command) => Hold(((Component)command.context).gameObject);

        [MenuItem(InspectorMenu, true)]
        private static bool CanHoldFromInspector(MenuCommand command) =>
            EditorApplication.isPlaying && command.context is Component component && IsAllowed(component.GetType());

        /// <summary>Hiyerarşi sağ tıkında obje başına bir kez (context dolu), üst menüde seçimin tamamı.</summary>
        [MenuItem(MainMenu)]
        [MenuItem(HierarchyMenu, false, 49)]
        private static void HoldFromMenu(MenuCommand command)
        {
            if (command.context is GameObject go) Hold(go);
            else
                foreach (GameObject selected in Selection.gameObjects)
                    Hold(selected);
        }

        [MenuItem(MainMenu, true)]
        [MenuItem(HierarchyMenu, true)]
        private static bool CanHoldFromMenu() => EditorApplication.isPlaying && Selection.gameObjects.Length > 0;
    }
}
