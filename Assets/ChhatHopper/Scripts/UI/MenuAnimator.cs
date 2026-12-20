using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Brings the main menu to life: slow drift of the background art, the logo drops in and floats,
/// buttons slide in one after another, PLAY pulses with a light sweep, kites and clouds fly across
/// the sky, the painted jetpack flickers, the coin spins and sparkles rise like Basant confetti.
/// Uses unscaled time so it also runs while the game is paused.
/// </summary>
public class MenuAnimator : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] RectTransform background;
    [SerializeField] RectTransform logo;
    [SerializeField] RectTransform[] buttons;
    [SerializeField] RectTransform playButton;
    [SerializeField] RectTransform playShine;
    [SerializeField] RectTransform coinIcon;
    [SerializeField] RectTransform[] flames;
    [SerializeField] RectTransform skyLayer;
    [SerializeField] RectTransform sparkleLayer;

    [Header("Art")]
    [SerializeField] Sprite[] kiteSprites;
    [SerializeField] Sprite cloudSprite;
    [SerializeField] Sprite sparkleSprite;

    [Header("Tuning")]
    [SerializeField] int kiteCount = 6;
    [SerializeField] int cloudCount = 3;
    [SerializeField] int sparkleCount = 14;
    [SerializeField] float logoFloat = 14f;
    [SerializeField] float playPulse = 0.045f;
    [SerializeField] float shineEvery = 2.6f;

    class Flyer { public RectTransform rt; public float speed, sway, phase, baseY; }
    readonly List<Flyer> flyers = new List<Flyer>();
    readonly List<Flyer> sparkles = new List<Flyer>();
    Vector2 logoBase;
    Vector2[] buttonBase;
    Vector3 playScale;
    float t0;
    bool built;

    void Awake()
    {
        logoBase = logo.anchoredPosition;
        buttonBase = new Vector2[buttons.Length];
        for (int i = 0; i < buttons.Length; i++) buttonBase[i] = buttons[i].anchoredPosition;
        playScale = playButton.localScale;
    }

    void OnEnable()
    {
        StopAllCoroutines();
        StartCoroutine(Intro());
    }

    void BuildFlyers()
    {
        built = true;
        float w = skyLayer.rect.width, h = skyLayer.rect.height;
        for (int i = 0; i < cloudCount; i++)
            flyers.Add(NewFlyer(skyLayer, cloudSprite, Random.Range(260f, 420f), Random.Range(8f, 18f), 0f, h * Random.Range(0.32f, 0.45f), w, new Color(1f, 1f, 1f, 0.85f)));
        for (int i = 0; i < kiteCount; i++)
            flyers.Add(NewFlyer(skyLayer, kiteSprites[i % kiteSprites.Length], Random.Range(120f, 200f), -Random.Range(25f, 60f), Random.Range(10f, 25f), h * Random.Range(0.05f, 0.4f), w, Color.white));
        for (int i = 0; i < sparkleCount; i++)
        {
            var f = NewFlyer(sparkleLayer, sparkleSprite, Random.Range(10f, 22f), Random.Range(40f, 90f), Random.Range(8f, 20f), -sparkleLayer.rect.height * 0.5f, sparkleLayer.rect.width, RandomFestive());
            f.rt.anchoredPosition = new Vector2(Random.Range(-w * 0.5f, w * 0.5f), Random.Range(-h * 0.5f, h * 0.5f));
            sparkles.Add(f);
        }
    }

    static Color RandomFestive()
    {
        Color[] c = { new Color(1f, 0.85f, 0.3f, 0.8f), new Color(1f, 0.5f, 0.7f, 0.75f), new Color(0.5f, 1f, 0.6f, 0.7f), new Color(1f, 1f, 1f, 0.8f) };
        return c[Random.Range(0, c.Length)];
    }

    Flyer NewFlyer(RectTransform parent, Sprite s, float size, float speed, float sway, float y, float width, Color color)
    {
        var go = new GameObject(s ? s.name : "Flyer", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.sprite = s;
        img.color = color;
        img.raycastTarget = false;
        img.preserveAspect = true;
        var rt = (RectTransform)go.transform;
        float aspect = s ? s.rect.width / s.rect.height : 1f;
        rt.sizeDelta = new Vector2(size * aspect, size);
        rt.anchoredPosition = new Vector2(Random.Range(-width * 0.5f, width * 0.5f), y);
        return new Flyer { rt = rt, speed = speed, sway = sway, phase = Random.value * 10f, baseY = y };
    }

    IEnumerator Intro()
    {
        t0 = Time.unscaledTime;
        // Logo drops in from above with a bounce.
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            float k = UIPopIn.EaseOutBack(t / 0.7f);
            logo.anchoredPosition = logoBase + Vector2.up * (450f * (1f - k));
            logo.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, k);
            SlideButtons(t);
            yield return null;
        }
        // The first frame after a scene load can be long, so always land exactly on the final pose.
        logo.anchoredPosition = logoBase;
        logo.localScale = Vector3.one;
        // Finish the button slide.
        for (float t = 0.7f; t < 1.3f; t += Time.unscaledDeltaTime)
        {
            SlideButtons(t);
            yield return null;
        }
        SlideButtons(10f);
    }

    void SlideButtons(float t)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            float k = Mathf.Clamp01((t - 0.25f - i * 0.1f) / 0.45f);
            float e = UIPopIn.EaseOutBack(k);
            float fromX = (i % 2 == 0 ? -1f : 1f) * 1200f;
            buttons[i].anchoredPosition = buttonBase[i] + Vector2.right * (fromX * (1f - e));
        }
    }

    void Update()
    {
        float t = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;
        // Build the kites/clouds/sparkles once the canvas has its real size (not known in Awake).
        if (!built && skyLayer.rect.width > 1f) BuildFlyers();

        // Slow "Ken Burns" drift of the painting.
        background.localScale = Vector3.one * (1.06f + Mathf.Sin(t * 0.12f) * 0.03f);
        background.anchoredPosition = new Vector2(Mathf.Sin(t * 0.09f) * 18f, Mathf.Cos(t * 0.07f) * 12f);

        // Logo float once the intro is done.
        if (t - t0 > 0.7f)
        {
            logo.anchoredPosition = logoBase + Vector2.up * (Mathf.Sin(t * 1.6f) * logoFloat);
            logo.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.1f) * 2f);
        }

        // PLAY breathes and gets a light sweep every few seconds.
        playButton.localScale = playScale * (1f + Mathf.Sin(t * 3.2f) * playPulse);
        float sweep = Mathf.Repeat(t, shineEvery) / 0.6f;
        float half = playButton.rect.width * 0.5f + playShine.rect.width;
        playShine.anchoredPosition = new Vector2(Mathf.Lerp(-half, half, Mathf.Clamp01(sweep)), 0f);

        // Coin spin (squash the width like a turning coin).
        if (coinIcon) coinIcon.localScale = new Vector3(Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(t * 2.5f))), 1f, 1f);

        // Jetpack flames on the painted athlete flicker.
        for (int i = 0; i < flames.Length; i++)
        {
            float n = Mathf.PerlinNoise(t * 9f + i * 3.1f, 0f);
            flames[i].localScale = new Vector3(0.85f + n * 0.3f, 0.75f + n * 0.6f, 1f);
        }

        // Kites and clouds cross the sky, with a little sway; wrap around at the edges.
        float w = skyLayer.rect.width * 0.5f + 250f;
        foreach (var f in flyers)
        {
            var p = f.rt.anchoredPosition;
            p.x += f.speed * dt;
            if (p.x > w) p.x = -w;
            if (p.x < -w) p.x = w;
            p.y = f.baseY + Mathf.Sin(t * 0.8f + f.phase) * f.sway;
            f.rt.anchoredPosition = p;
            f.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f + f.phase) * (f.sway > 0f ? 10f : 0f));
        }

        // Sparkles rise and twinkle.
        float sh = sparkleLayer.rect.height * 0.5f;
        foreach (var s in sparkles)
        {
            var p = s.rt.anchoredPosition;
            p.y += s.speed * dt;
            p.x += Mathf.Sin(t * 1.5f + s.phase) * s.sway * dt;
            if (p.y > sh) p = new Vector2(Random.Range(-sparkleLayer.rect.width * 0.5f, sparkleLayer.rect.width * 0.5f), -sh);
            s.rt.anchoredPosition = p;
            s.rt.localScale = Vector3.one * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 3f + s.phase)));
        }
    }
}
