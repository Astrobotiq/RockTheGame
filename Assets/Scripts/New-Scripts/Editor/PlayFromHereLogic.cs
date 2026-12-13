using System.Collections.Generic;
using New_Scripts.LevelChange;
using UnityEngine;

namespace New_Scripts.Editor
{
    /// <summary>"Buradan oyna"nın saf kararı: hangi noktadan başlanacak.</summary>
    public static class PlayFromHereLogic
    {
        /// <summary>Seçili checkpoint fareden önce gelir. Nokta yoksa ya da hiçbir odada değilse false.</summary>
        public static bool TryResolve(Vector2? checkpoint, Vector2? mouse, IReadOnlyList<RoomShape> rooms, out Vector2 start)
        {
            Vector2? point = checkpoint ?? mouse;
            start = point ?? default;
            return point.HasValue && RoomGraph.FindContaining(rooms, point.Value).HasValue;
        }
    }
}
