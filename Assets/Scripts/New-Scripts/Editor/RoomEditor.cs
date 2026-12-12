using System.Linq;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Room inspector'ı: "Sıradaki boş kimlik" ve "Ek alan ekle" düğmeleri. Oda tek dikdörtgene sığmıyorsa (L biçimi, gizli köşe) ek kutular
    /// bir CompositeCollider2D'de birleşir ve roomBounds onu gösterir. Undo destekli.
    /// </summary>
    [CustomEditor(typeof(Room))]
    public class RoomEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space();
            if (GUILayout.Button(new GUIContent("Sıradaki boş kimlik",
                    "roomId = en büyük komşu kimliğinden sonraki ilk boş numara. Numara değişirse kayıtlı yarışlar bozulur.")))
                AssignNextFreeId((Room)target);
            if (GUILayout.Button("Ek alan ekle"))
                AddExtraArea((Room)target);
        }

        /// <summary>Odaya sahnedeki diğer odalarla çakışmayan sıradaki kimliği yazar. Undo destekli.</summary>
        public static int AssignNextFreeId(Room room)
        {
            var others = FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(r => r != room && r.gameObject.scene == room.gameObject.scene)
                .Select(r => r.Shape).ToList();
            int id = RoomGraph.SuggestId(room.Shape, others);

            var so = new SerializedObject(room);
            so.FindProperty("roomId").intValue = id;
            so.ApplyModifiedProperties();
            return id;
        }

        /// <summary>Odaya bir ek alan (çocuk BoxCollider2D) ekler; ilk çağrıda tek kutuyu composite yapısına çevirir.</summary>
        public static BoxCollider2D AddExtraArea(Room room)
        {
            var so = new SerializedObject(room);
            SerializedProperty boundsProp = so.FindProperty("roomBounds");
            var bounds = boundsProp.objectReferenceValue as Collider2D;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Odaya ek alan ekle");
            int group = Undo.GetCurrentGroup();

            // Mevcut kutu: tek BoxCollider2D ise composite yapısına çevir.
            CompositeCollider2D composite = bounds as CompositeCollider2D;
            if (composite == null)
            {
                var box = bounds as BoxCollider2D;
                if (box == null)
                {
                    Debug.LogWarning("Room: roomBounds bir BoxCollider2D değil, ek alan eklenemedi.", room);
                    return null;
                }

                GameObject host = box.gameObject;
                bool trigger = box.isTrigger;
                if (host.GetComponent<Rigidbody2D>() == null)
                {
                    var rb = Undo.AddComponent<Rigidbody2D>(host);
                    rb.bodyType = RigidbodyType2D.Static;
                }
                Undo.RecordObject(box, "Kutuyu composite yap");
                box.compositeOperation = Collider2D.CompositeOperation.Merge;
                composite = Undo.AddComponent<CompositeCollider2D>(host);
                composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
                composite.isTrigger = trigger;

                so.Update();
                boundsProp.objectReferenceValue = composite;
                so.ApplyModifiedProperties();
            }

            // Ek kutu: odanın kendi kutusunun hemen sağında başlangıç yeri; kullanıcı Scene'de boyutlandırır.
            var child = new GameObject("EkAlan");
            Undo.RegisterCreatedObjectUndo(child, "Ek alan");
            child.transform.SetParent(composite.transform, false);
            var area = child.AddComponent<BoxCollider2D>();
            var first = composite.GetComponent<BoxCollider2D>();
            area.size = first != null ? first.size * 0.5f : new Vector2(10f, 10f);
            area.offset = first != null ? first.offset + new Vector2((first.size.x + area.size.x) * 0.5f, 0f) : Vector2.zero;
            area.isTrigger = composite.isTrigger;
            area.compositeOperation = Collider2D.CompositeOperation.Merge;

            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = child;
            EditorUtility.SetDirty(room);
            return area;
        }
    }
}
