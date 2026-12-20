using System.Collections;
using UnityEngine;

/// <summary>Juice: every time this panel is shown it pops in (scale with a small overshoot + fade).</summary>
public class UIPopIn : MonoBehaviour
{
    [SerializeField] float delay;
    [SerializeField] float duration = 0.35f;
    [SerializeField] float startScale = 0.6f;

    CanvasGroup group;
    Vector3 baseScale = Vector3.one;
    bool captured;

    public void SetDelay(float seconds) => delay = seconds;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (!group) group = gameObject.AddComponent<CanvasGroup>();
        baseScale = transform.localScale;
        captured = true;
    }

    void OnEnable()
    {
        if (!captured) return;
        StopAllCoroutines();
        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        transform.localScale = baseScale * startScale;
        group.alpha = 0f;
        for (float t = 0f; t < delay; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            transform.localScale = baseScale * Mathf.LerpUnclamped(startScale, 1f, EaseOutBack(k));
            group.alpha = Mathf.Clamp01(k * 2.5f);
            yield return null;
        }
        transform.localScale = baseScale;
        group.alpha = 1f;
    }

    public static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
