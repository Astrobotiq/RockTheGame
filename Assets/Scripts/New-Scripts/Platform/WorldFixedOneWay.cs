using UnityEngine;

namespace New_Scripts.Platform
{
    /// <summary>
    /// Tek yönlü platform collider'ına konan işaret: yön yerçekimine göre değil dünyaya göre okunur. Platform yalnızca
    /// dünyada aşağı inerken üstünden engeldir; ters yerçekiminde alt yüzü zemin sayılmaz, içinden geçilir.
    /// Yakınsak yerçekimi sınırında (altta Up, üstte Down bölgesi) salınımı bitirmek için kullanılır
    /// (docs/yercekimi-sinir-titreme-plani.md). Collider ile aynı objede, OneWay katmanında durmalı.
    /// </summary>
    [DisallowMultipleComponent]
    public class WorldFixedOneWay : MonoBehaviour
    {
    }
}
