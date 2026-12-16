/// <summary>
/// Karakterin etrafındaki kanca noktalarını tarayan, ContactFilter2D ile optimize edilmiş açısal (Dot Product) ve görüş açısı (Line of Sight) testleri yapan bağımsız sensör sınıfı.
/// </summary>
using Unity.Profiling;
using UnityEngine;

namespace New_Scripts.Player
{
    public class NodeDetector : MonoBehaviour
    {
        [SerializeField] private float detectionRadius = 15f;
        [SerializeField] private float minimumDotProduct = 0.5f;
        [SerializeField] private LayerMask nodeLayerMask;
        [SerializeField] private LayerMask obstacleLayerMask;

        private readonly Collider2D[] colliders = new Collider2D[10];
        private static readonly ProfilerMarker detectionProfilerMarker = new ProfilerMarker("NodeDetection");
        
        // Assisted modun her adımda çalışan araması için (docs/otomatik-nisan-plani.md).
        private readonly Vector2[] autoPositions = new Vector2[10];
        private readonly Transform[] autoNodes = new Transform[10];
        private readonly RaycastHit2D[] autoObstacleHits = new RaycastHit2D[1];

        private ContactFilter2D nodeContactFilter;
        private ContactFilter2D obstacleContactFilter;

        /// <summary>Kanca menzili (dünya birimi); menzili gösteren görseller buradan okur.</summary>
        public float DetectionRadius => detectionRadius;

#if UNITY_EDITOR
        /// <summary>Node sayılan katmanlar; editör araçları "node" tanımını buradan okur.</summary>
        public LayerMask NodeLayers => nodeLayerMask;
#endif

        private void Awake()
        {
            nodeContactFilter = new ContactFilter2D();
            nodeContactFilter.SetLayerMask(nodeLayerMask);
            nodeContactFilter.useLayerMask = true;
            nodeContactFilter.useTriggers = true;

            obstacleContactFilter = new ContactFilter2D();
            obstacleContactFilter.SetLayerMask(obstacleLayerMask);
            obstacleContactFilter.useLayerMask = true;
            obstacleContactFilter.useTriggers = true;
        }

        public bool TryFindBestNode(Vector2 aimDirection, Vector2 origin, out Vector2 bestNodePosition)
        {
            return TryFindBestNode(aimDirection, origin, out bestNodePosition, out _);
        }

        /// <summary>En iyi node'un konumu ve Transform'u (hareketli node'u izlemek için).</summary>
        public bool TryFindBestNode(Vector2 aimDirection, Vector2 origin, out Vector2 bestNodePosition, out Transform bestNode)
        {
            detectionProfilerMarker.Begin();
            
            bestNodePosition = Vector2.zero;
            bestNode = null;
            
            if (aimDirection.sqrMagnitude < 0.01f)
            {
                detectionProfilerMarker.End();
                return false;
            }

            Vector2 normalizedAim = aimDirection.normalized;
            int count = Physics2D.OverlapCircle(origin, detectionRadius, nodeContactFilter, colliders);
            
            float highestDot = -1f;
            bool nodeFound = false;
            RaycastHit2D[] obstacleHits = new RaycastHit2D[1];

            for (int i = 0; i < count; i++)
            {
                Vector2 nodePos = colliders[i].transform.position;
                Vector2 directionToNode = (nodePos - origin).normalized;
                float dotProduct = Vector2.Dot(normalizedAim, directionToNode);

                if (dotProduct >= minimumDotProduct && dotProduct > highestDot)
                {
                    float distanceToNode = Vector2.Distance(origin, nodePos);
                    int obstacleCount = Physics2D.Raycast(origin, directionToNode, obstacleContactFilter, obstacleHits, distanceToNode);

                    if (obstacleCount == 0)
                    {
                        highestDot = dotProduct;
                        bestNodePosition = nodePos;
                        bestNode = colliders[i].transform;
                        nodeFound = true;
                    }
                }
            }

            detectionProfilerMarker.End();
            return nodeFound;
        }

        /// <summary>
        /// Assisted mod: menzildeki, arada engel olmayan node'lardan <see cref="AutoNodeTargeting"/> seçimi.
        /// <paramref name="heldPoint"/> (öbür kolun tuttuğu node) atlanır; başka aday yoksa ona düşülür.
        /// </summary>
        public bool TryFindAutoNode(Vector2 origin, Vector2 velocity, Vector2? heldPoint, float heldRadius,
            Transform current, float velocityBias, float switchRatio, out Vector2 position, out Transform node)
        {
            detectionProfilerMarker.Begin();

            int hitCount = Physics2D.OverlapCircle(origin, detectionRadius, nodeContactFilter, colliders);
            int count = 0;
            int currentIndex = -1;
            for (int i = 0; i < hitCount; i++)
            {
                Vector2 nodePos = colliders[i].transform.position;
                Vector2 toNode = nodePos - origin;
                if (Physics2D.Raycast(origin, toNode.normalized, obstacleContactFilter, autoObstacleHits, toNode.magnitude) > 0)
                    continue;

                if (colliders[i].transform == current) currentIndex = count;
                autoPositions[count] = nodePos;
                autoNodes[count] = colliders[i].transform;
                count++;
            }

            int pick = AutoNodeTargeting.Pick(origin, velocity, autoPositions, count, currentIndex, heldPoint,
                heldRadius, velocityBias, switchRatio);
            if (pick < 0 && heldPoint.HasValue)
                pick = AutoNodeTargeting.Pick(origin, velocity, autoPositions, count, currentIndex, null, 0f,
                    velocityBias, switchRatio);

            position = pick >= 0 ? autoPositions[pick] : Vector2.zero;
            node = pick >= 0 ? autoNodes[pick] : null;
            detectionProfilerMarker.End();
            return pick >= 0;
        }
    }
}