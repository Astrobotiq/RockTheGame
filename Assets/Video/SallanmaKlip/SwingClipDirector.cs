using UnityEngine;
using New_Scripts.Player;

/// <summary>
/// Tanıtım videosu senaryosu: karakter node'dan node'a el değiştirerek sallanır, bir aralıkta bırakıp uçar.
/// InputHandler yerine geçer (IInputReader), oyun koduna dokunmaz. Yalnızca SallanmaKlip sahnesinde kullanılır.
/// </summary>
[DefaultExecutionOrder(-100)]
public class SwingClipDirector : MonoBehaviour, IInputReader
{
    public Transform[] nodes;
    [Tooltip("Bu sıradaki node'a öbür kolla, çift kancadan geçerek varılır; işaretsizse bırakıp uçarak.")]
    public bool[] dualTo;
    [Tooltip("Başlangıçta koşup bu x'te zıplar.")]
    public float jumpAtX = 0f;
    [Tooltip("Son node'dan bu x'teki platforma bırakılır.")]
    public float landX = 0f;
    public float startDelay = 0.4f;
    [Tooltip("Sıradaki node bu uzaklıktayken öbür kol tutunur.")]
    public float grabRange = 8.5f;
    [Tooltip("Çift kancanın süresi; sonra eski kol bırakır.")]
    public float dualHold = 0.12f;
    [Tooltip("Uçuş için bırakış: hız açısı (derece) bu aralıkta, yukarı ve ileri.")]
    public float releaseAngleMin = 25f;
    public float releaseAngleMax = 60f;
    public float releaseMinSpeed = 10f;
    public float tailSeconds = 1.2f;
    public float maxSeconds = 30f;
    public float killY = -30f;

    public bool record = true;
    public string outputPath = "";

    public enum Phase { Wait, Run, Start, Swing, Dual, Fly, Land, Tail, Done }
    public Phase Current { get; private set; } = Phase.Wait;

    public Vector2 LeftStick { get; private set; }
    public Vector2 RightStick { get; private set; }
    public bool IsLeftTriggerHeld { get; private set; }
    public bool IsRightTriggerHeld { get; private set; }
    public bool IsJumpPressed { get; private set; }
    public bool IsJumpHeld { get; private set; }
    public bool IsDashPressed => false;
    public bool IsLeftBumperHeld => false;
    public bool IsRightBumperHeld => false;

    private PlayerController _player;
    private int _target;          // sıradaki node
    private ActiveArm _holdArm;   // tutunan kol
    private float _phaseStart;
    private float _t0;

    private void Awake()
    {
        // Videoda klasik nişan ve "each arm": kullanıcının kayıtlı ayarına (PlayerPrefs) yazmadan, yalnız bu oturumda.
        // Sonraki Play'de GameplaySettingsSO önbelleği sıfırlanır ve kayıtlı ayar geri yüklenir.
        var s = GameplaySettingsSO.Instance;
        var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(GameplaySettingsSO).GetField("_nodeAimMode", f)?.SetValue(s, NodeAimMode.Classic);
        typeof(GameplaySettingsSO).GetField("_swingStickMode", f)?.SetValue(s, SwingStickMode.EachArm);
        (typeof(GameplaySettingsSO).GetField("Changed", f)?.GetValue(s) as System.Action)?.Invoke();
    }

    private void Start()
    {
        _player = GetComponent<PlayerController>();
        _t0 = Time.time;
        _phaseStart = Time.time;
#if UNITY_EDITOR
        if (record && !string.IsNullOrEmpty(outputPath)) StartRecorder();
#endif
    }

    private Vector2 Pos => _player.PlayerRigidbody.position;
    private Vector2 Vel => _player.Velocity;

