using System.Collections.Generic;
using DG.Tweening;
using New_Scripts.Audio;
using New_Scripts.Death;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;

namespace New_Scripts.Collectible
{
    /// <summary>
    /// Oyuncunun yerle temas etmeden (grounded olmadan) topladığı parça grubunu yönetir.
    /// Oyuncu yere basarsa parçalar kavisli bir şekilde (Bezier) eski yerlerine döner.
    /// Hepsi toplandığında ise oyuncunun üzerinde birleşip hedef altını aktif hale getirir.
    /// </summary>
    public class AirborneCoinShardManager : MonoBehaviour
    {
        [Header("Puzzle Settings")]
        [Tooltip("Sahnede toplanması gereken parça listesi.")]
        [SerializeField] private List<Collectible> shards = new();

        [Tooltip("Tüm parçalar toplandığında aktif olacak hedef altın.")]
        [SerializeField] private Collectible targetCoin;

        [Header("Follow Settings")]
        [Tooltip("Oyuncunun etrafında dönerken kullanılacak yarıçap.")]
        [SerializeField] private float orbitRadius = 1.2f;

        [Tooltip("Dönme hızı.")]
        [SerializeField] private float orbitSpeed = 4.0f;

        [Tooltip("Parçaların oyuncunun yörünge pozisyonuna süzülme yumuşaklığı.")]
        [SerializeField] private float followLerpSpeed = 8.0f;

        [Header("Flyback & Merge Settings")]
        [Tooltip("Yere basıldığında parçaların geri uçuş süresi.")]
        [SerializeField] private float flybackDuration = 0.6f;

        [Tooltip("Geri uçuş kavis yüksekliği.")]
        [SerializeField] private float arcHeight = 1.5f;

        [Tooltip("Uçuş kavisindeki rastgele sapma miktarı.")]
        [SerializeField] private float arcDeviation = 0.4f;


        [Header("Merge Flying Settings")]
        [Tooltip("Bütün parçalar toplandıktan sonra hedef coine uçuş süresi.")]
        [SerializeField] private float mergeFlyDuration = 0.8f;

        [Tooltip("Hedef coine uçuş kavis yüksekliği.")]
        [SerializeField] private float mergeArcHeight = 2.0f;

        [Tooltip("Hedef coine uçuş kavisindeki rastgele sapma miktarı.")]
        [SerializeField] private float mergeArcDeviation = 0.5f;

        [Tooltip("Hedef coine uçuşun hız/kolaylaştırma eğrisi (ease curve).")]
        [SerializeField] private AnimationCurve mergeEaseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Yıldız görseli")]
        [Tooltip("Birleşme 'şap' titreşimi.")]
        [SerializeField] private StarVibrationSettingsSO vibration;

        [Header("Ses")]
        [SerializeField] private AudioCuePlayEventChannelSO sfxPlayChannel;
        [Tooltip("Parça toplama notası; perdesi toplanma sırasıyla yükselir (parça prefab'ının kendi cue'su boş kalır).")]
        [SerializeField] private AudioCueSO pieceNoteCue;
        [Tooltip("Parçalar yuvaya oturunca 'şap'.")]
        [SerializeField] private AudioCueSO snapCue;
        [Tooltip("Bütün yıldız açılınca.")]
        [SerializeField] private AudioCueSO mergeCue;
        [Tooltip("Erken inişte parçalar geri uçarken.")]
        [SerializeField] private AudioCueSO flybackCue;

        private PlayerController player;
        private PlayerHealth playerHealth;
        private Dictionary<Collectible, Vector3> originalPositions = new();
        private List<Collectible> followingShards = new();
        private bool isAllCollected = false;
        private readonly Dictionary<Collectible, StickerShine> shines = new();
        private Dictionary<Collectible, Quaternion> originalRotations = new();
        private Tween mergeUnlock;
        private readonly Dictionary<Collectible, FoilTrail> trails = new();

        private void OnEnable()
        {
            foreach (var shard in shards)
            {
                if (shard != null)
                {
                    shard.OnCollected += HandleShardCollected;
                }
            }
        }

