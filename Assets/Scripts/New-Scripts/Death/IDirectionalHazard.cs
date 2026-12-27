using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>Temasın hangi yöne baktığını söyleyebilen tehlike; karar <see cref="SpikeDirectionRule"/>'dadır.</summary>
    public interface IDirectionalHazard
    {
        /// <summary>false ise her temasta öldürür.</summary>
        bool IsDirectional { get; }

        /// <summary>
        /// <paramref name="facings"/> temizlenip dokunulan yüzlerin dünya uzayındaki birim yönleriyle doldurulur;
        /// <paramref name="hazardStep"/> tehlikenin temas noktasında bu fizik adımındaki yer değiştirmesidir.
        /// false: tehlikenin hareketi bu adımda bilinmiyor (sıçrama ya da henüz poz yok).
        /// </summary>
        bool TryGetContact(Bounds playerBox, List<Vector2> facings, out Vector2 hazardStep);
    }
}
