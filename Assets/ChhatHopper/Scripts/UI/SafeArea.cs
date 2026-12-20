using UnityEngine;

/// <summary>Keeps this UI inside the phone's safe area (below the notch / camera cut-out).</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    RectTransform rt;
    Rect applied;

    void Awake() => rt = GetComponent<RectTransform>();

    void Update()
    {
        Rect safe = Screen.safeArea;
        if (safe == applied || Screen.width == 0 || Screen.height == 0) return;
        applied = safe;
        rt.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        rt.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
