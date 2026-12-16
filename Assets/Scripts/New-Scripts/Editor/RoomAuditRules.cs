using System;
using System.Collections.Generic;
using New_Scripts.LevelChange;
using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using Object = UnityEngine.Object;

namespace New_Scripts.Editor
{
    /// <summary>Tehlikeli bir alanın dünya koordinatındaki sade şekli.</summary>
    public readonly struct HazardArea
    {
        /// <summary>Köşe dizileri. Tek noktalı dizi daire merkezidir.</summary>
        public readonly IReadOnlyList<Vector2[]> Paths;
        /// <summary>Yolların etrafındaki pay (daire yarıçapı, kenar kalınlığı).</summary>
        public readonly float Radius;
        /// <summary>Yolların içi de tehlike mi (çift-tek kuralı: iç içe iki yolun arası dolu).</summary>
        public readonly bool Filled;

        public HazardArea(IReadOnlyList<Vector2[]> paths, float radius, bool filled)
        {
            Paths = paths;
            Radius = radius;
            Filled = filled;
        }
    }

    /// <summary>
    /// Oda denetiminin içerik kuralları; sahneyi yalnız okur. Sahneden toplama
    /// <see cref="RoomGraphValidator.ValidateScene"/>'dedir. Belge: docs/systems/level-tools.md.
    /// </summary>
    public static class RoomAuditRules
    {
        /// <summary>Anahtar yöneticisi eksik bağlıysa açıklaması, sağlamsa null.</summary>
        public static string KeyBindingProblem(int keyCount, int missingKeys, bool hasDoor)
        {
            var problems = new List<string>();
            if (keyCount == 0) problems.Add("anahtar listesi boş");
            if (missingKeys > 0) problems.Add($"{missingKeys} anahtar satırı boş");
            if (!hasDoor) problems.Add("kapı atanmamış");
            return problems.Count == 0 ? null : string.Join(", ", problems);
        }

        /// <summary>
        /// UnityEvent alanındaki, hedefi boş ya da metodu bulunamayan kalıcı çağrılar. "Off" çağrılar sayılmaz.
        /// </summary>
        public static List<string> BrokenCalls(Object owner, string eventField)
        {
            var broken = new List<string>();
            SerializedProperty calls = new SerializedObject(owner).FindProperty(eventField + ".m_PersistentCalls.m_Calls");
            for (int i = 0; calls != null && i < calls.arraySize; i++)
            {
                SerializedProperty call = calls.GetArrayElementAtIndex(i);
                if (call.FindPropertyRelative("m_CallState").intValue == (int)UnityEventCallState.Off) continue;

                Object target = call.FindPropertyRelative("m_Target").objectReferenceValue;
                string method = call.FindPropertyRelative("m_MethodName").stringValue;
                if (target == null)
                    broken.Add($"{i + 1}. çağrının hedefi boş ({method})");
                else if (UnityEventBase.GetValidMethodInfo(target, method, ArgumentTypes(call)) == null)
                    broken.Add($"{i + 1}. çağrının metodu yok ({target.GetType().Name}.{method})");
            }
            return broken;
        }

        private static Type[] ArgumentTypes(SerializedProperty call)
        {
            switch ((PersistentListenerMode)call.FindPropertyRelative("m_Mode").intValue)
            {
                case PersistentListenerMode.Object:
                    string name = call.FindPropertyRelative("m_Arguments.m_ObjectArgumentAssemblyTypeName").stringValue;
                    return new[] { Type.GetType(name) ?? typeof(Object) };
                case PersistentListenerMode.Int: return new[] { typeof(int) };
                case PersistentListenerMode.Float: return new[] { typeof(float) };
                case PersistentListenerMode.String: return new[] { typeof(string) };
                case PersistentListenerMode.Bool: return new[] { typeof(bool) };
                default: return Type.EmptyTypes;
            }
        }

        /// <summary>DynamicContent dışında kalan hareketliler; DynamicContent atanmamışsa kural uygulanmaz.</summary>
        public static List<string> OutsideDynamicContent(bool hasDynamicContent,
            IReadOnlyList<(string name, bool under)> movers)
        {
            var outside = new List<string>();
            if (!hasDynamicContent) return outside;
            foreach (var (name, under) in movers)
                if (!under) outside.Add(name);
            return outside;
        }

        public static bool InHazard(Vector2 p, IReadOnlyList<HazardArea> areas)
        {
            foreach (HazardArea area in areas)
            {
                bool inside = false;
                foreach (Vector2[] path in area.Paths)
                    for (int i = 0, j = path.Length - 1; i < path.Length; j = i++)
                    {
                        Vector2 a = path[j], b = path[i];
                        // j → i kapanış parçası yalnız dolu yollarda gerçek kenardır.
                        if ((area.Filled || i > 0 || path.Length == 1) && area.Radius > 0f &&
                            DistanceToSegment(p, a, b) <= area.Radius) return true;
                        if (area.Filled && (a.y > p.y) != (b.y > p.y) &&
                            p.x < a.x + (p.y - a.y) / (b.y - a.y) * (b.x - a.x)) inside = !inside;
                    }
                if (inside) return true;
            }
            return false;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float sq = ab.sqrMagnitude;
            float t = sq > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / sq) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Collider'ın fizik şekillerini ekler. Kapalı ya da pasif collider'ın şekli yoktur.</summary>
        public static void AddHazardAreas(Collider2D collider, List<HazardArea> into)
        {
            // Şekli olmayan collider'da (bileşiğe katılan karo, pasif obje) GetShapes assert basar.
            if (collider.shapeCount == 0) return;
            var group = new PhysicsShapeGroup2D();
            int count = collider.GetShapes(group);
            // Köşeler gövdeye göre gelir.
            Matrix4x4 toWorld = group.localToWorldMatrix;
            // Outlines bileşik collider (diken tilemap'i) yalnız kenar verir ama içi de dikendir.
            var outline = collider is CompositeCollider2D composite &&
                          composite.geometryType == CompositeCollider2D.GeometryType.Outlines
                ? new List<Vector2[]>()
                : null;
            float outlineRadius = 0f;

            var vertices = new List<Vector2>();
            for (int i = 0; i < count; i++)
            {
                PhysicsShape2D shape = group.GetShape(i);
                group.GetShapeVertices(i, vertices);
                var path = new Vector2[vertices.Count];
                for (int v = 0; v < path.Length; v++) path[v] = toWorld.MultiplyPoint3x4(vertices[v]);

                if (outline != null)
                {
                    outline.Add(path);
                    outlineRadius = shape.radius;
                }
                else
                    into.Add(new HazardArea(new[] { path }, shape.radius,
                        shape.shapeType == PhysicsShapeType2D.Polygon));
            }

            if (outline != null && outline.Count > 0) into.Add(new HazardArea(outline, outlineRadius, true));
        }

        /// <summary>Odanın alanlarının (ek alanlar dahil) hiçbirinde olmayan node'lar.</summary>
        public static List<string> NodesOutside(RoomShape room, IReadOnlyList<(string name, Vector2 position)> nodes)
        {
            var outside = new List<string>();
            foreach (var (name, position) in nodes)
                if (!RoomGraph.Contains(room, position)) outside.Add(name);
            return outside;
        }
    }
}
