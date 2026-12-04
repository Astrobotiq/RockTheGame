using System;
using New_Scripts.Death;
using UnityEngine;

namespace New_Scripts.Gravity
{
    /// <summary>
    /// Yerçekimi bölgesi: içindeki oyuncunun yönü bu bölgenin o anki yönüdür (<see cref="GravityZoneTracker"/>).
    /// Hıza dokunulmaz, yalnızca çekim yönü değişir. Node <see cref="Flip"/> ile çevirir; ölümde yazıldığı yöne döner.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class GravityZone : MonoBehaviour
    {
        [Tooltip("Bölgenin yazıldığı yön.")]
        [SerializeField] private GravityDirection direction = GravityDirection.Up;
        [Tooltip("İsteğe bağlı: yön değişince yayın yapılır (bölge görselleri).")]
        [SerializeField] private GravityDirectionEventChannelSO changedChannel;

        private bool _flipped;
        private PlayerHealth _playerHealth;

        public GravityDirection Current => _flipped ? direction.Opposite() : direction;

        public event Action<GravityZone> DirectionChanged;

        /// <summary>Yalnızca node çevirince (<see cref="Flip"/>) yayınlanır; ölüm sıfırlaması yayınlamaz. Kavanoz buna tepki verir.</summary>
        public event Action<GravityZone> Flipped;

        private void Awake() => GetComponent<BoxCollider2D>().isTrigger = true;

        // Collectible kalıbı (Start/OnDestroy): oda uyurken de ölümde sıfırlanır. Sıfırlama ölüm anında çalışır,
        // oyuncunun yönü ise respawn sonunda (OnEndRespawn → Recompute) okunduğu için sıra her zaman doğrudur.
        private void Start()
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            if (_playerHealth != null) _playerHealth.OnDeath += ResetToAuthored;
        }

        private void OnDestroy()
        {
            if (_playerHealth != null) _playerHealth.OnDeath -= ResetToAuthored;
        }

        /// <summary>Son çeviren node (<see cref="Flip"/>'e verilen kaynak); görsel dalgayı oradan başlatır. Ölümde sıfırlanır.</summary>
        public Transform LastFlipSource { get; private set; }

        public void Flip(Transform source = null)
        {
            LastFlipSource = source;
            _flipped = !_flipped;
            Notify();
            Flipped?.Invoke(this);
        }

        public void ResetToAuthored()
        {
            if (!_flipped) return;
            _flipped = false;
            LastFlipSource = null;
            Notify();
        }

        private void Notify()
        {
            DirectionChanged?.Invoke(this);
            if (changedChannel != null) changedChannel.Raise(this, Current);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();
            Gizmos.color = Current == GravityDirection.Up ? new Color(1f, 0.25f, 0.2f, 0.6f) : new Color(0.2f, 0.5f, 1f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.offset, box.size);
        }
#endif
    }
}
