using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
public class MobileJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler,
    IPointerUpHandler, IInitializePotentialDragHandler
{
    public RectTransform handle;
    [Min(1f)] public float radius = 100f;
    [Range(0f, 0.5f)] public float deadZone = 0.1f;

    public Vector2 InputVector { get; private set; }
    public bool IsHeld => pointerId != NoPointer;

    const int NoPointer = int.MinValue;
    int pointerId = NoPointer;
    RectTransform background;
    Vector2 handleTarget;

    void Awake()
    {
        background = (RectTransform)transform;
    }

    public void OnInitializePotentialDrag(PointerEventData data)
    {
        data.useDragThreshold = false;
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (IsHeld || data.button != PointerEventData.InputButton.Left) return;
        pointerId = data.pointerId;
        OnDrag(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (data.pointerId != pointerId) return;

        // Ekran pikselini Canvas üzerindeki yerel konuma çevir.
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background, data.position, data.pressEventCamera, out Vector2 local)) return;

        Vector2 stick = Vector2.ClampMagnitude(local / radius, 1f);
        handleTarget = stick * radius;

        // Ölü bölgeden sonra hızı sıfırdan bire kadar kademeli artır.
        float amount = Mathf.InverseLerp(deadZone, 1f, stick.magnitude);
        InputVector = stick.normalized * amount;
    }

    void LateUpdate()
    {
        float blend = 1f - Mathf.Exp(-32f * Time.unscaledDeltaTime);
        handle.anchoredPosition = Vector2.Lerp(handle.anchoredPosition, handleTarget, blend);
        if ((handle.anchoredPosition - handleTarget).sqrMagnitude < 0.01f)
            handle.anchoredPosition = handleTarget;
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (pointerId == data.pointerId) Release();
    }

    void Release()
    {
        pointerId = NoPointer;
        handleTarget = Vector2.zero;
        InputVector = Vector2.zero;
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused) Release();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) Release();
    }

    void OnDisable()
    {
        Release();
        if (handle) handle.anchoredPosition = Vector2.zero;
    }
}
