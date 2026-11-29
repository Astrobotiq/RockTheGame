using System;
using UnityEngine;

namespace New_Scripts.Gravity
{
    /// <summary>Bir yerçekimi bölgesinin yönü değişti (node ya da ölüm sıfırlaması); bölge görselleri dinler.</summary>
    [CreateAssetMenu(menuName = "Events/Gravity Direction Event Channel")]
    public class GravityDirectionEventChannelSO : ScriptableObject
    {
        public event Action<GravityZone, GravityDirection> OnRaised;

        public void Raise(GravityZone zone, GravityDirection direction) => OnRaised?.Invoke(zone, direction);
    }
}
