using System;
using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Playtest
{
    /// <summary>
    /// <c>events.jsonl</c>'in bir satırı (docs/playtest-kaydi-plani.md). Tek düz tip: türe ait olmayan alanlar boş kalır.
    /// Alan adları dosya biçimidir; değiştirmek eski kayıtları okunmaz yapar.
    /// </summary>
    [Serializable]
    public sealed class PlaytestEvent
    {
        public const int FormatVersion = 1;

        public const string Session = "session";
        public const string Scene = "scene";
        public const string Room = "room";
        public const string Death = "death";
        public const string End = "end";

        public string type;
        /// <summary>Ölçekli oyun saati (pause ve hit-stop'ta durur); hareket karelerinin saatiyle aynı.</summary>
        public float t;
        /// <summary>Oturum başından beri gerçek süre.</summary>
        public float real;

        // session
        public int version;
        public string sessionId;
        public string build;

        // scene
        public string scene;
        public string mode;

        // room, death
        public int roomId;
        public string room;
        public string previousRoom;

        // death: konum odanın yerelinde
        public float x;
        public float y;
        public string cause;
        public string killer;
        public float speed;
        public float roomSeconds;
    }

    public static class PlaytestEventCodec
    {
        /// <summary>Satır sonu içermeyen tek satır JSON.</summary>
        public static string ToLine(PlaytestEvent e) => JsonUtility.ToJson(e);

        /// <summary>Bozuk ya da yarım satırları (çökme) atlar.</summary>
        public static List<PlaytestEvent> Read(IEnumerable<string> lines)
        {
            var events = new List<PlaytestEvent>();
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                PlaytestEvent e;
                try { e = JsonUtility.FromJson<PlaytestEvent>(line); }
                catch (ArgumentException) { continue; }
                if (e != null && !string.IsNullOrEmpty(e.type)) events.Add(e);
            }
            return events;
        }
    }
}
