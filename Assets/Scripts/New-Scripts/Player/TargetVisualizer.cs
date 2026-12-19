using UnityEngine;

namespace New_Scripts.Player
{
    /// <summary>
    /// FSM mantığından izole edilmiş, oyuncu girdisini ve NodeDetector sensörünü dinleyerek seçili hedeflerin üzerine görsel imleç (Reticle) yerleştiren sınıf.
    /// </summary>
    public class TargetVisualizer : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private PlayerController playerContext;
        [SerializeField] private NodeDetector nodeDetector;

        [Header("Reticles (UI / Visuals)")]
        [SerializeField] private Transform leftReticle;
        [SerializeField] private Transform rightReticle;

        private void LateUpdate()
        {
            Vector2 left = playerContext.AimStick(ActiveArm.Left);
            Vector2 right = playerContext.AimStick(ActiveArm.Right);
            // Assisted modda nişangâhın yerini hedef işareti alır; yalnızca eğik sağ stickte sağınki geri gelir (K2).
            if (playerContext.IsAssistedAim)
            {
                left = Vector2.zero;
                if (!PlayerController.IsAimOverride(right)) right = Vector2.zero;
            }

            UpdateReticle(leftReticle, left, playerContext.LeftAnchor);
            UpdateReticle(rightReticle, right, playerContext.RightAnchor);
        }

        private void UpdateReticle(Transform reticle, Vector2 aimDirection, Vector2? activeAnchor)
        {
            if (reticle == null) return;

            if (activeAnchor.HasValue)
            {
                if (reticle.gameObject.activeSelf) reticle.gameObject.SetActive(false);
                return;
            }

            if (aimDirection.sqrMagnitude > 0.01f && 
                nodeDetector.TryFindBestNode(aimDirection, playerContext.PlayerRigidbody.position, out Vector2 bestNodePos))
            {
                if (!reticle.gameObject.activeSelf) reticle.gameObject.SetActive(true);
                
                reticle.position = bestNodePos;
            }
            else
            {
                if (reticle.gameObject.activeSelf) reticle.gameObject.SetActive(false);
            }
        }
    }
}