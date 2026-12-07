using UnityEngine;

namespace New_Scripts.Multiplayer.Trap
{
    public struct DashRecord
    {
        public int RoomId;
        public Vector2 Start;
        public Vector2 End;
    }

    /// <summary>
    /// Adım adım verilen dash durumundan tek bir dash'in başlangıç ve bitişini çıkarır; Unity döngüsü bilmez.
    /// </summary>
    public sealed class DashTrapTracker
    {
        private object _seen;
        private bool _tracking;
        private DashRecord _current;

        /// <param name="dash">O anki dash durumu nesnesi; dash yoksa null. Her dash yeni bir nesnedir.</param>
        /// <param name="interrupted">Konum artık dash'e ait değil (ölüm, ceza balonu): süren kayıt atılır.</param>
        /// <param name="armed">Tuzak hakkı var. Yalnız dash başlarken bakılır: dash ortasında kazanılan hak sonrakine kalır.</param>
        /// <returns>Bu adımda bir dash bittiyse true.</returns>
        public bool Step(object dash, Vector2 position, int roomId, bool interrupted, out DashRecord record, bool armed = true)
        {
            record = default;
            if (interrupted)
            {
                // Aynı nesne bir süre daha görülebilir; yeniden başlatılmasın diye "görüldü" kalır.
                _tracking = false;
                _seen = dash;
                return false;
            }

            if (ReferenceEquals(dash, _seen)) return false;

            bool completed = _tracking;
            if (completed)
            {
                record = _current;
                record.End = position;
            }

            _seen = dash;
            _tracking = armed && dash != null;
            if (_tracking) _current = new DashRecord { RoomId = roomId, Start = position };
            return completed;
        }
    }
}
