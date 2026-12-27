using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace New_Scripts.Playtest
{
    /// <summary>
    /// Bir oturumun klasörü: <c>events.jsonl</c> ve <c>moves.bin</c>. Her yazma hemen işletim sistemine geçer (oyun çökse de kalır).
    /// Yazma hatasında kendini kapatır ve bir uyarı düşer; oyuna hata sızdırmaz.
    /// </summary>
    public sealed class PlaytestLogWriter : IDisposable
    {
        public const string EventsFile = "events.jsonl";
        public const string MovesFile = "moves.bin";

        private FileStream _events;
        private FileStream _moves;

        public string Directory { get; private set; }
        public bool IsOpen => _events != null;

        /// <summary>Oturum klasörünü yazılabilen ilk kökte açar; hiçbiri olmazsa null.</summary>
        public static PlaytestLogWriter TryCreate(string sessionName, params string[] roots)
        {
            foreach (string root in roots)
            {
                var writer = new PlaytestLogWriter();
                try
                {
                    writer.Open(root, sessionName);
                    return writer;
                }
                catch (Exception e) when (IsFileError(e))
                {
                    writer.Dispose();
                    Debug.LogWarning($"[Playtest] {root} klasörüne yazılamıyor: {e.Message}");
                }
            }
            return null;
        }

        private void Open(string root, string sessionName)
        {
            // Aynı saniyede açılan ikinci pencere ilkinin klasörüne yazmasın.
            string directory = Path.Combine(root, sessionName);
            for (int i = 2; System.IO.Directory.Exists(directory); i++) directory = Path.Combine(root, $"{sessionName}-{i}");
            System.IO.Directory.CreateDirectory(directory);
            Directory = directory;
            _events = new FileStream(Path.Combine(directory, EventsFile), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
            _moves = new FileStream(Path.Combine(directory, MovesFile), FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        }

        public void Write(PlaytestEvent e)
        {
            if (!IsOpen) return;
            byte[] line = Encoding.UTF8.GetBytes(PlaytestEventCodec.ToLine(e) + "\n");
            try
            {
                _events.Write(line, 0, line.Length);
                _events.Flush();
            }
            catch (Exception error) when (IsFileError(error)) { Fail(error); }
        }

        public void Write(PlaytestMoveBlock block)
        {
            if (!IsOpen) return;
            try
            {
                PlaytestMoves.Write(_moves, block);
                _moves.Flush();
            }
            catch (Exception error) when (IsFileError(error)) { Fail(error); }
        }

        public void Dispose()
        {
            Close(ref _events);
            Close(ref _moves);
        }

        private void Fail(Exception error)
        {
            Debug.LogWarning($"[Playtest] Kayıt durdu: {error.Message}");
            Dispose();
        }

        // Disk doluysa kapanış da hata verebilir; kayıt zaten bitti.
        private static void Close(ref FileStream stream)
        {
            FileStream closing = stream;
            stream = null;
            try { closing?.Dispose(); }
            catch (Exception e) when (IsFileError(e)) { }
        }

        private static bool IsFileError(Exception e) =>
            e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException;
    }
}
