using UnityEngine;

/// <summary>
/// Tanıtım videoları için Unity Recorder sarmalayıcısı: Game view'u 1080×1920, 60 fps MP4 olarak kaydeder.
/// Yalnızca Editör'de çalışır; video senaryoları (Assets/Video/) kullanır.
/// </summary>
public class VideoClipRecorder
{
#if UNITY_EDITOR
    private UnityEditor.Recorder.RecorderController _recorder;
#endif

    public void Start(string outputPath, string name, bool audio = true)
    {
#if UNITY_EDITOR
        var settings = ScriptableObject.CreateInstance<UnityEditor.Recorder.RecorderControllerSettings>();
        _recorder = new UnityEditor.Recorder.RecorderController(settings);
        var movie = ScriptableObject.CreateInstance<UnityEditor.Recorder.MovieRecorderSettings>();
        movie.name = name;
        movie.Enabled = true;
        movie.EncoderSettings = new UnityEditor.Recorder.Encoder.CoreEncoderSettings
        {
            EncodingQuality = UnityEditor.Recorder.Encoder.CoreEncoderSettings.VideoEncodingQuality.High,
            Codec = UnityEditor.Recorder.Encoder.CoreEncoderSettings.OutputCodec.MP4
        };
        movie.CaptureAlpha = false;
        movie.ImageInputSettings = new UnityEditor.Recorder.Input.GameViewInputSettings { OutputWidth = 1080, OutputHeight = 1920 };
        movie.AudioInputSettings.PreserveAudio = audio;
        movie.OutputFile = outputPath;
        settings.AddRecorderSettings(movie);
        settings.SetRecordModeToManual();
        settings.FrameRate = 60f;
        settings.CapFrameRate = true;
        _recorder.PrepareRecording();
        _recorder.StartRecording();
        Debug.Log($"[{name}] kayıt başladı -> {outputPath}");
#endif
    }

    public void Stop()
    {
#if UNITY_EDITOR
        if (_recorder != null && _recorder.IsRecording()) _recorder.StopRecording();
#endif
    }
}
