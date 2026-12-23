using New_Scripts.Platform;
using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// Karakterin kinematik fizik islemlerini, carpisma cozumlemelerini ve zemin/duvar sensorlerini yonetir.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class KinematicPhysicsHandler : MonoBehaviour
    {
        [SerializeField] private LayerMask groundLayerMask;
        [SerializeField] private LayerMask oneWayPlatformLayerMask;
        [SerializeField] private float skinWidth = 0.02f;
        [SerializeField] private float groundedDistance = 0.05f;
        [SerializeField] private float boxShrinkOffset = 0.1f;
        [Tooltip("Hareket cast'lerinin kısaltması. 2 × skinWidth'ten küçük olmalı, yoksa oyuncu tam boyundaki boşluklara girer.")]
        [SerializeField] private float castShrinkOffset = 0.01f;
        [SerializeField] private float movementThreshold = 0.001f;

        public bool IsGrounded { get; private set; }
        public bool IsTouchingLeftWall { get; private set; }
        public bool IsTouchingRightWall { get; private set; }
        public bool IsTouchingCeiling { get; private set; }
        public int ClingingWallDirection { get; set; }

        /// <summary>
        /// Yerçekimi işareti (+1 aşağı, −1 yukarı). <see cref="IsGrounded"/> yerçekimi tarafındaki yüzeye,
        /// <see cref="IsTouchingCeiling"/> karşı taraftakine bakar. PlayerController yazar.
        /// </summary>
        public int GravitySign { get; set; } = 1;

        private Rigidbody2D _body;
        private BoxCollider2D _boxCollider;
        private readonly RaycastHit2D[] _hitBuffer = new RaycastHit2D[16];
        private readonly Collider2D[] _overlapBuffer = new Collider2D[16];
        private readonly float[] _cornerOffsets = new float[CornerCorrectionMath.MaxCandidates];

        // Eski *NonAlloc asiri yuklemeleri (layerMask + Physics2D.queriesHitTriggers) ile ayni
        // sonucu vermesi icin bu filtreler o davranisi bire bir tekrar eder.
        private ContactFilter2D _groundFilter;
        private ContactFilter2D _groundAndOneWayFilter;
        // Çarpışma sorguları oda duvarını (RoomWall) da görür; duvar/tavan/zemin sensörleri ve tırmanma görmez.
        private ContactFilter2D _collisionFilter;
        private ContactFilter2D _collisionAndOneWayFilter;

        private IMovingSurface _currentMovingSurface;
        private IMovingSurface _currentLeftMovingSurface;
        private IMovingSurface _currentRightMovingSurface;
        private IMovingSurface _lastMovingSurface;
        private int _groundAndOneWayMask;

        public IMovingSurface CurrentMovingSurface => _currentMovingSurface;
        public IMovingSurface CurrentLeftMovingSurface => _currentLeftMovingSurface;
        public IMovingSurface CurrentRightMovingSurface => _currentRightMovingSurface;
        public IMovingSurface LastMovingSurface => _lastMovingSurface;

        /// <summary>
        /// Oyuncuyu şu an taşıyan yüzey (Move'daki öncelik sırası: zemin, sonra tutunulan duvar), yoksa null.
        /// </summary>
        public IMovingSurface CurrentCarrier
        {
            get
            {
                if (IsGrounded && _currentMovingSurface != null) return _currentMovingSurface;
                if (ClingingWallDirection == -1) return _currentLeftMovingSurface;
                if (ClingingWallDirection == 1) return _currentRightMovingSurface;
                return null;
            }
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _boxCollider = GetComponent<BoxCollider2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _groundAndOneWayMask = groundLayerMask | oneWayPlatformLayerMask;
            _groundFilter = CreateQueryFilter(groundLayerMask);
            _groundAndOneWayFilter = CreateQueryFilter(_groundAndOneWayMask);
            int roomWallLayer = LayerMask.NameToLayer(New_Scripts.LevelChange.RoomExitMarker.WallLayerName);
            int roomWallMask = roomWallLayer >= 0 ? 1 << roomWallLayer : 0;
            _collisionFilter = CreateQueryFilter(groundLayerMask | roomWallMask);
            _collisionAndOneWayFilter = CreateQueryFilter(_groundAndOneWayMask | roomWallMask);
        }

        /// <summary>
        /// Kaldirilan *NonAlloc asiri yuklemelerinin layerMask davranisini ContactFilter2D olarak kurar.
        /// useTriggers bilerek Physics2D.queriesHitTriggers'a baglanir: eski cagrilar trigger'lari da
        /// donduruyordu ve dongulerdeki isTrigger atlamalari buna gore yazilmis.
        /// </summary>
        private static ContactFilter2D CreateQueryFilter(LayerMask layerMask)
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.useTriggers = Physics2D.queriesHitTriggers;
            filter.SetLayerMask(layerMask);
            return filter;
        }

        /// <param name="ceilingCornerCorrection">Yukari giderken tavan kosesine takilinca en fazla bu kadar yana kaydirir (0 = kapali).</param>
        /// <param name="dashCornerCorrection">Yatay hareket bir koseye takilinca en fazla bu kadar dikey kaydirir (0 = kapali).</param>
        public Vector2 Move(Vector2 deltaMovement, float ceilingCornerCorrection = 0f, float dashCornerCorrection = 0f)
        {
            Vector2 position = _body.position;
            Vector2 desiredMovement = deltaMovement;

            ResolvePenetrations(ref position);

            deltaMovement = ResolveHorizontalCollisions(position, deltaMovement);
            if (dashCornerCorrection > 0f)
                TryHorizontalCornerCorrection(ref position, ref deltaMovement, desiredMovement, dashCornerCorrection);
            position.x += deltaMovement.x;

            deltaMovement = ResolveVerticalCollisions(position, deltaMovement);
            if (ceilingCornerCorrection > 0f)
                TryCeilingCornerCorrection(ref position, ref deltaMovement, desiredMovement, ceilingCornerCorrection);
            position.y += deltaMovement.y;

            UpdateSensors(position);

            if (IsGrounded && _currentMovingSurface != null)
            {
                position += _currentMovingSurface.DeltaPosition;
            }
            else if (ClingingWallDirection == -1 && _currentLeftMovingSurface != null)
            {
                position += _currentLeftMovingSurface.DeltaPosition;
            }
            else if (ClingingWallDirection == 1 && _currentRightMovingSurface != null)
            {
                position += _currentRightMovingSurface.DeltaPosition;
            }

            _body.MovePosition(position);

            return deltaMovement / Time.fixedDeltaTime;
        }

        /// <summary>
        /// Sensörleri bulunduğu konumda yeniden okur. Yerçekimi işareti değişince eski yöne ait IsGrounded/IsTouchingCeiling
        /// bir fizik adımı bayat kalmasın diye çağrılır.
        /// </summary>
        public void RefreshSensors() => UpdateSensors(_body.position);

        /// <summary>Kutu (cilt payı kadar küçültülmüş) katı bir şeyle örtüşüyor mu; tek yönlü platform katı sayılmaz.
        /// Çömelikten kalkma yeri var mı sorusu.</summary>
        public bool OverlapsSolid(Vector2 center, Vector2 size)
        {
            int count = Physics2D.OverlapBox(center, size - Vector2.one * (skinWidth * 2f), 0f, _collisionFilter, _overlapBuffer);
            for (int i = 0; i < count; i++)
            {
                if (_overlapBuffer[i] != _boxCollider && !_overlapBuffer[i].isTrigger) return true;
            }

            return false;
        }

        /// <summary>
        /// Görünüm sorgusu (BA6, uçurum kenarı): noktanın altında (yerçekimi yönünde) <paramref name="depth"/> içinde
        /// basılabilir yüzey var mı. Zemin sensörüyle aynı katmanlar ve tek yönlü platform kuralı; trigger (diken) sayılmaz.
        /// Filtre burada kurulur: hayalet, Awake'i çalışmamış oyuncuyla da sorabilsin.
        /// </summary>
        public bool HasFooting(Vector2 point, int gravitySign, float depth)
        {
            var filter = CreateQueryFilter(groundLayerMask | oneWayPlatformLayerMask);
            int count = Physics2D.Raycast(point, new Vector2(0f, -gravitySign), filter, _hitBuffer, depth);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = _hitBuffer[i].collider;
                if (hit.isTrigger || hit == _boxCollider) continue;
                if (((1 << hit.gameObject.layer) & oneWayPlatformLayerMask) != 0
                    && (_hitBuffer[i].distance == 0 || gravitySign < 0 && hit.TryGetComponent<WorldFixedOneWay>(out _)))
                    continue;
                return true;
            }

            return false;
        }

        private void ResolvePenetrations(ref Vector2 position)
        {
            int overlapCount = Physics2D.OverlapBox(position + _boxCollider.offset, _boxCollider.bounds.size,
                0f, _collisionFilter, _overlapBuffer);

            for (int i = 0; i < overlapCount; i++)
            {
                Collider2D overlap = _overlapBuffer[i];
                if (overlap == _boxCollider || overlap.isTrigger) continue;

                ColliderDistance2D distance = Physics2D.Distance(_boxCollider, overlap);
                if (distance.isOverlapped)
                {
                    position += distance.normal * distance.distance;
                }
            }
        }

        private Vector2 ResolveHorizontalCollisions(Vector2 position, Vector2 movement)
        {
            if (Mathf.Abs(movement.x) < movementThreshold) return movement;

            float directionX = Mathf.Sign(movement.x);
            float distance = Mathf.Abs(movement.x) + skinWidth;
            Vector2 boxSize = _boxCollider.bounds.size;
            boxSize.y -= castShrinkOffset;

            int hitCount = Physics2D.BoxCast(position + _boxCollider.offset, boxSize, 0f,
                new Vector2(directionX, 0f), _collisionFilter, _hitBuffer, distance);

            float minDistance = float.MaxValue;
            bool validHit = false;

            for (int i = 0; i < hitCount; i++)
            {
                if (_hitBuffer[i].collider.isTrigger) continue;

                if (_hitBuffer[i].distance < minDistance)
                {
                    minDistance = _hitBuffer[i].distance;
                    validHit = true;
                }
            }

            if (validHit) movement.x = (minDistance - skinWidth) * directionX;
            return movement;
        }

        private Vector2 ResolveVerticalCollisions(Vector2 position, Vector2 movement)
        {
            if (Mathf.Abs(movement.y) < movementThreshold) return movement;

            float directionY = Mathf.Sign(movement.y);
            float distance = Mathf.Abs(movement.y) + skinWidth;
            Vector2 boxSize = _boxCollider.bounds.size;
            boxSize.x -= castShrinkOffset;

            int hitCount = Physics2D.BoxCast(position + _boxCollider.offset, boxSize, 0f,
                new Vector2(0f, directionY), _collisionAndOneWayFilter, _hitBuffer, distance);

            float minDistance = float.MaxValue;
            bool validHit = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hitCollider = _hitBuffer[i].collider;
                if (hitCollider.isTrigger) continue;

                bool isOneWay = ((1 << hitCollider.gameObject.layer) & oneWayPlatformLayerMask) != 0;

                if (isOneWay)
                {
                    // Tek yönlü platform yalnızca yerçekimi yönünde ilerlerken engeldir; dünya-sabit olan dünyada aşağı inerken.
                    int blockingSign = hitCollider.TryGetComponent<WorldFixedOneWay>(out _) ? 1 : GravitySign;
                    if (directionY * blockingSign > 0) continue;
                    if (_hitBuffer[i].distance == 0) continue;
                }

                if (_hitBuffer[i].distance < minDistance)
                {
                    minDistance = _hitBuffer[i].distance;
                    validHit = true;
                }
            }

            if (validHit) movement.y = (minDistance - skinWidth) * directionY;
            return movement;
        }

        /// <summary>
        /// Celeste UpwardCornerCorrection: yukari hareket tavana takildiysa, yana kaydirilmis bir konumdan daha fazla
        /// yukari gidilebiliyorsa oyuncuyu oraya kaydirir. Yatay hiza gore tek yon, yatay hiz yoksa iki yon denenir.
        /// Kaydirma konuma eklenir, hiza sayilmaz (Move'un dondurdugu hiz degismez).
        /// </summary>
        private void TryCeilingCornerCorrection(ref Vector2 position, ref Vector2 movement, Vector2 desired, float maxDistance)
        {
            // "Yukarı" = yerçekimine karşı yön.
            int g = GravitySign;
            if (desired.y * g <= movementThreshold || movement.y * g >= desired.y * g - movementThreshold) return;

            bool noHorizontal = Mathf.Abs(desired.x) < movementThreshold;
            int sign = desired.x > 0f && !noHorizontal ? 1 : -1;
            int count = CornerCorrectionMath.FillOffsets(maxDistance, sign, noHorizontal, _cornerOffsets);

            for (int i = 0; i < count; i++)
            {
                float offsetX = _cornerOffsets[i];
                if (!IsPathClear(ResolveHorizontalCollisions(position, new Vector2(offsetX, 0f)).x, offsetX)) continue;

                Vector2 shifted = new Vector2(position.x + offsetX, position.y);
                float upward = ResolveVerticalCollisions(shifted, new Vector2(0f, desired.y)).y;
                if (upward * g <= movement.y * g + movementThreshold) continue;

                position = shifted;
                movement.y = upward;
                return;
            }
        }

        /// <summary>
        /// Celeste DashCornerCorrection: yatay hareket bir koseye takildiysa, dikey kaydirilmis bir konumdan daha fazla
        /// ilerlenebiliyorsa oyuncuyu oraya kaydirir. Once dikey hizin yonu, dikey hiz yoksa (Celeste gibi) once asagi.
        /// </summary>
        private void TryHorizontalCornerCorrection(ref Vector2 position, ref Vector2 movement, Vector2 desired, float maxDistance)
        {
            if (Mathf.Abs(desired.x) < movementThreshold) return;
            if (Mathf.Abs(movement.x) >= Mathf.Abs(desired.x) - movementThreshold) return;

            int sign = desired.y > movementThreshold ? 1 : -1;
            int count = CornerCorrectionMath.FillOffsets(maxDistance, sign, true, _cornerOffsets);

            for (int i = 0; i < count; i++)
            {
                float offsetY = _cornerOffsets[i];
                if (!IsPathClear(ResolveVerticalCollisions(position, new Vector2(0f, offsetY)).y, offsetY)) continue;

                Vector2 shifted = new Vector2(position.x, position.y + offsetY);
                float forward = ResolveHorizontalCollisions(shifted, new Vector2(desired.x, 0f)).x;
                // Milimetrelik kazanç (köşeye hâlâ sürten aday) kabul edilirse oyuncu iki yükseklik arasında gidip gelir.
                if (Mathf.Abs(forward) <= Mathf.Abs(movement.x) + skinWidth) continue;

                position = shifted;
                movement.x = forward;
                return;
            }
        }

        private static bool IsPathClear(float resolved, float requested) => Mathf.Abs(resolved - requested) < 1e-5f;

        private void UpdateSensors(Vector2 position)
        {
            Vector2 horizontalBoxSize = _boxCollider.bounds.size;
            horizontalBoxSize.y -= boxShrinkOffset;

            int leftHitCount = Physics2D.BoxCast(position + _boxCollider.offset, horizontalBoxSize, 0f,
                Vector2.left, _groundFilter, _hitBuffer, skinWidth * 2f);
            IsTouchingLeftWall = HasValidSensorHit(leftHitCount, groundLayerMask);
            TryGetMovingSurface(leftHitCount, out _currentLeftMovingSurface);

            int rightHitCount = Physics2D.BoxCast(position + _boxCollider.offset, horizontalBoxSize, 0f,
                Vector2.right, _groundFilter, _hitBuffer, skinWidth * 2f);
            IsTouchingRightWall = HasValidSensorHit(rightHitCount, groundLayerMask);
            TryGetMovingSurface(rightHitCount, out _currentRightMovingSurface);

            Vector2 verticalBoxSize = _boxCollider.bounds.size;
            verticalBoxSize.x -= boxShrinkOffset;

            int groundHitCount = Physics2D.BoxCast(position + _boxCollider.offset, verticalBoxSize, 0f,
                new Vector2(0f, -GravitySign), _groundAndOneWayFilter, _hitBuffer, groundedDistance + skinWidth);

            IsGrounded = false;
            _currentMovingSurface = null;

            for (int i = 0; i < groundHitCount; i++)
            {
                Collider2D hitCollider = _hitBuffer[i].collider;
                if (hitCollider.isTrigger) continue;

                bool isOneWay = ((1 << hitCollider.gameObject.layer) & oneWayPlatformLayerMask) != 0;
                if (isOneWay && _hitBuffer[i].distance == 0) continue;
                // Dünya-sabit tek yönlü platformun alt yüzü (ters yerçekiminde yukarı cast) zemin sayılmaz.
                if (isOneWay && GravitySign < 0 && hitCollider.TryGetComponent<WorldFixedOneWay>(out _)) continue;

                IsGrounded = true;
                hitCollider.TryGetComponent(out _currentMovingSurface);
                break;
            }

            if (IsGrounded)
            {
                _lastMovingSurface = _currentMovingSurface;
            }
            else if (ClingingWallDirection == -1 && _currentLeftMovingSurface != null)
            {
                _lastMovingSurface = _currentLeftMovingSurface;
            }
            else if (ClingingWallDirection == 1 && _currentRightMovingSurface != null)
            {
                _lastMovingSurface = _currentRightMovingSurface;
            }

            int ceilingHitCount = Physics2D.BoxCast(position + _boxCollider.offset, verticalBoxSize, 0f,
                new Vector2(0f, GravitySign), _groundFilter, _hitBuffer, groundedDistance + skinWidth);
            IsTouchingCeiling = HasValidSensorHit(ceilingHitCount, groundLayerMask);
        }

        private bool HasValidSensorHit(int hitCount, LayerMask checkMask)
        {
            for (int i = 0; i < hitCount; i++)
            {
                if (!_hitBuffer[i].collider.isTrigger) return true;
            }

            return false;
        }

        private bool TryGetMovingSurface(int hitCount, out IMovingSurface movingSurface)
        {
            movingSurface = null;
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hitCollider = _hitBuffer[i].collider;
                if (hitCollider.isTrigger) continue;
                if (hitCollider.TryGetComponent(out movingSurface))
                {
                    return true;
                }
            }
            return false;
        }
    }
}