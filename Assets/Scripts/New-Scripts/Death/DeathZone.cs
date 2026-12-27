using System;
using System.Collections.Generic;
using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Fiziksel tetikleyici alana giren IKillable arayüzüne sahip nesneleri tespit edip ölüm komutunu iletir.
    /// Killing, Kill()'den önce (girenin hızı ve konumu henüz sıfırlanmamışken), Killed ise sonra yayınlanır.
    /// Dinleyici hata atsa bile ölüm gerçekleşir.
    /// Aynı objede yönlü bir <see cref="IDirectionalHazard"/> varsa oyuncu, dikenden uzaklaştığı sürece yaşar.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DeathZone : MonoBehaviour
    {
        public event Action<Collider2D> Killing;
        public event Action<Collider2D> Killed;

        private readonly List<Vector2> _facings = new List<Vector2>();
        private IDirectionalHazard _hazard;

        private void Awake() => TryGetComponent(out _hazard);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out IKillable killableEntity)) return;

            // Yeni girişte hareket bilinmiyorsa öldürür.
            if (TryGetDirectional(other, out PlayerController player) &&
                TryJudge(other, player, out bool kills) && !kills) return;
            Die(other, killableEntity);
        }

        // Yalnız yönlü tehlike: bandın içinde yön değiştiren ya da duran oyuncu ölür. Hareket bilinmiyorsa karar ertelenir.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (TryGetDirectional(other, out PlayerController player) &&
                TryJudge(other, player, out bool kills) && kills &&
                other.TryGetComponent(out IKillable killableEntity))
                Die(other, killableEntity);
        }

        private bool TryGetDirectional(Collider2D other, out PlayerController player)
        {
            player = null;
            // Bileşen DeathZone'dan sonra eklenmiş olabilir.
            if (_hazard == null) TryGetComponent(out _hazard);
            return _hazard != null && _hazard.IsDirectional && other.TryGetComponent(out player) &&
                   player.Stats.DirectionalSpikes;
        }

        private bool TryJudge(Collider2D other, PlayerController player, out bool kills)
        {
            kills = false;
            if (!player.TryGetFixedStep(out Vector2 step) ||
                !_hazard.TryGetContact(other.bounds, _facings, out Vector2 hazardStep)) return false;
            kills = SpikeDirectionRule.Kills(step - hazardStep, _facings, Time.fixedDeltaTime, player.Stats.SpikeAwaySpeed);
            return true;
        }

        private void Die(Collider2D other, IKillable killableEntity)
        {
            // Birden çok bant (alt yol) aynı adımda bildirebilir: ölen oyuncu devre dışıdır.
            if (!other.gameObject.activeInHierarchy) return;
            if (other.TryGetComponent(out PlayerHealth health)) health.NoteKiller(transform);
            Bounds hit = other.bounds;
            try { Killing?.Invoke(other); }
            finally { killableEntity.Kill(); }
            Killed?.Invoke(other);
            SpikePaint.Show(transform, hit);
        }
    }
}
