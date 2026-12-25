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
    public float horizontalSensitivity = 1f;
    public float verticalSensitivity = 0.85f;
    public float minVerticalAngle = -30f;
    public float maxVerticalAngle = 65f;
    [Min(0.01f)] public float rotationSmoothTime = 0.048f;
    [Min(0.01f)] public float followSmoothTime = 0.045f;

    [Header("Collision")]
    [Min(0.1f)] public float collisionRadius = 0.25f;
    [Min(0.01f)] public float recoveryTime = 0.18f;
    public LayerMask obstacleLayers = Physics.DefaultRaycastLayers;

    readonly RaycastHit[] hits = new RaycastHit[12];
    Camera view;
    Vector2 look;
    Vector2 smoothLook;
    Vector2 lookVelocity;
    float pivotHeight;
    float heightVelocity;
    float currentDistance;
    float distanceVelocity;

    void Awake()
    {
        view = GetComponent<Camera>();
        view.fieldOfView = fieldOfView;
        pivotHeight = target.position.y + targetHeight;
        currentDistance = new Vector2(cameraDistance, shoulderOffset).magnitude;
        look = new Vector2(transform.eulerAngles.y, Mathf.DeltaAngle(0f, transform.eulerAngles.x));
        smoothLook = look;
    }

    void Update()
    {
        Vector2 delta = Vector2.zero;
        if (touchArea)
            delta = touchArea.ReadMovement() * (touchSensitivity / Mathf.Max(1, Screen.height));
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.touchCount == 0) delta += ReadMouse();
#endif
        // Yatay açı karakterden bağımsızdır. Dikey açıyı sınırla.
        look.x += delta.x * horizontalSensitivity;
        look.y = Mathf.Clamp(look.y - delta.y * verticalSensitivity, minVerticalAngle, maxVerticalAngle);
    }

#if UNITY_EDITOR || UNITY_STANDALONE
    bool mouseLocked;
    int skipUntilFrame;

    Vector2 ReadMouse()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || !Input.GetMouseButton(1))
        {
            ReleaseMouse();
            return Vector2.zero;
        }

        if (Input.GetMouseButtonDown(1)) CaptureMouse();

        if (!mouseLocked || Time.frameCount <= skipUntilFrame) return Vector2.zero;
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            ReleaseMouse();
            return Vector2.zero;
        }
        return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * mouseSensitivity;
    }

    void CaptureMouse()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        mouseLocked = true;
        // İmleç merkeze taşınırken oluşan ilk farkı kullanma.
        skipUntilFrame = Time.frameCount + 1;
    }

    void ReleaseMouse()
    {
        if (!mouseLocked) return;
        mouseLocked = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        look = smoothLook;
        lookVelocity = Vector2.zero;
    }

    void OnDisable() => ReleaseMouse();
    void OnApplicationFocus(bool focused)
    {
        if (!focused) ReleaseMouse();
    }
    void OnApplicationPause(bool paused)
    {
        if (paused) ReleaseMouse();
    }
#endif

    void LateUpdate()
    {
        if (!Mathf.Approximately(view.fieldOfView, fieldOfView)) view.fieldOfView = fieldOfView;
        smoothLook = Vector2.SmoothDamp(smoothLook, look, ref lookVelocity, rotationSmoothTime);
        Quaternion rotation = Quaternion.Euler(smoothLook.y, smoothLook.x, 0f);

        // Rigidbody yatay hareketi zaten yumuşatır. Sadece basamak yüksekliğini filtrele.
        Vector3 pivot = target.position + Vector3.up * targetHeight;
        pivotHeight = Mathf.SmoothDamp(pivotHeight, pivot.y, ref heightVelocity, followSmoothTime);
        pivot.y = pivotHeight;
        Vector3 offset = rotation * new Vector3(shoulderOffset, 0f, -cameraDistance);
        float length = offset.magnitude;
        Vector3 direction = offset / length;
        float allowed = FindClearDistance(pivot, direction, length);

        // Duvarın içine girmeden yaklaş. Küçük temas değişimlerinde ileri geri zıplama.
        if (allowed < currentDistance)
        {
            currentDistance = allowed;
            distanceVelocity = 0f;
        }
        else if (allowed - currentDistance > 0.025f || allowed >= length)
        {
            currentDistance = Mathf.SmoothDamp(currentDistance, allowed, ref distanceVelocity, recoveryTime);
        }

        transform.SetPositionAndRotation(pivot + direction * currentDistance, rotation);
    }

    float FindClearDistance(Vector3 pivot, Vector3 direction, float distance)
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
