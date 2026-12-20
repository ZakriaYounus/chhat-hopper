using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The UI is designed for a portrait phone (1080 x 1920). On a portrait screen it matches the width;
/// on anything wider than 9:16 (a desktop window, a landscape browser) it matches the height instead,
/// so the whole UI stays on screen instead of being blown up and cut off.
/// </summary>
[RequireComponent(typeof(CanvasScaler))]
public class CanvasAspect : MonoBehaviour
{
    CanvasScaler scaler;
    int lastW, lastH;

    void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        Apply();
    }

    void Update()
    {
        if (Screen.width != lastW || Screen.height != lastH) Apply();
    }

    void Apply()
    {
        lastW = Screen.width;
        lastH = Screen.height;
        float aspect = lastH > 0 ? (float)lastW / lastH : 0.5625f;
        float design = scaler.referenceResolution.x / scaler.referenceResolution.y;
        scaler.matchWidthOrHeight = aspect > design ? 1f : 0f;
    }
}
