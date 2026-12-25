using New_Scripts.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace New_Scripts.Background
{
    /// <summary>
    /// Arka plan sekilleri yalniz oyuncu onlerinden gecince kipirdar (D16, efekt studyosu "Ruzgarla kipirdayan sekiller").
    /// Oyuncunun desen uzayinda gectigi sutunlara zaman ve yukseklik yazar; <c>BackgroundShapes.shader</c> her seklin
    /// sutununu okur. Sahneye eklenmez, oynanista kendisi dogar. Durunca hicbir sey yazmaz.
    /// </summary>
    public class BackdropKick : MonoBehaviour
    {
        public const int Columns = 512;
        public const float ColumnWidth = 0.5f;

        private const float MinSpeed = 2f;   // birim/sn (dunya); kamera kaymasi tek basina tetiklemesin
        private const float MaxStep = 5f;    // bundan buyuk kare adimi isinlanmadir
        private const float Never = -1000f;

        private static readonly int TexId = Shader.PropertyToID("_BackdropKickTex");
        private static readonly int OnId = Shader.PropertyToID("_BackdropKickOn");
        private static readonly int ParallaxId = Shader.PropertyToID("_Parallax");
        private static readonly int ScaleId = Shader.PropertyToID("_Scale");

        private readonly Color[] _data = new Color[Columns];
        private Texture2D _texture;
        private PlayerController _player;
        private Renderer _backdrop;
        private Vector2 _lastWorld;
        private float _lastLayerX;
        private bool _tracking;

        private static BackdropKick _instance;

        // AfterSceneLoad yalniz oyunun acildigi sahnede calisir (MainMenu); sonraki yuklemeler sceneLoaded'dan.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Watch()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Spawn();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Spawn();

        private static void Spawn()
        {
            if (_instance != null && _instance._backdrop != null) return;
            var style = FindFirstObjectByType<LevelBackdropStyle>(FindObjectsInactive.Include);
            if (style == null || !style.TryGetComponent(out Renderer backdrop)) return;
            var kick = new GameObject("BackdropKick").AddComponent<BackdropKick>();
            SceneManager.MoveGameObjectToScene(kick.gameObject, backdrop.gameObject.scene);
            kick._backdrop = backdrop;
            _instance = kick;
        }

        private void Awake()
        {
            _instance = this;
            _texture = new Texture2D(Columns, 1, TextureFormat.RGBAFloat, false, true)
                { name = "BackdropKick", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < Columns; i++) _data[i] = new Color(Never, 0f, 0f, 0f);
            _texture.SetPixels(_data);
            _texture.Apply(false);
            Shader.SetGlobalTexture(TexId, _texture);
            Shader.SetGlobalFloat(OnId, 1f);
        }

        private void OnDestroy()
        {
            // Yerine yenisi dogduysa onun acik degerini ezme.
            if (_instance == this) Shader.SetGlobalFloat(OnId, 0f);
            if (_texture != null) Destroy(_texture);
        }

        private void LateUpdate()
        {
            if (_backdrop == null || !_backdrop.enabled || _backdrop.sharedMaterial == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_player == null || !_player.isActiveAndEnabled) { _tracking = false; return; }

            Material material = _backdrop.sharedMaterial;
            if (!material.HasProperty(ParallaxId)) return;

            Vector2 world = _player.PlayerCollider.bounds.center;
            Vector2 layer = (world - (Vector2)cam.transform.position * material.GetFloat(ParallaxId)) /
                            Mathf.Max(material.GetFloat(ScaleId), 0.01f);

            float step = Vector2.Distance(world, _lastWorld);
            bool moving = _tracking && Time.deltaTime > 0f && step < MaxStep && step / Time.deltaTime >= MinSpeed;
            if (moving && Stamp(_data, _lastLayerX, layer.x, layer.y, Time.time))
            {
                _texture.SetPixels(_data);
                _texture.Apply(false);
            }

            _lastWorld = world;
            _lastLayerX = layer.x;
            _tracking = true;
        }

        public static int Column(float layerX) => Mathf.FloorToInt(layerX / ColumnWidth);

        /// <summary>Iki konum arasinda yeni girilen sutunlari damgalar; yeni sutun yoksa false.</summary>
        public static bool Stamp(Color[] data, float fromX, float toX, float y, float time)
        {
            int from = Column(fromX), to = Column(toX);
            if (from == to || Mathf.Abs(to - from) >= data.Length) return false;
            int dir = to > from ? 1 : -1;
            for (int c = from + dir; c != to + dir; c += dir)
                data[((c % data.Length) + data.Length) % data.Length] = new Color(time, y, 0f, 0f);
            return true;
        }
    }
}
