using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Juice for every button: squish on press, pop back on release, click sound.</summary>
public class UIButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] float pressedScale = 0.92f;
    [SerializeField] float speed = 18f;
    [Tooltip("Optional: scale this instead of the button itself (for invisible buttons over baked art).")]
    [SerializeField] Transform target;

    Vector3 baseScale;
    float goal = 1f;

    public void SetTarget(Transform t) => target = t;

    void Awake()
    {
        if (!target) target = transform;
        baseScale = target.localScale;
    }

    bool active; // only touch the scale while pressed / returning, so other animations (pulse, pop-in) are not fought

    public void OnPointerDown(PointerEventData e)
    {
        if (!active) baseScale = target.localScale;
        active = true;
        goal = pressedScale;
        if (SoundFX.Instance) SoundFX.Instance.Play(SoundFX.Sfx.Click);
    }

    public void OnPointerUp(PointerEventData e) => goal = 1f;
    public void OnPointerExit(PointerEventData e) => goal = 1f;

    void OnDisable()
    {
        goal = 1f;
        if (active && target) target.localScale = baseScale;
        active = false;
    }

    void Update()
    {
        if (!active) return;
        // Unscaled: buttons must still animate while the game is paused (timeScale = 0).
        float s = Mathf.Lerp(target.localScale.x / Mathf.Max(0.0001f, baseScale.x), goal, speed * Time.unscaledDeltaTime);
        target.localScale = baseScale * s;
        if (goal >= 1f && Mathf.Abs(s - 1f) < 0.002f)
        {
            target.localScale = baseScale;
            active = false;
        }
    }
}
