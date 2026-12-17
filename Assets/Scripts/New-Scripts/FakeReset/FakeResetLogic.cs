using System;

namespace New_Scripts.FakeReset
{
    /// <summary>Sahte sıfırlama şakasının evresi.</summary>
    public enum FakeResetPhase
    {
        /// <summary>Sayaç odasında ölümler sayılıyor.</summary>
        Counting,
        /// <summary>Sayı 0'a indi, oyuncu sahte odaya atıldı; şaka henüz açığa çıkmadı.</summary>
        Triggered,
        /// <summary>Şaka açığa çıktı; sayaç donar, bir daha tetiklenmez.</summary>
        Revealed
    }

    /// <summary>
    /// Sahte sıfırlama durum makinesi: Counting → Triggered → Revealed (docs/systems/fake-reset.md).
    /// Unity'ye bağlı değil, EditMode'da sınanır.
    /// </summary>
    public class FakeResetLogic
    {
        public const int MinStartCount = 1;

        public int StartCount { get; }
        public int Remaining { get; private set; }
        public FakeResetPhase Phase { get; private set; }

        public FakeResetLogic(int startCount)
        {
            StartCount = Math.Max(MinStartCount, startCount);
            Remaining = StartCount;
            Phase = FakeResetPhase.Counting;
        }

        /// <summary>
        /// Bir ölümü işler. Yalnız Counting evresinde sayar. Sayıyı 0'a indiren ölümde true döner
        /// (çağıran oyuncuyu sahte odaya alır); diğer her durumda false.
        /// </summary>
        public bool OnDeath()
        {
            if (Phase != FakeResetPhase.Counting) return false;

            Remaining--;
            if (Remaining > 0) return false;

            Remaining = 0;
            Phase = FakeResetPhase.Triggered;
            return true;
        }

        /// <summary>Şakayı açığa çıkarır. Yalnız Triggered'dan geçer; true: evre değişti.</summary>
        public bool Reveal()
        {
            if (Phase != FakeResetPhase.Triggered) return false;
            Phase = FakeResetPhase.Revealed;
            return true;
        }
    }
}
