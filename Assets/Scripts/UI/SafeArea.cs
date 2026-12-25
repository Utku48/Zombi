using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    RectTransform panel;
    Rect previousArea;
    Vector2Int previousSize;

    void Awake()
    {
        panel = (RectTransform)transform;
        ApplySafeArea();
    }

    void Update() => ApplySafeArea();

    void ApplySafeArea()
    {
        Rect area = Screen.safeArea;
        Vector2Int size = new Vector2Int(Screen.width, Screen.height);
        if (size.x <= 0 || size.y <= 0 || area.width <= 0 || area.height <= 0) return;
        if (area == previousArea && size == previousSize) return;

        // Çentik veya yön değiştiğinde sınırları yeniden hesapla.
        panel.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
        panel.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        previousArea = area;
        previousSize = size;
    }
}
