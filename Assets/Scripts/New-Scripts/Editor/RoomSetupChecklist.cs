using System.Collections.Generic;

namespace New_Scripts.Editor
{
    public enum ChecklistStatus { Ok, Warning, Info }

    /// <summary>Satırın güvenli "Düzelt" eylemi.</summary>
    public enum ChecklistFix { None, RoomId, FlagToGround }

    /// <summary>Satır neyle ilgili; "Seç" düğmesi buna göre obje seçer.</summary>
    public enum ChecklistSubject { RoomId, Title, Checkpoint, Flag, Camera, ExitMarker, Audit }

    public struct ChecklistItem
    {
        public ChecklistSubject Subject;
        public ChecklistStatus Status;
        public string Text;
        public ChecklistFix Fix;
    }

    /// <summary>Bir oda hakkında sahneden okunan sade veriler.</summary>
    public struct RoomSetupFacts
    {
        public int RoomId;
        public string RoomTitle;
        public bool HasInitialCheckpoint;
        public bool HasRaceFlag;
        /// <summary>Bayrak zemin yüzeyinin derininde.</summary>
        public bool FlagBuried;
        /// <summary>Bayrağın altındaki zemine uzaklık; zeminin üstündeyse 0, menzilde zemin yoksa null.</summary>
        public float? FlagGroundDistance;
        public bool CameraOverride;
        public int CameraZoneCount;
        public int ExitMarkerCount;
        public int PreviousRoomId;
        /// <summary>Oda denetiminin bu odaya ait satırları (<see cref="RoomSetupChecklist.IssuesFor"/>).</summary>
        public IReadOnlyList<RoomIssue> Issues;
    }

    /// <summary>Oda kurulum listesinin saf kuralları. Belge: docs/systems/level-tools.md.</summary>
    public static class RoomSetupChecklist
    {
        /// <summary>Bayrak zemine bundan uzaksa "havada" sayılır.</summary>
        public const float MaxFlagHeight = 0.5f;

        public static List<RoomIssue> IssuesFor(IReadOnlyList<RoomIssue> issues, int roomId)
        {
            var own = new List<RoomIssue>();
            foreach (var issue in issues)
                if (issue.RoomId == roomId || issue.OtherRoomId == roomId) own.Add(issue);
            return own;
        }

        public static IReadOnlyList<ChecklistItem> Evaluate(RoomSetupFacts facts)
        {
            var items = new List<ChecklistItem>();

            void Add(ChecklistSubject subject, ChecklistStatus status, string text, ChecklistFix fix = ChecklistFix.None) =>
                items.Add(new ChecklistItem { Subject = subject, Status = status, Text = text, Fix = fix });

            void Check(ChecklistSubject subject, bool ok, string okText, string problem) =>
                Add(subject, ok ? ChecklistStatus.Ok : ChecklistStatus.Warning, ok ? okText : problem);

            // Kimlik kuralları denetimde; burada yeniden yazılmaz, yalnız kendi satırına alınır.
            var issues = facts.Issues ?? new List<RoomIssue>();
            var idProblems = new List<string>();
            var others = new List<RoomIssue>();
            foreach (var issue in issues)
                if (issue.Kind == RoomGraphValidator.InvalidIdKind || issue.Kind == RoomGraphValidator.DuplicateIdKind)
                    idProblems.Add(issue.Message);
                else
                    others.Add(issue);

            if (idProblems.Count == 0)
                Add(ChecklistSubject.RoomId, ChecklistStatus.Ok, $"Kimlik {facts.RoomId}: geçerli ve tekil.");
            else
                Add(ChecklistSubject.RoomId, ChecklistStatus.Warning,
                    $"Kimlik {facts.RoomId}: {string.Join(" ", idProblems)}", ChecklistFix.RoomId);

            Check(ChecklistSubject.Title, !string.IsNullOrWhiteSpace(facts.RoomTitle),
                $"Başlık: \"{facts.RoomTitle}\".", "Başlık (roomTitle) boş.");

            Check(ChecklistSubject.Checkpoint, facts.HasInitialCheckpoint,
                "Başlangıç checkpoint'i atanmış.", "initialCheckpoint atanmamış.");

            AddFlag(facts, Add);

            Add(ChecklistSubject.Camera, ChecklistStatus.Info,
                $"Kamera: oda override'ı {(facts.CameraOverride ? "açık" : "kapalı")}, {facts.CameraZoneCount} CameraOverrideZone.");

            string previous = facts.PreviousRoomId > 0 ? facts.PreviousRoomId.ToString() : "otomatik";
            Add(ChecklistSubject.ExitMarker, ChecklistStatus.Info,
                $"Çıkış işareti: {facts.ExitMarkerCount}; previousRoomId: {previous}.");

            if (others.Count == 0)
                Add(ChecklistSubject.Audit, ChecklistStatus.Ok, "Oda denetimi: başka uyarı yok.");
            foreach (var issue in others)
                Add(ChecklistSubject.Audit, issue.InfoOnly ? ChecklistStatus.Info : ChecklistStatus.Warning,
                    $"{issue.Kind}: {issue.Message}");

            return items;
        }

        private static void AddFlag(RoomSetupFacts facts,
            System.Action<ChecklistSubject, ChecklistStatus, string, ChecklistFix> add)
        {
            void Warn(string text, ChecklistFix fix = ChecklistFix.None) =>
                add(ChecklistSubject.Flag, ChecklistStatus.Warning, text, fix);

            if (!facts.HasRaceFlag)
                Warn("Bayrak (RaceFlagPoint) yok.");
            else if (facts.FlagBuried)
                Warn($"Bayrak zeminin içinde ({MaxFlagHeight} birimden derinde); elle taşı.");
            else if (facts.FlagGroundDistance == null)
                Warn("Bayrak havada: altında yakın zemin yok; elle taşı.");
            else if (facts.FlagGroundDistance > MaxFlagHeight)
                Warn($"Bayrak havada: zemine {facts.FlagGroundDistance:0.0} birim.", ChecklistFix.FlagToGround);
            else
                add(ChecklistSubject.Flag, ChecklistStatus.Ok, "Bayrak zeminde.", ChecklistFix.None);
        }
    }
}
