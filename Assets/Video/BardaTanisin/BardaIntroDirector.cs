using UnityEngine;
using New_Scripts.Player;

/// <summary>
/// "Barda" serisi 1. bölüm senaryosu (BardaSeviye sahnesi): Barda soldan kadraja koşarak girer, ortada el sallar,
/// üç engeli zıplayarak geçer, seviyenin kalanını yavaş yürür, seviyenin sonunda (kamera oda sınırında durur)
/// tekrar el sallar ve kadrajın sağından çıkar.
/// InputHandler yerine geçer (IInputReader), oyun koduna dokunmaz.
/// </summary>
[DefaultExecutionOrder(-100)]
public class BardaIntroDirector : MonoBehaviour, IInputReader
{
    [Header("Yerler (dünya x)")]
    [Tooltip("El sallanacak yer (kamera odanın sol sınırında dururken kadrajın ortası)")]
    public float waveX = 3.95f;
    [Tooltip("Sırasıyla üç zıplamanın kalkış noktaları")]
    public float[] jumpAt = { 12.6f, 18.4f, 24.8f };
    [Tooltip("Her zıplamada tuşun basılı kalma süresi (sn; uzun = yüksek)")]
    public float[] jumpHold = { 0.12f, 0.2f, 0.3f };
    [Tooltip("Yolun kalanındaki kolay engellerin kalkış noktaları")]
    public float[] calmJumpAt = { 52.6f, 68.8f, 84.6f };
    public float calmJumpHold = 0.1f;
    [Tooltip("Üçüncü zıplamadan sonra yürüyüşe geçilen x")]
    public float calmFromX = 30f;
    [Tooltip("Sondaki el sallama yeri (kamera odanın sağ sınırında dururken kadrajın ortası)")]
    public float endWaveX = 107.05f;
    [Tooltip("Bu x geçilince Barda kadrajdan çıkmış sayılır")]
    public float exitX = 112.5f;

    [Header("Hız ve süre")]
    [Range(0.1f, 1f)] public float enterStick = 0.5f;
    [Range(0.1f, 1f)] public float calmStick = 0.3f;
    public float waveSeconds = 2.0f;
    public float waveHz = 2.2f;
    public float tailSeconds = 0.6f;
    public float maxSeconds = 40f;

    public bool record = true;
    public string outputPath = "";

    public enum Phase { Enter, Wave, Jumps, Calm, EndWave, Exit, Done }
    public Phase Current { get; private set; } = Phase.Enter;

    public Vector2 LeftStick { get; private set; }
    public Vector2 RightStick { get; private set; }
    public bool IsLeftTriggerHeld => false;
    public bool IsRightTriggerHeld => false;
    public bool IsJumpPressed { get; private set; }
    public bool IsJumpHeld { get; private set; }
    public bool IsDashPressed => false;
    public bool IsLeftBumperHeld => false;
    public bool IsRightBumperHeld => false;

    private PlayerController _player;
    private readonly VideoClipRecorder _rec = new VideoClipRecorder();
    private float _t0, _phaseStart, _stopAt = -1f;
    private float _jumpHoldUntil;
    private int _jumpIndex, _calmJumpIndex;

    private void Awake()
    {
        // Videoda klasik nişan ve "each arm": kayıtlı ayara (PlayerPrefs) yazmadan, yalnız bu oturumda.
        var s = GameplaySettingsSO.Instance;
        var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(GameplaySettingsSO).GetField("_nodeAimMode", f)?.SetValue(s, NodeAimMode.Classic);
        typeof(GameplaySettingsSO).GetField("_swingStickMode", f)?.SetValue(s, SwingStickMode.EachArm);
        (typeof(GameplaySettingsSO).GetField("Changed", f)?.GetValue(s) as System.Action)?.Invoke();
    }

