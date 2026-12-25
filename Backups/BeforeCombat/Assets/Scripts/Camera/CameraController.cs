using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public Transform target;
    public CameraTouchArea touchArea;

    [Header("Framing")]
    [Min(0.5f)] public float cameraDistance = 4.5f;
    public float targetHeight = 1.6f;
    public float shoulderOffset = 0.5f;
    [Range(30f, 100f)] public float fieldOfView = 65f;

    [Header("Look")]
    public float mouseSensitivity = 3f;
    public float touchSensitivity = 155f;
    public float minVerticalAngle = -30f;
    public float maxVerticalAngle = 65f;
    [Min(0.01f)] public float rotationSmoothTime = 0.055f;
    [Min(0.01f)] public float followSmoothTime = 0.045f;

    [Header("Collision")]
    [Min(0.1f)] public float collisionRadius = 0.25f;
    [Min(0.01f)] public float recoveryTime = 0.18f;
    public LayerMask obstacleLayers = Physics.DefaultRaycastLayers;

    readonly RaycastHit[] hits = new RaycastHit[12];
    Camera view;
    Vector3 pivot;
    Vector3 followVelocity;
    Vector2 look;
    Vector2 smoothLook;
    Vector2 lookVelocity;
    float currentDistance;
    float distanceVelocity;

    void Awake()
    {
        view = GetComponent<Camera>();
        view.fieldOfView = fieldOfView;
        pivot = target.position + Vector3.up * targetHeight;
        currentDistance = cameraDistance;
        // İlk açı sahnedeki kameradan gelir, karakter döndüğünde değişmez.
        look = new Vector2(transform.eulerAngles.y, Mathf.DeltaAngle(0f, transform.eulerAngles.x));
        smoothLook = look;
    }

    void Update()
    {
        Vector2 delta = Vector2.zero;
#if UNITY_EDITOR || UNITY_STANDALONE
        // Sağ fare tuşuyla ekranın herhangi bir yerinden bakış yönünü değiştir.
        if (Input.touchCount == 0 && Input.GetMouseButton(1) && !Input.GetMouseButtonDown(1))
        {
            delta.x = Input.GetAxisRaw("Mouse X");
            delta.y = Input.GetAxisRaw("Mouse Y");
            delta *= mouseSensitivity;
        }
#endif
        // Piksel farkını ekran yüksekliğine oranla. Bir kez daha deltaTime ile çarpma.
        if (touchArea)
            delta += touchArea.ReadMovement() * (touchSensitivity / Mathf.Max(1, Screen.height));

        look.x += delta.x;
        look.y = Mathf.Clamp(look.y - delta.y, minVerticalAngle, maxVerticalAngle);
    }

    void LateUpdate()
    {
        if (!Mathf.Approximately(view.fieldOfView, fieldOfView)) view.fieldOfView = fieldOfView;
        smoothLook = Vector2.SmoothDamp(smoothLook, look, ref lookVelocity, rotationSmoothTime);
        Quaternion rotation = Quaternion.Euler(smoothLook.y, smoothLook.x, 0f);

        Vector3 center = target.position + Vector3.up * targetHeight;
        pivot = Vector3.SmoothDamp(pivot, center, ref followVelocity, followSmoothTime);
        // Engel taramasının başlangıcı oyuncudan fazla geride kalmasın.
        pivot = center + Vector3.ClampMagnitude(pivot - center, 0.06f);

        Vector3 offset = rotation * new Vector3(shoulderOffset, 0f, -cameraDistance);
        Vector3 direction = offset.normalized;
        float allowed = FindClearDistance(direction, offset.magnitude);

        if (allowed < currentDistance)
        {
            // Duvar yaklaşınca hemen içeri çek, açılınca yumuşakça geri çık.
            currentDistance = allowed;
            distanceVelocity = 0f;
        }
        else
        {
            currentDistance = Mathf.SmoothDamp(currentDistance, allowed, ref distanceVelocity, recoveryTime);
        }

        transform.SetPositionAndRotation(pivot + direction * currentDistance, rotation);
    }

    float FindClearDistance(Vector3 direction, float distance)
    {
        int count = Physics.SphereCastNonAlloc(pivot, collisionRadius, direction, hits,
            distance, obstacleLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            if (hits[i].transform.IsChildOf(target)) continue;
            distance = Mathf.Min(distance, Mathf.Max(0f, hits[i].distance - 0.04f));
        }
        return distance;
    }
}
