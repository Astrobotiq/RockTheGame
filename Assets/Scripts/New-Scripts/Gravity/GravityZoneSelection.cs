using System.Collections.Generic;

namespace New_Scripts.Gravity
{
    /// <summary>
    /// İçinde olunan bölgeler, giriş sırasıyla. Geçerli olan en son girilendir; aynı bölgeye ikinci giriş onu sona taşır.
    /// </summary>
    public sealed class GravityZoneSelection<TZone>
    {
        private readonly List<TZone> _zones = new List<TZone>();

        public IReadOnlyList<TZone> Items => _zones;

        public void Enter(TZone zone)
        {
            _zones.Remove(zone);
            _zones.Add(zone);
        }

        public void Exit(TZone zone) => _zones.Remove(zone);

        public void Clear() => _zones.Clear();

        public bool TryGetActive(out TZone zone)
        {
            if (_zones.Count == 0)
            {
                zone = default;
                return false;
            }

            zone = _zones[_zones.Count - 1];
            return true;
        }
    }
}
