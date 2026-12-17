using System;
using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.FakeReset
{
    /// <summary>
    /// Sahte sıfırlamanın durumu (kalan sayı + evre). Ölümler arasında ve odalar arasında kalmalı, bu yüzden
    /// <c>IResettable</c> değil, ScriptableObject. Oyun her başladığında baştan başlar (kayıt dosyası yok).
    /// Mantık <see cref="FakeResetLogic"/>'te; burası yalnız sahibi ve olay yayıncısı.
    /// </summary>
    [CreateAssetMenu(menuName = "RockTheGame/Fake Reset State", fileName = "FakeResetState")]
    public class FakeResetStateSO : ScriptableObject
    {
        [Tooltip("Sayaç bu sayıdan 0'a iner. Tasarımcı ayarı (his ayarı değil).")]
        [SerializeField, Min(FakeResetLogic.MinStartCount)] private int startCount = 10;

        private static readonly List<FakeResetStateSO> Live = new List<FakeResetStateSO>();

        private FakeResetLogic _logic;

        /// <summary>Sayı ya da evre değişti (<see cref="ResetState"/> dahil).</summary>
        public event Action OnChanged;

        public int StartCount => startCount;
        public int Remaining => Logic.Remaining;
        public FakeResetPhase Phase => Logic.Phase;

        private FakeResetLogic Logic => _logic ??= new FakeResetLogic(startCount);

        private void OnEnable()
        {
            if (!Live.Contains(this)) Live.Add(this);
            _logic = null;
        }

        private void OnDisable() => Live.Remove(this);

        // Domain reload kapalıyken SO bellekte kalır; her oyun başında durum sıfırlanır.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAllOnPlay()
        {
            foreach (var state in Live)
                if (state != null) state._logic = null;
        }

        public void ResetState()
        {
            _logic = null;
            OnChanged?.Invoke();
        }

        /// <summary>Bir ölüm bildirir. true: sayıyı 0'a indiren ölüm, oyuncu sahte odaya alınmalı.</summary>
        public bool NotifyDeath()
        {
            bool triggered = Logic.OnDeath();
            OnChanged?.Invoke();
            return triggered;
        }

        /// <summary>Şakayı açığa çıkarır (şaka odasına girişte). true: evre değişti.</summary>
        public bool Reveal()
        {
            bool changed = Logic.Reveal();
            if (changed) OnChanged?.Invoke();
            return changed;
        }
    }
}
