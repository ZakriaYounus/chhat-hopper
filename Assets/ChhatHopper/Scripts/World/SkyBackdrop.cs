using UnityEngine;

/// <summary>
/// A gradient sky behind the whole level (deep blue at the top fading into the hazy horizon / fog colour),
/// drawn as a big unlit sprite that follows the camera. Each zone sets its own colours (dusk for Shahi Qila).
/// </summary>
[RequireComponent(typeof(Camera))]
public class SkyBackdrop : MonoBehaviour
{
    [SerializeField] Material spriteMaterial;
    [SerializeField] Color top = new Color32(0x3C, 0x9E, 0xF0, 0xFF);
    [SerializeField] Color horizon = new Color32(0xC9, 0xE8, 0xFF, 0xFF);
    [Tooltip("Where the horizon colour sits on the screen (0 = bottom, 1 = top).")]
    [SerializeField, Range(0f, 1f)] float horizonHeight = 0.45f;
    [SerializeField] float distanceFactor = 0.92f;

    SpriteRenderer sky;
    Texture2D tex;
    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        var go = new GameObject("SkyGradient");
        go.transform.SetParent(transform, false);
        sky = go.AddComponent<SpriteRenderer>();
        if (spriteMaterial) sky.sharedMaterial = spriteMaterial;
        sky.sortingOrder = -1000;
        tex = new Texture2D(2, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        sky.sprite = Sprite.Create(tex, new Rect(0, 0, 2, 256), new Vector2(0.5f, 0.5f), 100f);
        Paint();
    }

    public void SetColors(Color topColor, Color horizonColor)
    {
        top = topColor;
        horizon = horizonColor;
        if (tex) Paint();
    }

    void Paint()
    {
        for (int y = 0; y < 256; y++)
        {
            float t = y / 255f;
            // below the horizon line the haze stays flat, above it blends smoothly to the top colour
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(horizonHeight - 0.1f, 1f, t));
            Color c = Color.Lerp(horizon, top, k);
            tex.SetPixel(0, y, c);
            tex.SetPixel(1, y, c);
        }
        tex.Apply();
    }

    void LateUpdate()
    {
        // Keep the gradient filling the view, just in front of the far clip plane.
        float d = cam.farClipPlane * distanceFactor;
        float h = 2f * d * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float w = h * cam.aspect;
        var t = sky.transform;
        t.localPosition = new Vector3(0f, 0f, d);
        t.localRotation = Quaternion.identity;
        t.localScale = new Vector3(w / 0.02f * 1.1f, h / 2.56f * 1.1f, 1f);
    }
}
