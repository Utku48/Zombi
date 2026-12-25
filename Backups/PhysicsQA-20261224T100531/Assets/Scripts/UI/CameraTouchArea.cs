using UnityEngine;
using UnityEngine.EventSystems;

// Sağ yarıdaki saydam alan, önündeki butonlara gelen dokunuşları almaz.
public class CameraTouchArea : MonoBehaviour, IPointerDownHandler, IDragHandler,
    IPointerUpHandler, IInitializePotentialDragHandler
{
    public PlayerCombat combat;

    const int NoPointer = int.MinValue;
    int pointerId = NoPointer;
    Vector2 movement;

    public void OnInitializePotentialDrag(PointerEventData data)
    {
        data.useDragThreshold = false;
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (pointerId != NoPointer || data.button != PointerEventData.InputButton.Left) return;
#if UNITY_EDITOR || UNITY_STANDALONE
        // Masaüstünde sol tık saldırı, sağ tuş kamera içindir.
        if (data.pointerId < 0)
        {
            if (combat && Input.touchCount == 0) combat.TryAttack();
            return;
        }
#endif
        pointerId = data.pointerId;
        movement = Vector2.zero;
    }

    public void OnDrag(PointerEventData data)
    {
        // Yalnızca kamerayı başlatan parmağın hareketini topla.
        if (data.pointerId == pointerId) movement += data.delta;
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (pointerId == data.pointerId) ResetTouch();
    }

    public Vector2 ReadMovement()
    {
        Vector2 delta = movement;
        movement = Vector2.zero;
        return delta;
    }

    void ResetTouch()
    {
        pointerId = NoPointer;
        movement = Vector2.zero;
    }

    void OnDisable() => ResetTouch();

    void OnApplicationFocus(bool focused)
    {
        if (!focused) ResetTouch();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) ResetTouch();
    }
}