    private void Start()
    {
        _player = GetComponent<PlayerController>();
        _t0 = _phaseStart = Time.time;
        if (record && !string.IsNullOrEmpty(outputPath)) _rec.Start(outputPath, "BardaIntro");
    }

    private float X => _player.PlayerRigidbody.position.x;
    private float T => Time.time - _t0;

    private void Update()
    {
        if (_player == null) return;
        float t = Time.time - _phaseStart;
        IsJumpPressed = false;
        IsJumpHeld = Time.time < _jumpHoldUntil;

        if (Current != Phase.Done && T > maxSeconds) { Debug.Log("[BardaIntro] süre doldu"); Finish(); return; }

        switch (Current)
        {
            case Phase.Enter:
                // Kadraj dışından koşarak gir; durma payı bırakıp ortada dur.
                LeftStick = X < waveX - 0.3f ? new Vector2(enterStick, 0f) : Vector2.zero;
                if (X >= waveX - 0.3f && _player.IsInNormalGround && Mathf.Abs(_player.Velocity.x) < 0.1f) Enter(Phase.Wave);
                break;

            case Phase.Wave:
                Wave(t);
                if (t > waveSeconds) { RightStick = Vector2.zero; Enter(Phase.Jumps); }
                break;

            case Phase.Jumps:
                LeftStick = new Vector2(1f, 0f);
                if (_jumpIndex < jumpAt.Length && _player.IsInNormalGround && X >= jumpAt[_jumpIndex])
                {
                    Jump(jumpHold[Mathf.Min(_jumpIndex, jumpHold.Length - 1)]);
                    Debug.Log($"[BardaIntro] zıplama {_jumpIndex + 1} @ {T:F2} x {X:F1}");
                    _jumpIndex++;
                }
                if (_jumpIndex >= jumpAt.Length && _player.IsInNormalGround && X >= calmFromX) Enter(Phase.Calm);
                break;

            case Phase.Calm:
                // Seviyenin kalanı yavaş yürüyüş; sonda durma payı bırakıp kadrajın ortasında dur.
                LeftStick = X < endWaveX - 0.3f ? new Vector2(calmStick, 0f) : Vector2.zero;
                if (_calmJumpIndex < calmJumpAt.Length && _player.IsInNormalGround && X >= calmJumpAt[_calmJumpIndex])
                {
                    Jump(calmJumpHold);
                    Debug.Log($"[BardaIntro] yol zıplaması {_calmJumpIndex + 1} @ {T:F2} x {X:F1}");
                    _calmJumpIndex++;
                }
                if (X >= endWaveX - 0.3f && _player.IsInNormalGround && Mathf.Abs(_player.Velocity.x) < 0.1f) Enter(Phase.EndWave);
                break;

            case Phase.EndWave:
                Wave(t);
                if (t > waveSeconds) { RightStick = Vector2.zero; Enter(Phase.Exit); }
                break;

            case Phase.Exit:
                LeftStick = new Vector2(enterStick, 0f);
                if (X >= exitX && _stopAt < 0f) _stopAt = Time.time + tailSeconds;
                if (_stopAt > 0f && Time.time >= _stopAt) Finish();
                break;
        }
    }

    private void Wave(float t)
    {
        LeftStick = Vector2.zero;
        float raise = Mathf.Clamp01(t / 0.25f);
        float swing = Mathf.Sin(t * waveHz * Mathf.PI * 2f) * 38f * raise;
        float ang = (80f - swing) * Mathf.Deg2Rad;
        RightStick = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
    }

    private void Jump(float hold)
    {
        IsJumpPressed = true;
        IsJumpHeld = true;
        _jumpHoldUntil = Time.time + hold;
    }

    private void Enter(Phase p)
    {
        Debug.Log($"[BardaIntro] {p} @ {T:F2} x {X:F1}");
        Current = p;
        _phaseStart = Time.time;
    }

    private void Finish()
    {
        Current = Phase.Done;
        _rec.Stop();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
