using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace New_Scripts.Player
{
    /// <summary>
    /// Gamepad titreşimlerini (rumble/haptics) UniTask kullanarak yöneten Singleton sınıfı.
    /// Tek seferlik (One-Shot) ve sürekli (Continuous) titreşimleri destekler.
    /// </summary>
    public class HapticManager : MonoBehaviour
    {
        public static HapticManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private CancellationTokenSource _vibrationCts;
        private bool _isVibratingContinuous;
        private ContinuousRumbleProfile _continuousProfile;
        private readonly RumbleMixer _mixer = new RumbleMixer();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                ResetHaptics();
                Instance = null;
            }
        }

        private void OnDisable()
        {
            ResetHaptics();
        }

        private void OnApplicationQuit()
        {
            ResetHaptics();
        }

        /// <summary>
        /// Belirli bir süre boyunca gamepad'i titretir. Çalan titreşimleri kesmez: her motorda en güçlüsü kazanır
        /// (<see cref="RumbleMixer"/>). Zaman ölçeksizdir (unscaled): tutorial'ın zaman durması / yavaşlaması titreşimi
        /// dondurmaz, uzatmaz. Pause <see cref="ResetHaptics"/> ile hepsini keser.
        /// </summary>
        public void Vibrate(RumbleProfile profile)
        {
            if (profile.duration <= 0f) return;
            _mixer.Add(profile);
            if (_vibrationCts != null) return; // Sürücü zaten çalışıyor, yeni profil birleşir.

            _vibrationCts = new CancellationTokenSource();
            DriveAsync(_vibrationCts.Token).Forget();
        }

        private async UniTaskVoid DriveAsync(CancellationToken token)
        {
            try
            {
                float dt = 0f;
                while (true)
                {
                    float floorL = _isVibratingContinuous ? _continuousProfile.leftMotorSpeed : 0f;
                    float floorR = _isVibratingContinuous ? _continuousProfile.rightMotorSpeed : 0f;
                    // İlk örnek dt = 0: profilin başı (t = 0) hemen çalar.
                    _mixer.Sample(dt, floorL, floorR, out float left, out float right);
                    if (_mixer.ActiveCount == 0 && dt > 0f) break;
                    SetMotorSpeeds(left, right);

                    await UniTask.Yield(PlayerLoopTiming.Update, token);
                    dt = Time.unscaledDeltaTime;
                }

                // Tek seferlikler bitti: sürekli titreşim varsa ona dön, yoksa sıfırla.
                if (_isVibratingContinuous)
                    SetMotorSpeeds(_continuousProfile.leftMotorSpeed, _continuousProfile.rightMotorSpeed);
                else
                    Gamepad.current?.ResetHaptics();
            }
            catch (OperationCanceledException)
            {
                // ResetHaptics kesti.
            }
            finally
            {
                if (_vibrationCts != null && _vibrationCts.Token == token)
                {
                    _vibrationCts.Dispose();
                    _vibrationCts = null;
                }
            }
        }

        /// <summary>
        /// Sürekli bir titreşim başlatır (örn: kayma, tırmanma, sallanan zemin).
        /// </summary>
        public void StartContinuousVibration(ContinuousRumbleProfile profile)
        {
            _isVibratingContinuous = true;
            _continuousProfile = profile;

            // Eğer şu an tek seferlik yüksek öncelikli bir titreşim yoksa hemen uygula
            if (_vibrationCts == null)
            {
                SetMotorSpeeds(profile.leftMotorSpeed, profile.rightMotorSpeed);
            }
        }

        /// <summary>
        /// Sürekli titreşimi durdurur.
        /// </summary>
        public void StopContinuousVibration()
        {
            _isVibratingContinuous = false;
            _continuousProfile = default;

            // Eğer tek seferlik titreşim çalışmıyorsa hemen motorları kapat
            if (_vibrationCts == null)
            {
                ResetHaptics();
            }
        }

        /// <summary>
        /// Tüm titreşimleri anında keser ve sıfırlar.
        /// </summary>
        public void ResetHaptics()
        {
            CancelActiveVibration();
            _isVibratingContinuous = false;
            _continuousProfile = default;

            Gamepad.current?.ResetHaptics();
        }

        private void CancelActiveVibration()
        {
            _mixer.Clear();
            if (_vibrationCts != null)
            {
                _vibrationCts.Cancel();
                _vibrationCts.Dispose();
                _vibrationCts = null;
            }
        }

        private void SetMotorSpeeds(float leftMotorSpeed, float rightMotorSpeed)
        {
            Gamepad.current?.SetMotorSpeeds(leftMotorSpeed, rightMotorSpeed);
        }
    }
}
