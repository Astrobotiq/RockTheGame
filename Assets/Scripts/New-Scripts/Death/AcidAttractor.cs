using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Asit havuzunu çeken hareketli tehlike kabuğu (docs/systems/hazards.md "Çekim ve köprü"; yalnızca görsel).
    /// Havuzlar her karede Offer ile çekimi bildirir; en güçlüsü kazanır ve LateUpdate'te kabuk shader'ına yazılır.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class AcidAttractor : MonoBehaviour
    {
        private static readonly int HazardAttractId = Shader.PropertyToID("_HazardAttract");
        private static readonly List<AcidAttractor> ActiveList = new List<AcidAttractor>();

        public static IReadOnlyList<AcidAttractor> Active => ActiveList;

        private SpriteRenderer _renderer;
        private MaterialPropertyBlock _block;
        private float _strength;
        private Vector2 _direction;
        private Vector4 _written;

        public Collider2D Collider { get; private set; }

        private void Awake()
        {
            Collider = GetComponent<Collider2D>();
            _renderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            ActiveList.Add(this);
        }

        private void OnDisable()
        {
            ActiveList.Remove(this);
            _strength = 0f;
            Write(Vector4.zero);
        }

        /// <param name="worldDirection">Kabuktan havuz yüzeyine yön (dünya).</param>
        public void Offer(float strength, Vector2 worldDirection)
        {
            if (strength <= _strength) return;
            _strength = strength;
            _direction = worldDirection;
        }

        private void LateUpdate()
        {
            Vector4 value = Vector4.zero;
            if (_strength > 0f)
            {
                // Shader şekli nesne uzayında hesaplıyor; dönen tehlikede yön de o uzayda olmalı.
                Vector2 local = Quaternion.Inverse(transform.rotation) * _direction;
                local.Normalize();
                value = new Vector4(local.x, local.y, _strength, 0f);
            }
            _strength = 0f;
            Write(value);
        }

        private void Write(Vector4 value)
        {
            if (value == _written || _renderer == null) return;
            _written = value;
            _block ??= new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block);
            _block.SetVector(HazardAttractId, value);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
