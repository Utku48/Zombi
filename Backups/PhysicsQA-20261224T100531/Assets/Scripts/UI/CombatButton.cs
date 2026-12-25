using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class CombatButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, ICancelHandler
{
    public PlayerCombat combat;
    public bool defense;

    const int NoPointer = int.MinValue;
    int pointerId = NoPointer;
    Image icon;
    Vector3 originalScale;
    Color originalColor;
    float press;

    void Awake()
    {
        icon = GetComponent<Image>();
        icon.alphaHitTestMinimumThreshold = 0.12f;
        originalScale = transform.localScale;
        originalColor = icon.color;
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (pointerId != NoPointer || data.button != PointerEventData.InputButton.Left) return;
        pointerId = data.pointerId;
        if (defense) combat.SetDefenseHeld(true);
        else combat.TryAttack();
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.pointerId == pointerId) Release();
    }

    void LateUpdate()
    {
        bool active = defense ? combat.IsBlocking : combat.IsAttacking;
        float target = pointerId != NoPointer || active ? 1f : 0f;
        if (press == target) return;
        press = Mathf.MoveTowards(press, target, Time.unscaledDeltaTime * (target > 0f ? 18f : 9f));
        transform.localScale = originalScale * (1f - press * 0.095f);
        icon.color = Color.Lerp(originalColor, Color.white, press);
    }

    void Release()
    {
        pointerId = NoPointer;
        if (defense && combat) combat.SetDefenseHeld(false);
    }

    public void OnCancel(BaseEventData data) => Release();

    void OnDisable()
    {
        Release();
        if (!icon) return;
        press = 0f;
        transform.localScale = originalScale;
        icon.color = originalColor;
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused) Release();
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) Release();
    }
}
