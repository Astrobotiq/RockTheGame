using New_Scripts.Player;
using UnityEngine;

namespace New_Scripts.Gravity
{
    /// <summary>
    /// Oyuncunun yönünü içinde olduğu bölgelerden türetir: en son girilen bölgenin o anki yönü, yoksa Down.
    /// PlayerController her fizik adımında <see cref="Refresh"/> çağırır. Trigger callback'leri kullanılmaz: bir adım
    /// gecikmeli yön, sınırda salınan oyuncunun hızını büyütür; sorgu o adımın konumunu okur.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(BoxCollider2D))]
    public class GravityZoneTracker : MonoBehaviour
    {
        private readonly GravityZoneSelection<GravityZone> _selection = new GravityZoneSelection<GravityZone>();
        private readonly Collider2D[] _hits = new Collider2D[16];
        private readonly GravityZone[] _inside = new GravityZone[16];

        private PlayerController _player;
        private BoxCollider2D _box;
        private Rigidbody2D _body;
        // Bölgelerden türeyen son işaret. Yalnızca bu değişince yazılır: bölge yokken elle verilen işaret ezilmez.
        private int _derivedSign = 1;

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _box = GetComponent<BoxCollider2D>();
            _body = GetComponent<Rigidbody2D>();
        }

        public void Refresh()
        {
            int sign = Collect(_body.position);
            if (sign == _derivedSign) return;

            _derivedSign = sign;
            _player.SetGravitySign(sign);
        }

        /// <summary>Işınlanmadan sonra (respawn, ceza): giriş sırası unutulur, yön konumdan yeniden türetilip yazılır.
        /// Konum transform'dan okunur: rigidbody henüz eşitlenmemiş olabilir.</summary>
        public void Recompute()
        {
            _selection.Clear();
            _derivedSign = Collect(transform.position);
            _player.SetGravitySign(_derivedSign);
        }

        private int Collect(Vector2 position)
        {
            ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
            int hitCount = Physics2D.OverlapBox(position + _box.offset, _box.bounds.size, 0f, filter, _hits);

            int insideCount = 0;
            for (int i = 0; i < hitCount; i++)
            {
                if (_hits[i].TryGetComponent(out GravityZone zone)) _inside[insideCount++] = zone;
            }

            // Çıkılanlar (kapanan ve yok edilenler dahil) listeden düşer.
            for (int i = _selection.Items.Count - 1; i >= 0; i--)
            {
                GravityZone known = _selection.Items[i];
                if (System.Array.IndexOf(_inside, known, 0, insideCount) < 0) _selection.Exit(known);
            }

            // Yalnızca yeni girilenler sona eklenir; içinde kalınanların sırası korunur.
            for (int i = 0; i < insideCount; i++)
            {
                if (!Contains(_inside[i])) _selection.Enter(_inside[i]);
            }

            return _selection.TryGetActive(out GravityZone active) ? active.Current.ToSign() : 1;
        }

        private bool Contains(GravityZone zone)
        {
            for (int i = 0; i < _selection.Items.Count; i++)
            {
                if (_selection.Items[i] == zone) return true;
            }

            return false;
        }
    }
}
