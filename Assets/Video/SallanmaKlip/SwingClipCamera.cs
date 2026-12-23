using UnityEngine;
using New_Scripts.Player;

/// <summary>
/// Tanıtım videosu kamerası: dikey kadrajda oyuncuyu yatayda yumuşak izler, gidiş yönüne biraz önden bakar.
/// Yükseklik sabit (oda boyu kadraja sığar), yatayda oda duvarlarının dışına çıkmaz.
/// Yalnızca SallanmaKlip sahnesinde kullanılır.
/// </summary>
public class SwingClipCamera : MonoBehaviour
{
    public PlayerController target;
    public float smoothTime = 0.22f;
    public float lookAheadPerSpeed = 0.12f;
    public float lookAheadMax = 2.5f;
    public float fixedY = 0f;
    public float minX = float.NegativeInfinity;
    public float maxX = float.PositiveInfinity;

    private Vector3 _vel;
    private float _lookAhead;

    private void Start()
    {
        if (target != null) transform.position = Goal(0f);
    }

    private Vector3 Goal(float lookAhead)
    {
        Vector2 p = target.PlayerRigidbody != null ? target.PlayerRigidbody.position : (Vector2)target.transform.position;
        return new Vector3(Mathf.Clamp(p.x + lookAhead, minX, maxX), fixedY, transform.position.z);
    }

    private void LateUpdate()
    {
        if (target == null || target.PlayerRigidbody == null) return;
        float wanted = Mathf.Clamp(target.Velocity.x * lookAheadPerSpeed, -lookAheadMax, lookAheadMax);
        _lookAhead = Mathf.Lerp(_lookAhead, wanted, 1f - Mathf.Exp(-3f * Time.deltaTime));
        transform.position = Vector3.SmoothDamp(transform.position, Goal(_lookAhead), ref _vel, smoothTime);
    }
}