    private Vector2 Dir(int i) => ((Vector2)nodes[i].position - Pos).normalized;
    private float Dist(int i) => Vector2.Distance(nodes[i].position, Pos);
    private Transform Node(ActiveArm a) => a == ActiveArm.Left ? _player.LeftAnchorNode : _player.RightAnchorNode;
    private static ActiveArm Other(ActiveArm a) => a == ActiveArm.Left ? ActiveArm.Right : ActiveArm.Left;

    private void SetStick(ActiveArm a, Vector2 v) { if (a == ActiveArm.Left) LeftStick = v; else RightStick = v; }
    private void SetTrigger(ActiveArm a, bool held) { if (a == ActiveArm.Left) IsLeftTriggerHeld = held; else IsRightTriggerHeld = held; }

    private void Update()
    {
        if (_player == null || nodes == null || nodes.Length == 0) return;
        float t = Time.time - _phaseStart;

        if (Current != Phase.Done && (Time.time - _t0 > maxSeconds || Pos.y < killY))
        {
            Debug.Log($"[SwingClip] durdu: süre/düşüş @ {Time.time - _t0:F2} pos {Pos}");
            Finish();
            return;
        }

        switch (Current)
        {
            case Phase.Wait:
                if (t >= startDelay) { _target = 0; _holdArm = ActiveArm.Right; Enter(Phase.Run); }
                break;

            case Phase.Run:
                LeftStick = Vector2.right;
                if (Pos.x >= jumpAtX)
                {
                    IsJumpPressed = true;
                    IsJumpHeld = true;
                    Debug.Log($"[SwingClip] zıpla @ {Time.time - _t0:F2}");
                    Enter(Phase.Start);
                }
                break;

            case Phase.Start:
                IsJumpPressed = false;
                if (t > 0.25f) IsJumpHeld = false;
                LeftStick = Vector2.right;
                SetStick(ActiveArm.Right, Dir(0));
                if (Dist(0) <= grabRange) SetTrigger(ActiveArm.Right, true);
                if (Node(ActiveArm.Right) == nodes[0])
                {
                    LeftStick = Vector2.zero;
                    Debug.Log($"[SwingClip] N1 tutundu @ {Time.time - _t0:F2}");
                    _target = 1; Enter(Phase.Swing);
                }
                break;

            case Phase.Swing:
            {
                Transform held = Node(_holdArm);
                if (held == null) { Debug.Log("[SwingClip] kol koptu"); Enter(Phase.Fly); break; }
                ActiveArm free = Other(_holdArm);
                // Pompa: tutunan kolun stick'i gidiş yönünde.
                float pump = Vel.x >= 0f ? 1f : -1f;
                SetStick(_holdArm, new Vector2(pump, 0f));
                bool forward = Vel.x > 0f && Pos.x > held.position.x;
                if (_target >= nodes.Length)
                {
                    SetStick(free, Vector2.zero);
                    float a = Mathf.Atan2(Vel.y, Vel.x) * Mathf.Rad2Deg;
                    if (forward && Vel.magnitude >= releaseMinSpeed && a >= releaseAngleMin && a <= releaseAngleMax)
                    {
                        SetTrigger(_holdArm, false);
                        SetStick(_holdArm, Vector2.zero);
                        Debug.Log($"[SwingClip] iniş için bırak açı {a:F0} @ {Time.time - _t0:F2}");
                        Enter(Phase.Land);
                    }
                    break;
                }
                SetStick(free, Dir(_target));

                bool viaDual = dualTo != null && _target < dualTo.Length && dualTo[_target];
                if (!viaDual)
                {
                    float ang = Mathf.Atan2(Vel.y, Vel.x) * Mathf.Rad2Deg;
                    if (forward && Vel.magnitude >= releaseMinSpeed && ang >= releaseAngleMin && ang <= releaseAngleMax)
                    {
                        SetTrigger(_holdArm, false);
                        Debug.Log($"[SwingClip] bırak açı {ang:F0} hız {Vel.magnitude:F1} @ {Time.time - _t0:F2}");
                        Enter(Phase.Fly);
                    }
                }
                else if (forward && Dist(_target) <= grabRange)
                {
                    SetTrigger(free, true);
                    Enter(Phase.Dual);
                }
                break;
            }

            case Phase.Dual:
            {
                ActiveArm free = Other(_holdArm);
                SetStick(free, Dir(_target));
                if (Node(free) == nodes[_target])
                {
                    if (t >= dualHold)
                    {
                        SetTrigger(_holdArm, false);
                        Debug.Log($"[SwingClip] N{_target + 1} el değişti @ {Time.time - _t0:F2}");
                        _holdArm = free;
                        _target++;
                        Enter(Phase.Swing);
                    }
                }
                else if (t > 0.3f)
                {
                    // Tutunamadı: tetiği bırakıp sallanmaya dön, bir sonraki tepeyi dene.
                    SetTrigger(free, false);
                    Debug.Log($"[SwingClip] N{_target + 1} tutunamadı, uzaklık {Dist(_target):F1}");
                    Enter(Phase.Swing);
                }
                break;
            }

            case Phase.Fly:
            {
                ActiveArm arm = Other(_holdArm);
                SetStick(_holdArm, Vector2.zero);
                SetStick(arm, Dir(_target));
                if (Dist(_target) <= grabRange) SetTrigger(arm, true);
                if (Node(arm) == nodes[_target])
                {
                    Debug.Log($"[SwingClip] N{_target + 1} uçuştan yakalandı @ {Time.time - _t0:F2}");
                    _holdArm = arm;
                    _target++;
                    Enter(Phase.Swing);
                }
                break;
            }

            case Phase.Land:
                LeftStick = new Vector2(Pos.x < landX ? 1f : 0f, 0f);
                if (_player.IsInNormalGround && t > 0.1f)
                {
                    Debug.Log($"[SwingClip] indi x {Pos.x:F1} @ {Time.time - _t0:F2}");
                    LeftStick = Vector2.zero;
                    Enter(Phase.Tail);
                }
                break;

            case Phase.Tail:
                if (t >= tailSeconds) Finish();
                break;
        }
    }

