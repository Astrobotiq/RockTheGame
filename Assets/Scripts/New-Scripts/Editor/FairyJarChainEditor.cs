using New_Scripts.Collectible;
using UnityEditor;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>
    /// Kavanoz zinciri için level tasarım araçları: "Tavana bağla" butonları ve Scene'de sürüklenebilir tavan uçları.
    /// Kavanozu taşıyınca zincir onu izler (bkz. <see cref="FairyJarChain"/>).
    /// </summary>
    [CustomEditor(typeof(FairyJarChain))]
    public class FairyJarChainEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var chain = (FairyJarChain)target;

            EditorGUILayout.Space(8);
            EditorGUILayout.HelpBox(
                chain.AutoAttach
                    ? "Otomatik: kavanozu taşıyınca zincir tavana kendiliğinden bağlanır."
                    : "Elle: tavan uçları sabit, kavanozu taşıyınca zincir onu izler. Scene'de turuncu noktaları sürükle.",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Tavana bağla: tek zincir", GUILayout.Height(26)))
                    Attach(chain, FairyJarChainLayout.Single);
                if (GUILayout.Button("Tavana bağla: V (iki zincir)", GUILayout.Height(26)))
                    Attach(chain, FairyJarChainLayout.V);
            }
        }

        private static void Attach(FairyJarChain chain, FairyJarChainLayout layout)
        {
            var line = chain.GetComponentInChildren<LineRenderer>(true);
            Undo.RecordObjects(line != null ? new Object[] { chain, line } : new Object[] { chain }, "Kavanozu tavana bağla");
            chain.Layout = layout;
            chain.AutoAttach = true;
            Physics2D.SyncTransforms();
            if (!chain.AttachToCeiling())
                Debug.LogWarning($"[FairyJarChain] {chain.name}: yukarıda tavan bulunamadı (maske, açı ya da mesafe); uçlar değişmedi.", chain);
        }

        private void OnSceneGUI()
        {
            var chain = (FairyJarChain)target;
            Vector2 jar = chain.AttachPoint;
            for (int i = 0; i < chain.AnchorCount; i++)
            {
                Vector2 anchor = chain.GetAnchorWorld(i);
                float size = HandleUtility.GetHandleSize(anchor) * 0.08f;
                Handles.color = new Color(1f, 0.55f, 0.1f);
                Handles.DrawDottedLine(anchor, jar, 3f);

                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.FreeMoveHandle(anchor, size, Vector3.zero, Handles.SphereHandleCap);
                if (EditorGUI.EndChangeCheck())
                {
                    var line = chain.GetComponentInChildren<LineRenderer>(true);
                    Undo.RecordObjects(line != null ? new Object[] { chain, line } : new Object[] { chain }, "Zincir ucunu taşı");
                    chain.SetAnchorWorld(i, moved);
                }
            }
        }
    }
}
