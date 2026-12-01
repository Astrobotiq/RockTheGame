using System.Collections.Generic;
using New_Scripts.Door;
using New_Scripts.Death;
using New_Scripts.Player.IFramePauseable;
using UnityEngine;

namespace New_Scripts.Collectible
{
    public enum KeyActionType
    {
        Open,
        Close,
        Toggle
    }

    /// <summary>
    /// Odadaki anahtar parçalarının toplanma durumunu izler ve hepsi toplandığında kapıya ilgili eylemi uygular.
    /// Oyuncu öldüğünde anahtarlar kaydedilmediyse kapıyı eski haline getirir.
    /// </summary>
    public class RoomKeyManager : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Bu kapıyı etkilemek için toplanması gereken anahtarlar.")]
        [SerializeField] private List<Collectible> keys = new();
        
        [Tooltip("Anahtarlar toplandığında tetiklenecek kapı.")]
        [SerializeField] private RoomDoor door;

        [Header("Settings")]
        [Tooltip("Anahtarlar toplandığında kapıya uygulanacak eylem.")]
        [SerializeField] private KeyActionType actionType = KeyActionType.Open;

        [Tooltip("Pena uçuş süresi buradan okunur; boşsa kapı son anahtarda hemen hareket eder.")]
        [SerializeField] private DoorVisualSettingsSO visualSettings;

        /// <summary>Bu kapıyı etkileyen anahtarlar (HUD sayacı okur).</summary>
        public IReadOnlyList<Collectible> Keys => keys;

        public RoomDoor Door => door;
        public KeyActionType ActionType => actionType;

        /// <summary>Son anahtar toplandı, pena kapıya uçuyor; eylem henüz uygulanmadı.</summary>
        public bool IsActionPending { get; private set; }

        private float pendingSeconds;

        private PlayerHealth playerHealth;
        private bool wasActionExecuted = false;
        private bool doorStateBeforeAction = false;

        private void OnEnable()
        {
            foreach (var key in keys)
            {
                if (key != null)
                {
                    key.OnCollected += HandleKeyCollected;
                }
            }
        }

        private void Update()
        {
            if (!IsActionPending || HitStopEvents.IsActive) return;

            // Ölçekli zaman: pause ve tutorial donmasında pena da bekler.
            pendingSeconds -= Time.deltaTime;
            if (pendingSeconds <= 0f) ApplyAction();
        }

        private void OnDisable()
        {
            // Uyuyan odada geri sayım ilerlemez; eylem kaybolmasın.
            if (IsActionPending) ApplyAction();

            foreach (var key in keys)
            {
                if (key != null)
                {
                    key.OnCollected -= HandleKeyCollected;
                }
            }
        }

        private void Start()
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.OnDeath += HandlePlayerDeath;
            }
        }

        private void OnDestroy()
        {
            if (playerHealth != null)
            {
                playerHealth.OnDeath -= HandlePlayerDeath;
            }
        }

        private void HandleKeyCollected(Collectible key)
        {
            int collectedCount = 0;
            foreach (var k in keys)
            {
                if (k != null && k.IsCollected)
                {
                    collectedCount++;
                }
            }

            if (collectedCount >= keys.Count && !wasActionExecuted && !IsActionPending && door != null)
            {
                pendingSeconds = visualSettings != null ? visualSettings.pickFlightSeconds : 0f;
                IsActionPending = true;
                if (pendingSeconds <= 0f) ApplyAction();
            }
        }

        private void ApplyAction()
        {
            IsActionPending = false;
            if (door == null) return;

            doorStateBeforeAction = door.IsOpen;
            wasActionExecuted = true;
            ExecuteDoorAction();
        }

        private bool AreAllKeysCommitted()
        {
            foreach (var k in keys)
            {
                if (k != null && (!k.IsCollected || !k.IsCommitted)) return false;
            }

            return true;
        }

        private void ExecuteDoorAction()
        {
            switch (actionType)
            {
                case KeyActionType.Open:
                    door.Open();
                    Debug.Log("Tüm anahtarlar toplandı, kapı açıldı!");
                    break;
                case KeyActionType.Close:
                    door.Close();
                    Debug.Log("Tüm anahtarlar toplandı, kapı kapatıldı!");
                    break;
                case KeyActionType.Toggle:
                    if (door.IsOpen)
                    {
                        door.Close();
                        Debug.Log("Tüm anahtarlar toplandı, kapı kapatıldı (Toggle)!");
                    }
                    else
                    {
                        door.Open();
                        Debug.Log("Tüm anahtarlar toplandı, kapı açıldı (Toggle)!");
                    }
                    break;
            }
        }

        /// <summary>
        /// Odaya "ilk kez giriliyormuş" gibi döner (multiplayer cezası): anahtarlar toplanmamış ve kalıcı değil,
        /// kapı <c>startOpen</c> durumunda. Ses çalmaz. Ölümdeki <see cref="HandlePlayerDeath"/>'ten farkı:
        /// kalıcı (committed) anahtarları da geri verir.
        /// </summary>
        public void ResetForRoomReentry()
        {
            IsActionPending = false;

            foreach (var key in keys)
            {
                if (key != null) key.ForceReset();
            }

            if (door != null) door.ResetToInitial();
            wasActionExecuted = false;
        }

        private void HandlePlayerDeath()
        {
            // Pena uçarken ölüm: anahtarlar kaydedildiyse eylem hemen uygulanır (yoksa kapı bir daha açılamaz),
            // kaydedilmediyse iptal.
            if (IsActionPending)
            {
                if (AreAllKeysCommitted()) ApplyAction();
                else IsActionPending = false;
            }

            // Eğer aksiyon çalışmışsa ama tüm anahtarlar henüz checkpoint ile kalıcı (committed) yapılmadıysa kapıyı eski haline döndür
            if (door != null && wasActionExecuted)
            {
                if (!AreAllKeysCommitted())
                {
                    if (doorStateBeforeAction)
                    {
                        door.Open();
                    }
                    else
                    {
                        door.Close();
                    }
                    Debug.Log("Oyuncu öldü ve anahtarlar checkpoint öncesi toplandığı için kapı eski durumuna getirildi.");
                }
            }

            wasActionExecuted = false;
        }
    }
}
