using New_Scripts.Collectible;
using New_Scripts.Player;
using New_Scripts.Player.IFramePauseable;
using New_Scripts.Player.Nodes;
using UnityEngine;

namespace New_Scripts.Clockwork
{
    /// <summary>
    /// Saatin his katmanı (docs/saat-node-dalga-plani.md J1–J5); oynanışa, collider'a ve menzile dokunmaz.
    /// Her tikte kadran halkası nabız atar (J1) ve gövde hafifçe geri teper (J2). Kanca node'a tutununca sarkaç bir an büyük
    /// sallanır, tik bir kez yüksek ve tiz çalar, tik beklemeden bir dalga çıkar (J4). Bırakınca halka yine nabız atar (J5).
    /// J3 (menzilde parlama) dalganın kendisindedir (<see cref="ClockRangePulse"/>). Saatin kökünde durur:
    /// <see cref="PlayerController"/> tutulan node'a <c>GetComponentInParent</c> ile bakar.
    /// </summary>
    [RequireComponent(typeof(ClockRangePulse), typeof(ClockTickAudio))]
    public class ClockJuice : MonoBehaviour, IGrabReactive
    {
        [SerializeField] private ClockPulseSettingsSO settings;
        [SerializeField] private ClockPendulum pendulum;
        [Tooltip("Nabız atan kadran halkası (Node/Circle-BG).")]
        [SerializeField] private Transform dialRing;
        [Tooltip("Geri tepen gövde görseli (Visual); node bunun altında olmamalı.")]
        [SerializeField] private Transform body;

        private ClockRangePulse _pulse;
        private ClockTickAudio _tickAudio;
        private ClockDrop _drop;
        private Vector3 _ringBaseScale;
        private Vector3 _bodyBasePosition;
        private float _bumpAge = -1f;
        private Vector2 _recoil;
        private Vector2 _recoilVelocity;

        private void Awake()
        {
            _pulse = GetComponent<ClockRangePulse>();
            _tickAudio = GetComponent<ClockTickAudio>();
            _drop = GetComponent<ClockDrop>();
            _ringBaseScale = dialRing.localScale;
            _bodyBasePosition = body.localPosition;
        }

        private void OnEnable() => pendulum.Ticked += OnTicked;

        private void OnDisable()
        {
            pendulum.Ticked -= OnTicked;
            _bumpAge = -1f;
            _recoil = Vector2.zero;
            _recoilVelocity = Vector2.zero;
            dialRing.localScale = _ringBaseScale;
            body.localPosition = _bodyBasePosition;
        }

        private void OnTicked(int direction)
        {
            _bumpAge = 0f;
            _recoil = Vector2.down * settings.bodyRecoil;
            _recoilVelocity = Vector2.zero;
        }

        public void OnGrabbed(ActiveArm arm, Vector2 worldPoint)
        {
            if (!isActiveAndEnabled) return;
            pendulum.Swell(settings.grabSwingMultiplier, settings.grabSwingRise, settings.grabSwingDuration);
            _tickAudio.Play(settings.grabTickVolume, settings.grabTickPitch);
            _pulse.Emit();
            if (_drop != null) _drop.Ring();
        }

        public void OnReleased(ActiveArm arm)
        {
            if (isActiveAndEnabled) _bumpAge = 0f;
        }

        private void LateUpdate()
        {
            if (HitStopEvents.IsActive) return;

            if (_bumpAge >= 0f)
            {
                _bumpAge += Time.deltaTime;
                float t = _bumpAge / settings.dialPulseDuration;
                float scale = 1f + (settings.dialPulseScale - 1f) * ClockPulseMath.Bump(t);
                dialRing.localScale = new Vector3(_ringBaseScale.x * scale, _ringBaseScale.y * scale, _ringBaseScale.z);
                if (t >= 1f) _bumpAge = -1f;
            }

            FairyJuiceMath.Spring(ref _recoil, ref _recoilVelocity, Vector2.zero,
                settings.bodyStiffness, settings.bodyDamping, Time.deltaTime);
            body.localPosition = _bodyBasePosition + (Vector3)_recoil;
        }
    }
}