        private void OnDisable()
        {
            ClearTrails();
            foreach (var shard in shards)
            {
                if (shard != null)
                {
                    shard.OnCollected -= HandleShardCollected;
                }
            }
        }

        private void Start()
        {
            // Eğer hedef altın zaten toplanmış ve kaydedilmişse bulmacayı deaktif et
            if (targetCoin != null && (targetCoin.IsCollected || targetCoin.IsCommitted))
            {
                gameObject.SetActive(false);
                return;
            }

            // Orijinal konumları kaydet ve görsel gizleme ayarlarını yap
            foreach (var shard in shards)
            {
                if (shard != null)
                {
                    originalPositions[shard] = shard.transform.position;
                    originalRotations[shard] = shard.transform.rotation;
                    shard.HideVisualOnCollect = false; // Görselin anında kaybolmasını engelle
                }
            }

            if (targetCoin != null)
            {
                targetCoin.gameObject.SetActive(false);
            }

            AssignSlices();

            // Oyuncu referanslarını bul
            player = FindFirstObjectByType<PlayerController>();
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.OnDeath += HandlePlayerDeath;
            }
        }

        // Yıldız parça sayısı kadar dilime bölünür; shards sırası hangi parçanın nerede olduğunu seçer.
        private void AssignSlices()
        {
            if (shards.Count > StarSliceLayout.MaxPieces)
                Debug.LogWarning($"[{name}] {shards.Count} parça var; yıldız en çok {StarSliceLayout.MaxPieces} parçaya bölünür.", this);

            StarSlice[] layout = StarSliceLayout.Build(shards.Count);
            for (int i = 0; i < layout.Length; i++)
            {
                Collectible shard = shards[i];
                if (shard == null || shard.VisualObject == null) continue;
                if (!shard.VisualObject.TryGetComponent(out StickerShine shine)) continue;
                shine.SetSlice(layout[i]);
                shines[shard] = shine;
            }
        }

        private void OnDestroy()
        {
            if (playerHealth != null)
            {
                playerHealth.OnDeath -= HandlePlayerDeath;
            }
        }

        private void Update()
        {
            // Geri uçuş tween'i hit-stop'ta durmaz; iz de onunla aynı saatte ilerler.
            foreach (FoilTrail trail in trails.Values) trail.Tick(Time.deltaTime);

            if (isAllCollected || followingShards.Count == 0) return;

            // Oyuncu referansı kaybolduysa tekrar bulmayı dene
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController>();
                if (player == null) return;
            }

            // Eğer tüm parçalar toplandıysa
            if (followingShards.Count >= shards.Count)
            {
                // Yere bastığında birleşme tetiklenir
                if (player.IsGrounded)
                {
                    isAllCollected = true;
                    TriggerMergeAndUnlock();
                    return;
                }
            }
            else
            {
                // Tüm parçalar toplanmadıysa ve oyuncu yere bastıysa (grounded) toplanan parçaları geri gönder
                if (player.IsGrounded)
                {
                    TriggerFlyback();
                    return;
                }
            }

