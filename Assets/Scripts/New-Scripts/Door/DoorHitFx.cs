using System.Collections.Generic;
using New_Scripts.Animation;
using UnityEngine;

namespace New_Scripts.Door
{
    /// <summary>
    /// Telli kapının akor ve çarpma çizgileri. <see cref="DoorStringsVisual"/> sürer; çizgiler havuzdan gelir,
    /// boşta hiçbir şey çizilmez.
    /// </summary>
    public sealed class DoorHitFx
    {
        private const string Layer = "VFX";
        private const float ChordWidth = 0.07f;
        private const float StrikeWidth = 0.09f;

        private class Chord
        {
            public bool Active;
            public float Age;
            public Vector2 Position;
            public Vector2 Direction;
            public Color Color;
            public InkWire[] Wires;
        }

        private readonly Transform _parent;
        private readonly Material _material;
        private readonly DoorVisualSettingsSO _settings;
        private readonly List<Chord> _chords = new();
        private readonly Vector3[] _points = new Vector3[DoorHitMath.ChordPoints];
        private InkWire[] _strikes;
        private float _strikeAge = -1f;
        private Vector2 _strikeOrigin;
        private Vector2 _strikeUp;

        public DoorHitFx(Transform parent, Material material, DoorVisualSettingsSO settings)
        {
            _parent = parent;
            _material = material;
            _settings = settings;
        }

        public void PlayChord(Vector2 position, Vector2 direction, Color color)
        {
            Chord chord = null;
            foreach (var candidate in _chords)
                if (!candidate.Active) { chord = candidate; break; }
            if (chord == null)
            {
                chord = new Chord { Wires = CreateWires(DoorHitMath.ChordStrings) };
                _chords.Add(chord);
            }

            chord.Active = true;
            chord.Age = 0f;
            chord.Position = position;
            chord.Direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector2.right;
            chord.Color = color;
        }

        /// <param name="origin">Kapının kapanan ucunun ortası.</param>
        /// <param name="up">Kapının açılma yönü.</param>
        public void PlayStrike(Vector2 origin, Vector2 up)
        {
            _strikes ??= CreateWires(DoorHitMath.StrikesPerSide * 2);
            _strikeAge = 0f;
            _strikeOrigin = origin;
            _strikeUp = up;
        }

        public void Tick(float deltaTime)
        {
            foreach (var chord in _chords)
                if (chord.Active) TickChord(chord, deltaTime);
            if (_strikeAge >= 0f) TickStrike(deltaTime);
        }

        public void Clear()
        {
            foreach (var chord in _chords) Stop(chord);
            StopStrike();
        }

        private void TickChord(Chord chord, float deltaTime)
        {
            float life = DoorHitMath.ChordLife * _settings.chordLife;
            float q = life > 0f ? chord.Age / life : 1f;
            if (q >= 1f)
            {
                Stop(chord);
                return;
            }

            var side = new Vector2(-chord.Direction.y, chord.Direction.x);
            for (int s = 0; s < DoorHitMath.ChordStrings; s++)
            {
                for (int i = 0; i < DoorHitMath.ChordPoints; i++)
                {
                    Vector2 p = DoorHitMath.ChordPoint(s - 1, i, q, _settings.chordSize);
                    _points[i] = chord.Position + chord.Direction * p.x + side * p.y;
                }

                chord.Wires[s].Draw(_points, DoorHitMath.ChordPoints, chord.Color, ChordWidth);
            }

            chord.Age += deltaTime;
        }

        private void TickStrike(float deltaTime)
        {
            float q = _settings.strikeLife > 0f ? _strikeAge / _settings.strikeLife : 1f;
            if (q >= DoorHitMath.StrikeWindow)
            {
                StopStrike();
                return;
            }

            var tangent = new Vector2(_strikeUp.y, -_strikeUp.x);
            int wire = 0;
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < DoorHitMath.StrikesPerSide; i++)
            {
                DoorHitMath.Strike(side, i, q, _settings.strikeSize, out Vector2 from, out Vector2 to);
                _points[0] = _strikeOrigin + tangent * from.x + _strikeUp * from.y;
                _points[1] = _strikeOrigin + tangent * to.x + _strikeUp * to.y;
                _strikes[wire++].Draw(_points, 2, i == 1 ? InkWire.Yellow : InkWire.Paper, StrikeWidth);
            }

            _strikeAge += deltaTime;
        }

        private static void Stop(Chord chord)
        {
            chord.Active = false;
            foreach (var wire in chord.Wires) wire.Hide();
        }

        private void StopStrike()
        {
            _strikeAge = -1f;
            if (_strikes == null) return;
            foreach (var wire in _strikes) wire.Hide();
        }

        private InkWire[] CreateWires(int count)
        {
            var wires = new InkWire[count];
            for (int i = 0; i < count; i++) wires[i] = new InkWire(_parent, _material, Layer, 13, 14);
            return wires;
        }
    }
}
