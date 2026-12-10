using System;
using System.IO;
using UnityEngine;

namespace New_Scripts.SelfRace
{
    /// <summary>
    /// Kayıt hayaleti dosyaları, parkur başına bir dosya: <c>persistentDataPath/self-race/&lt;courseId&gt;.ghost</c>.
    /// Editör ayrı klasöre yazar (<c>self-race-editor</c>), editör denemesi build'e karışmasın. Testler kendi klasörünü verir.
    /// Kayıt bir kez yapılır; tek kişilik kayıt sistemi gelene kadar her bitiş eski dosyanın üstüne yazar
    /// (docs/kendine-karsi-yaris-plani.md, karar 2). Yazma önce geçici dosyaya, sonra yerine taşınır (<c>RaceSaveStore</c> deseni).
    /// Multiplayer yarış kaydından bağımsız.
    /// </summary>
    public sealed class SelfRaceStore
    {
        public const string Extension = ".ghost";

        public string Directory { get; }

        public SelfRaceStore(string directory = null)
        {
            Directory = directory ?? DefaultDirectory;
        }

        public static string DefaultDirectory =>
#if UNITY_EDITOR
            System.IO.Path.Combine(Application.persistentDataPath, "self-race-editor");
#else
            System.IO.Path.Combine(Application.persistentDataPath, "self-race");
#endif

        public string PathFor(string courseId)
        {
            if (string.IsNullOrWhiteSpace(courseId) || courseId.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
                throw new ArgumentException($"Geçersiz parkur kimliği: '{courseId}'", nameof(courseId));
            return System.IO.Path.Combine(Directory, courseId + Extension);
        }

        public bool Exists(string courseId) => File.Exists(PathFor(courseId));

        public void Save(string courseId, GhostRecording recording)
        {
            if (recording == null) throw new ArgumentNullException(nameof(recording));
            string path = PathFor(courseId);
            System.IO.Directory.CreateDirectory(Directory);
            string temp = path + ".tmp";
            File.WriteAllBytes(temp, GhostRecordingCodec.Encode(recording));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }

        /// <summary>Kayıt yoksa ya da okunamıyorsa false (oda hayaletsiz çalışır).</summary>
        public bool TryLoad(string courseId, out GhostRecording recording)
        {
            recording = null;
            string path = PathFor(courseId);
            if (!File.Exists(path)) return false;
            try
            {
                recording = GhostRecordingCodec.Decode(File.ReadAllBytes(path));
            }
            catch (IOException)
            {
                recording = null;
            }
            return recording != null;
        }

        public void Delete(string courseId)
        {
            string path = PathFor(courseId);
            if (File.Exists(path)) File.Delete(path);
        }

        /// <summary>Bu klasördeki bütün kayıt hayaleti dosyalarını siler (editör menüsü).</summary>
        public int DeleteAll()
        {
            if (!System.IO.Directory.Exists(Directory)) return 0;
            string[] files = System.IO.Directory.GetFiles(Directory, "*" + Extension);
            foreach (string file in files) File.Delete(file);
            return files.Length;
        }
    }
}
