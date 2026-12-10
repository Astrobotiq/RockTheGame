namespace New_Scripts.SelfRace
{
    /// <summary>
    /// Bir kayıt koşusunun durumu (docs/kendine-karsi-yaris-plani.md, KR4). Koşu saati çağıranın verdiği ölçekli adımlarla ilerler.
    /// Ölüm ya da bitişsiz çıkış koşuyu iptal eder; yeniden başlatınca kayıt sıfırdan tutulur, böylece yalnız son başarılı deneme kalır.
    /// </summary>
    public sealed class SelfRaceRun
    {
        private readonly GhostRecorder _recorder;

        public bool IsRunning { get; private set; }
        public float RunTime { get; private set; }

        public SelfRaceRun(float frameRate = GhostRecorder.DefaultFrameRate)
        {
            _recorder = new GhostRecorder(frameRate);
        }

        public void Begin(RecordedFrame frame)
        {
            _recorder.Reset();
            RunTime = 0f;
            IsRunning = true;
            _recorder.Tick(0f, frame);
        }

        public void Cancel() => IsRunning = false;

        public void Advance(float deltaTime, RecordedFrame frame)
        {
            if (!IsRunning) return;
            RunTime += deltaTime;
            _recorder.Tick(RunTime, frame);
        }

        /// <summary>Koşu sürüyorsa bitirir ve kaydı verir; sürmüyorsa null.</summary>
        public GhostRecording Finish(RecordedFrame frame)
        {
            if (!IsRunning) return null;
            IsRunning = false;
            return _recorder.Finish(RunTime, frame);
        }
    }
}