            // Parçaların oyuncunun etrafında yörüngede (orbit) dönmesini sağla
            OrbitFollowingShards();
        }

        private void HandleShardCollected(Collectible shard)
        {
            if (isAllCollected) return;

            if (shard != null && !followingShards.Contains(shard))
            {
                followingShards.Add(shard);
                PlayCue(pieceNoteCue, StarNoteMath.Pitch(followingShards.Count - 1));

                // Eğer tüm parçalar toplandıysa bulmaca tamamlandı
                if (followingShards.Count >= shards.Count)
                {
                    if (player == null)
                    {
                        player = FindFirstObjectByType<PlayerController>();
                    }
                    // Oyuncu zaten yere basıyorsa hemen birleşmeyi başlat
                    if (player != null && player.IsGrounded)
                    {
                        isAllCollected = true;
                        TriggerMergeAndUnlock();
                    }
                }
            }
        }

        private void OrbitFollowingShards()
        {
            int count = followingShards.Count;
            if (count == 0 || player == null) return;

            for (int i = 0; i < count; i++)
            {
                Collectible shard = followingShards[i];
                if (shard == null) continue;

                // Eşit açılarda yörünge pozisyonunu hesapla
                float angle = Time.time * orbitSpeed + (i * (360f / count) * Mathf.Deg2Rad);
                Vector3 orbitOffset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * orbitRadius;
                Vector3 targetPos = player.transform.position + orbitOffset;

                // Yumuşakça yörüngeye takip ettir
                shard.transform.position = Vector3.Lerp(shard.transform.position, targetPos, Time.deltaTime * followLerpSpeed);

                if (shines.TryGetValue(shard, out StickerShine shine) && !HitStopEvents.IsActive)
                    shard.transform.Rotate(0f, 0f, shine.Settings.orbitSpin * Time.deltaTime);
            }
        }

        private void TriggerFlyback()
        {
            // Liste üzerinde işlem yaparken listenin değişmesini engellemek için kopyala
            var shardsToReset = new List<Collectible>(followingShards);
            followingShards.Clear();
            PlayCue(flybackCue);

            foreach (var shard in shardsToReset)
            {
                if (shard == null) continue;

                shard.transform.DOKill(); // Olası diğer tween'leri durdur

                Vector3 p0 = shard.transform.position;
                Vector3 p2 = originalPositions.ContainsKey(shard) ? originalPositions[shard] : shard.transform.position;
                Vector3 mid = (p0 + p2) * 0.5f;

                // Bezier eğrisi için kavis yönü belirle (yukarı doğru + rastgele sapma)
                Vector3 perpendicular = Vector3.Cross(p2 - p0, Vector3.forward).normalized;
                Vector3 p1 = mid + (Vector3.up * arcHeight) + (perpendicular * Random.Range(-arcDeviation, arcDeviation));

                Quaternion r0 = shard.transform.rotation;
                Quaternion r2 = originalRotations.TryGetValue(shard, out Quaternion rest) ? rest : r0;

                PlayTrail(shard, p0, p1, p2);

                float t = 0f;
                DOTween.To(() => t, x =>
                {
                    t = x;
                    Vector3 m1 = Vector3.Lerp(p0, p1, t);
                    Vector3 m2 = Vector3.Lerp(p1, p2, t);
                    shard.transform.position = Vector3.Lerp(m1, m2, t);
                    shard.transform.rotation = Quaternion.Slerp(r0, r2, t);
                }, 1f, flybackDuration)
                .SetTarget(shard.transform)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    shard.ForceReset();
                });
            }
        }

        private void PlayTrail(Collectible shard, Vector3 from, Vector3 control, Vector3 to)
        {
            if (!shines.TryGetValue(shard, out StickerShine shine) || shine.Settings.trailMaterial == null) return;
            if (!trails.TryGetValue(shard, out FoilTrail trail))
                trails[shard] = trail = new FoilTrail(transform, shine.Settings.trailMaterial);
            trail.Begin(from, control, to, flybackDuration,
                shine.Settings.trailSize * shine.Settings.starRadius / CollectFxMath.StudioStarRadius, shine.Settings.trailLife);
        }

        private void ClearTrails()
        {
            foreach (FoilTrail trail in trails.Values) trail.Clear();
        }

        private void TriggerMergeAndUnlock()
        {
            var shardsToMerge = new List<Collectible>(followingShards);
            followingShards.Clear();

            // Birleşme görselin merkezine: yıldız kökten biraz aşağıda durur (toplama alanı değişmesin diye).
            Vector3 targetMergePos = targetCoin == null ? transform.position
                : (targetCoin.VisualObject != null ? targetCoin.VisualObject.transform.position : targetCoin.transform.position);

            foreach (var shard in shardsToMerge)
            {
                if (shard == null) continue;

                shard.transform.DOKill();

                // Her parça tam yıldız boyunda bir silüet: hepsi hedefin merkezine uçar, dolu dilimler yıldızı tamamlar.
                Quaternion r2 = targetCoin != null ? targetCoin.transform.rotation : Quaternion.identity;
                if (shines.TryGetValue(shard, out StickerShine shine))
                    shine.IsFrozen = true; // süzülme merkezden kaydırmasın

                Vector3 p0 = shard.transform.position;
                Vector3 p2 = targetMergePos;
                Quaternion r0 = shard.transform.rotation;
                Vector3 mid = (p0 + p2) * 0.5f;

                // Bezier eğrisi için kavis yönü belirle (yukarı doğru + rastgele sapma)
                Vector3 perpendicular = Vector3.Cross(p2 - p0, Vector3.forward).normalized;
                Vector3 p1 = mid + (Vector3.up * mergeArcHeight) + (perpendicular * Random.Range(-mergeArcDeviation, mergeArcDeviation));

                float t = 0f;
                Tween flight = DOTween.To(() => t, x =>
                {
                    t = x;
                    Vector3 m1 = Vector3.Lerp(p0, p1, t);
                    Vector3 m2 = Vector3.Lerp(p1, p2, t);
                    shard.transform.position = Vector3.Lerp(m1, m2, t);
                    shard.transform.rotation = Quaternion.Slerp(r0, r2, t);
                }, 1f, mergeFlyDuration)
                .SetTarget(shard.transform)
                .SetEase(mergeEaseCurve);

                // Varırken silüet solar; geriye dolu dilimler kalır.
                if (shine != null)
                    flight.OnUpdate(() => shine.GhostFade =
                        StarMergeMath.GhostFade(flight.ElapsedPercentage(), shine.Settings.ghostFadePortion));

                flight.OnComplete(() =>
                {
                    if (shines.TryGetValue(shard, out StickerShine placed)) placed.Snap();
                });
            }

            float snap = 0f, sweep = 0f;
            foreach (var shine in shines.Values)
            {
                snap = shine.Settings.snapDuration;
                sweep = shine.Settings.mergeSweep;
                break;
            }

            // Parçalar yuvaya oturunca "şap", sonra aynı karede parçalar kapanır ve bütün yıldız açılır.
            mergeUnlock = DOTween.Sequence()
                .AppendInterval(mergeFlyDuration)
                .AppendCallback(() =>
                {
                    if (vibration != null) FairyVibrationSettingsSO.Play(vibration.mergeSnap);
                    PlayCue(snapCue);
                })
                .AppendInterval(snap)
                .AppendCallback(() =>
                {
                    foreach (var shard in shardsToMerge)
                        if (shard != null) shard.gameObject.SetActive(false);

                    if (targetCoin == null) return;
                    PlayCue(mergeCue);
                    targetCoin.gameObject.SetActive(true);
                    if (targetCoin.VisualObject != null && targetCoin.VisualObject.TryGetComponent(out StickerShine star))
                    {
                        star.PlayBurst(sweep);
                        star.Swell();
                    }
                });
        }

        private void PlayCue(AudioCueSO cue, float pitch = 1f)
        {
            if (sfxPlayChannel == null || cue == null) return;
            AudioCuePlayParams parameters = AudioCuePlayParams.Default; // 2D: kamera uzaklığı sesi kısmasın
            parameters.PitchMultiplier = pitch;
            sfxPlayChannel.RaisePlayEvent(cue, parameters);
        }

        private void HandlePlayerDeath()
        {
            // Eğer bulmaca tamamlanmadıysa veya tamamlanıp henüz kaydedilmediyse sıfırla
            if (targetCoin == null || !targetCoin.IsCommitted)
            {
                isAllCollected = false;
                followingShards.Clear();
                ClearTrails();
                mergeUnlock?.Kill(); // ölüm birleşme sırasında gelirse hedef sonradan açılmasın

                foreach (var shard in shards)
                {
                    if (shard != null)
                    {
                        shard.transform.DOKill();
                        shard.gameObject.SetActive(true);
                        shard.ForceReset();
                        if (shines.TryGetValue(shard, out StickerShine shine))
                        {
                            // Birleşme ortasında ölümde görsel kapanmaz, OnEnable çalışmaz: elle geri al.
                            shine.IsFrozen = false;
                            shine.GhostFade = 1f;
                        }

                        if (originalPositions.ContainsKey(shard))
                        {
                            shard.transform.position = originalPositions[shard];
                            shard.transform.rotation = originalRotations[shard];
                        }
                    }
                }

                if (targetCoin != null)
                {
                    targetCoin.gameObject.SetActive(false);
                }
            }
        }
    }
}
