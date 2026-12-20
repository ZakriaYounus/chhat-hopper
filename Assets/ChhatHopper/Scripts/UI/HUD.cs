using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

/// <summary>
/// The in-run HUD (portrait): coins, distance, best, fuel bar, take-off timing bar, centre message,
/// pop-up texts and OK!/PERFECT! stickers (both from object pools), and the screen flash.
/// </summary>
public class HUD : MonoBehaviour
{
    [Header("Top bar")]
    [SerializeField] TMP_Text zoneText;
    [SerializeField] TMP_Text distanceText;
    [SerializeField] TMP_Text bestText;
    [SerializeField] TMP_Text coinsText;
    [SerializeField] Button pauseButton;

    [Header("Fuel bar")]
    [SerializeField] RectTransform fuelFill;
    [SerializeField] Image fuelFillImage;
    [SerializeField] Color fuelFullColor = new Color(0.95f, 0.66f, 0f);
    [SerializeField] Color fuelEmptyColor = new Color(0.91f, 0.29f, 0.54f);

    [Header("Timing bar")]
    [SerializeField] GameObject timingBar;
    [SerializeField] RectTransform goodZone;
    [SerializeField] RectTransform perfectZone;
    [SerializeField] RectTransform needle;

    [Header("Messages")]
    [SerializeField] TMP_Text centerText;
    [SerializeField] TMP_Text hintText;
    [SerializeField] RectTransform popupParent;
    [SerializeField] TMP_Text popupTemplate;
    [SerializeField] Image stickerTemplate;
    [SerializeField] Sprite okSprite;
    [SerializeField] Sprite perfectSprite;
    [SerializeField] Image flashImage;
    [SerializeField] float popupRise = 160f;
    [SerializeField] float popupDuration = 0.8f;
    [SerializeField] float flashFadeSpeed = 3f;

    ObjectPool<TMP_Text> textPool;
    ObjectPool<Image> stickerPool;

    public Button PauseButton => pauseButton;

    void Awake()
    {
        popupTemplate.gameObject.SetActive(false);
        stickerTemplate.gameObject.SetActive(false);
        textPool = new ObjectPool<TMP_Text>(
            () => Instantiate(popupTemplate, popupParent),
            t => t.gameObject.SetActive(true),
            t => t.gameObject.SetActive(false),
            t => Destroy(t.gameObject), false, 8, 32);
        stickerPool = new ObjectPool<Image>(
            () => Instantiate(stickerTemplate, popupParent),
            i => i.gameObject.SetActive(true),
            i => i.gameObject.SetActive(false),
            i => Destroy(i.gameObject), false, 4, 16);
    }

    public void Init(string zoneName, float goal, float best)
    {
        zoneText.text = $"{zoneName.ToUpper()}  ·  {goal:0} m";
        bestText.text = $"BEST {best:0} m";
        SetDistance(0f);
        SetFuel(1f);
        flashImage.color = Color.clear;
        SetHint("");
    }

    public void SetDistance(float metres) => distanceText.text = $"{metres:0} m";
    public void SetCoins(int coins) => coinsText.text = coins.ToString();
    public void SetBest(float best) => bestText.text = $"BEST {best:0} m";

    public void SetFuel(float fraction)
    {
        fraction = Mathf.Clamp01(fraction);
        fuelFill.anchorMax = new Vector2(fraction, 1f);
        fuelFillImage.color = Color.Lerp(fuelEmptyColor, fuelFullColor, fraction);
    }

    /// <summary>Positions are 0..1 along the bar.</summary>
    public void ConfigureTimingBar(float goodMin, float goodMax, float perfectMin, float perfectMax)
    {
        goodZone.anchorMin = new Vector2(goodMin, 0f);
        goodZone.anchorMax = new Vector2(goodMax, 1f);
        perfectZone.anchorMin = new Vector2(perfectMin, 0f);
        perfectZone.anchorMax = new Vector2(perfectMax, 1f);
        goodZone.offsetMin = goodZone.offsetMax = Vector2.zero;
        perfectZone.offsetMin = perfectZone.offsetMax = Vector2.zero;
    }

    public void SetTimingBarVisible(bool visible)
    {
        if (timingBar.activeSelf != visible) timingBar.SetActive(visible);
    }

    public void SetTimingNeedle(float t)
    {
        needle.anchorMin = needle.anchorMax = new Vector2(t, 0.5f);
        needle.anchoredPosition = Vector2.zero;
    }

    public void SetCenterMessage(string message)
    {
        if (centerText.text != message) centerText.text = message;
    }

    public void SetHint(string message)
    {
        if (hintText.text != message) hintText.text = message;
    }

    /// <summary>Floating text that punches in, rises and fades ("+FUEL", "50 m!"...). Pooled.</summary>
    public void Popup(string text, Color color, float scale = 1f, float yOffset = 0f)
    {
        TMP_Text t = textPool.Get();
        t.text = text;
        t.color = color;
        var rt = t.rectTransform;
        rt.anchoredPosition = popupTemplate.rectTransform.anchoredPosition + new Vector2(0f, yOffset);
        StartCoroutine(Animate(rt, scale, () => t.alpha, a => t.alpha = a, () => textPool.Release(t)));
    }

    /// <summary>The OK! / PERFECT! sticker art from the UI atlas. Pooled.</summary>
    public void Sticker(bool perfect)
    {
        Image img = stickerPool.Get();
        img.sprite = perfect ? perfectSprite : okSprite;
        img.SetNativeSize();
        var rt = img.rectTransform;
        rt.sizeDelta *= perfect ? 1.4f : 1.1f;
        rt.anchoredPosition = stickerTemplate.rectTransform.anchoredPosition;
        rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-8f, 8f));
        StartCoroutine(Animate(rt, 1f, () => img.color.a, a => img.color = new Color(1f, 1f, 1f, a), () => stickerPool.Release(img)));
    }

    IEnumerator Animate(RectTransform rt, float scale, System.Func<float> getAlpha, System.Action<float> setAlpha, System.Action done)
    {
        Vector2 start = rt.anchoredPosition;
        setAlpha(1f);
        for (float time = 0f; time < popupDuration; time += Time.unscaledDeltaTime)
        {
            float k = time / popupDuration;
            rt.anchoredPosition = start + Vector2.up * (popupRise * k);
            float punch = 1f + 0.45f * Mathf.Max(0f, 1f - k * 6f);
            rt.localScale = Vector3.one * (scale * punch);
            setAlpha(1f - k * k);
            yield return null;
        }
        done();
    }

    public void Flash(Color color) => flashImage.color = color;

    void Update()
    {
        if (flashImage.color.a > 0f)
        {
            Color c = flashImage.color;
            c.a = Mathf.MoveTowards(c.a, 0f, flashFadeSpeed * Time.unscaledDeltaTime);
            flashImage.color = c;
        }
    }
}