    private void Enter(Phase p)
    {
        Current = p;
        _phaseStart = Time.time;
    }

    private void Finish()
    {
        Current = Phase.Done;
#if UNITY_EDITOR
        StopRecorder();
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

#if UNITY_EDITOR
    private UnityEditor.Recorder.RecorderController _recorder;

    private void StartRecorder()
    {
        var settings = ScriptableObject.CreateInstance<UnityEditor.Recorder.RecorderControllerSettings>();
        _recorder = new UnityEditor.Recorder.RecorderController(settings);
        var movie = ScriptableObject.CreateInstance<UnityEditor.Recorder.MovieRecorderSettings>();
        movie.name = "SwingClip";
        movie.Enabled = true;
        movie.EncoderSettings = new UnityEditor.Recorder.Encoder.CoreEncoderSettings
        {
            EncodingQuality = UnityEditor.Recorder.Encoder.CoreEncoderSettings.VideoEncodingQuality.High,
            Codec = UnityEditor.Recorder.Encoder.CoreEncoderSettings.OutputCodec.MP4
        };
        movie.CaptureAlpha = false;
        movie.ImageInputSettings = new UnityEditor.Recorder.Input.GameViewInputSettings
        {
            OutputWidth = 1080,
            OutputHeight = 1920
        };
        movie.AudioInputSettings.PreserveAudio = true;
        movie.OutputFile = outputPath;
        settings.AddRecorderSettings(movie);
        settings.SetRecordModeToManual();
        settings.FrameRate = 60f;
        settings.CapFrameRate = true;
        _recorder.PrepareRecording();
        _recorder.StartRecording();
        Debug.Log("[SwingClip] kayıt başladı -> " + outputPath);
    }

    private void StopRecorder()
    {
        if (_recorder != null && _recorder.IsRecording()) _recorder.StopRecording();
    }
#endif
}
