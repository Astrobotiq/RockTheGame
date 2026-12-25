using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace New_Scripts.Player.Visual
{
    /// <summary>
    /// Tek vuruşluk parçacık efektlerinin havuzu (oyuncu ve hayalet). Her örnek dünyada kendi yerinde ve yönünde biter:
    /// karakter dönünce eski bulut dönmez.
    /// </summary>
    public sealed class ParticleEffectPool
    {
        private readonly Dictionary<ParticleSystem, List<ParticleSystem>> _pool = new Dictionary<ParticleSystem, List<ParticleSystem>>();
        private readonly Transform _parent;
        private readonly Action<ParticleSystem> _setup;

        /// <param name="setup">Yeni örneğe bir kez uygulanır.</param>
        public ParticleEffectPool(Transform parent, Action<ParticleSystem> setup = null)
        {
            _parent = parent;
            _setup = setup;
        }

        public void Play(ParticleSystem prefab, Vector2 position, Quaternion rotation)
        {
            if (prefab == null) return;
            if (!_pool.TryGetValue(prefab, out List<ParticleSystem> pool))
                _pool[prefab] = pool = new List<ParticleSystem>();

            ParticleSystem instance = null;
            foreach (ParticleSystem candidate in pool)
            {
                if (candidate.IsAlive()) continue;
                instance = candidate;
                break;
            }
            if (instance == null)
            {
                instance = Object.Instantiate(prefab, _parent);
                _setup?.Invoke(instance);
                pool.Add(instance);
            }

            instance.transform.SetPositionAndRotation(position, rotation);
            instance.Play();
        }

        /// <summary>Havadaki bütün parçacıkları hemen siler.</summary>
        public void Clear()
        {
            foreach (List<ParticleSystem> pool in _pool.Values)
                foreach (ParticleSystem instance in pool)
                    if (instance != null) instance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
