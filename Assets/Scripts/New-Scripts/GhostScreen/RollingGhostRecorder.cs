#if UNITY_EDITOR
using New_Scripts.SelfRace;
using UnityEngine;

namespace New_Scripts.GhostScreens
{
    /// <summary>
    /// Son birkaç saniyeyi tutan kayıt halkası: kayıt aracının "Son hareketi kaydet" düğmesi buradan alır
    /// (yalnız Editör). Süre ölçekli zamandır; pause ve hit-stop kaydı da durdurur.
    /// </summary>
    public sealed class RollingGhostRecorder
    {
        private readonly float _interval;
        private readonly RecordedFrame[] _frames;
        private int _next;
        private int _count;
        private float _pending;

        public RollingGhostRecorder(float seconds, float frameRate)
        {
            _interval = 1f / frameRate;
            _frames = new RecordedFrame[Mathf.RoundToInt(seconds * frameRate) + 1];
        }

        /// <summary>İlk çağrı t = 0 karesidir; sonra her aralık dolduğunda bir kare yazılır (yavaş karede aynı poz tekrarlanır).</summary>
        public void Tick(float deltaTime, RecordedFrame frame)
        {
            if (_count == 0)
            {
                Write(frame);
                return;
            }

            _pending += deltaTime;
            int due = Mathf.FloorToInt(_pending / _interval + 1e-3f);
            if (due <= 0) return;
            _pending -= due * _interval;
            for (int i = Mathf.Min(due, _frames.Length); i > 0; i--) Write(frame);
        }

        /// <summary>Tampondaki kareler eskiden yeniye; hiç kare yoksa null.</summary>
        public GhostRecording Snapshot()
        {
            if (_count == 0) return null;
            var recording = new GhostRecording(_interval) { Duration = (_count - 1) * _interval };
            int oldest = (_next - _count + _frames.Length) % _frames.Length;
            for (int i = 0; i < _count; i++) recording.Frames.Add(_frames[(oldest + i) % _frames.Length]);
            return recording;
        }

        private void Write(RecordedFrame frame)
        {
            _frames[_next] = frame;
            _next = (_next + 1) % _frames.Length;
            _count = Mathf.Min(_count + 1, _frames.Length);
        }
    }
}
#endif
