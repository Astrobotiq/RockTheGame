using System.Collections.Generic;
using New_Scripts.Death;
using New_Scripts.Player;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace New_Scripts.Editor
{
    /// <summary>İzin verisi: domain reload'dan sağ çıkar, diske yazılmaz (editör kapanınca gider).</summary>
    internal class AttemptTrailStore : ScriptableSingleton<AttemptTrailStore>
    {
        public string scenePath = "";
        public AttemptTrailBuffer buffer = new AttemptTrailBuffer();
    }

    /// <summary>
    /// Ölüm ve rota izi: Play sırasında oyuncunun konumunu kaydeder (her ölüm bir denemeyi kapatır), Play'den çıkınca
    /// son denemeleri Scene view'da çizer. Oyuncuyu yalnız okur, sahneye yazmaz. Belge: docs/systems/level-tools.md.
    /// </summary>
    [InitializeOnLoad]
    public static class AttemptTrail
    {
        private const string ShowKey = "RockTheGame.AttemptTrail.Show";
        private const double SearchSeconds = 0.5;
        private const float LineWidth = 6f;
        private const float CrossWidth = 8f;
        private const float CrossSize = 0.14f; // ekran ölçekli (HandleUtility.GetHandleSize katı)
        private const float CasingExtra = 3f;

        private static readonly Color Cobalt = new Color32(0x23, 0x43, 0xC8, 0xFF);
        // Kobalt, koyu arka plan shader'ı üstünde tek başına kayboluyor: altına açık bir kenar çizilir.
        private static readonly Color Casing = new Color32(0xF2, 0xEC, 0xDC, 0xFF);
        private static readonly List<Vector3> Line = new List<Vector3>();

        private static PlayerController _player;
        private static PlayerHealth _health;
        private static double _nextSearch;

        static AttemptTrail()
        {
            EditorApplication.update += Record;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            SceneView.duringSceneGui += Draw;
        }

        /// <summary>İz çizilsin mi (overlay düğmesi). Kayıt bundan bağımsız sürer.</summary>
        public static bool Show
        {
            get => SessionState.GetBool(ShowKey, true);
            set
            {
                SessionState.SetBool(ShowKey, value);
                SceneView.RepaintAll();
            }
        }

        public static AttemptTrailBuffer Buffer => AttemptTrailStore.instance.buffer;

        public static void Clear()
        {
            Buffer.Clear();
            SceneView.RepaintAll();
        }

        private static void Record()
        {
            // İlk karede LevelBootstrapper.Start oyuncuyu henüz doğuş noktasına taşımamış olabilir.
            if (!EditorApplication.isPlaying || Time.frameCount < 2) return;
            if (_player == null && !Bind()) return;
            // Ölüyken oyuncu kapalıdır; yeni deneme doğunca başlar.
            if (_player.gameObject.activeInHierarchy) Buffer.Add(_player.transform.position);
        }

        private static bool Bind()
        {
            if (EditorApplication.timeSinceStartup < _nextSearch) return false;
            _nextSearch = EditorApplication.timeSinceStartup + SearchSeconds;

            // Önceki oyuncu yok olduysa (sahne yeniden yüklendi) onun denemesi ölümsüz kapanır.
            Unbind();
            _player = Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (_player == null) return false;

            // Başka sahnenin izi bu sahnede yanlış yerde çizilirdi.
            string scene = SceneManager.GetActiveScene().path;
            if (AttemptTrailStore.instance.scenePath != scene)
            {
                Buffer.Clear();
                AttemptTrailStore.instance.scenePath = scene;
            }

            _health = _player.GetComponent<PlayerHealth>();
            if (_health != null) _health.OnDeath += OnDeath;
            return true;
        }

        private static void Unbind()
        {
            // Yok edilmiş objede de abonelik bırakılır (Unity'nin == null'u burada istenmiyor).
            if (!ReferenceEquals(_health, null)) _health.OnDeath -= OnDeath;
            _health = null;
            _player = null;
            Buffer.EndAttempt(null);
        }

        private static void OnDeath()
        {
            Vector2 point = _health.transform.position;
            Buffer.Add(point);
            Buffer.EndAttempt(point);
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingPlayMode) return;
            Unbind();
            _nextSearch = 0;
        }

        private static void Draw(SceneView view)
        {
            if (Event.current.type != EventType.Repaint || EditorApplication.isPlaying || !Show) return;
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
            AttemptTrailStore store = AttemptTrailStore.instance;
            if (store.scenePath != SceneManager.GetActiveScene().path) return;

            CompareFunction zTest = Handles.zTest;
            Color color = Handles.color;
            Handles.zTest = CompareFunction.Always;

            IReadOnlyList<AttemptTrailBuffer.Attempt> attempts = store.buffer.Attempts;
            for (int i = 0; i < attempts.Count; i++)
            {
                AttemptTrailBuffer.Attempt attempt = attempts[i];
                float alpha = AttemptTrailBuffer.Alpha(i, attempts.Count);

                Line.Clear();
                foreach (Vector2 p in attempt.points) Line.Add(p);
                if (Line.Count > 1) Stroke(alpha, LineWidth, Line.ToArray());

                if (attempt.died) DrawCross(alpha, attempt.deathPoint);
            }

            Handles.zTest = zTest;
            Handles.color = color;
        }

        internal static void Stroke(float alpha, float width, params Vector3[] points)
        {
            Handles.color = new Color(Casing.r, Casing.g, Casing.b, alpha);
            Handles.DrawAAPolyLine(width + CasingExtra, points);
            Handles.color = new Color(Cobalt.r, Cobalt.g, Cobalt.b, alpha);
            Handles.DrawAAPolyLine(width, points);
        }

        internal static void DrawCross(float alpha, Vector3 center)
        {
            float half = HandleUtility.GetHandleSize(center) * CrossSize;
            var a = new Vector3(half, half);
            var b = new Vector3(half, -half);
            Stroke(alpha, CrossWidth, center - a, center + a);
            Stroke(alpha, CrossWidth, center - b, center + b);
        }
    }

    /// <summary>"İzi göster" ve "Temizle".</summary>
    [Overlay(typeof(SceneView), "Deneme izi", true)]
    public class AttemptTrailOverlay : Overlay
    {
        public override VisualElement CreatePanelContent()
        {
            var root = new VisualElement { style = { width = 140 } };
            var show = new Toggle("İzi göster") { value = AttemptTrail.Show };
            show.RegisterValueChangedCallback(e => AttemptTrail.Show = e.newValue);
            root.Add(show);
            root.Add(new Button(AttemptTrail.Clear) { text = "Temizle" });
            return root;
        }
    }
}
