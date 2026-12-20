using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mock rewarded ad: a fake 3-second ad screen, then the reward. No real ad SDK.
/// Ethics: it only ever opens after the player chose YES, the close button is always visible,
/// and closing early simply gives no reward (no punishment).
/// </summary>
public class AdUI : MonoBehaviour
{
    [SerializeField] TMP_Text countdownText;
    [SerializeField] TMP_Text statusText;
    [SerializeField] Image progressFill;
    [SerializeField] Button closeButton;
    [SerializeField] RectTransform artwork;

    Action reward;
    bool finished;

    void Awake() => closeButton.onClick.AddListener(CloseEarly);

    public void Play(float seconds, Action onReward)
    {
        reward = onReward;
        finished = false;
        gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(Run(seconds));
    }

    IEnumerator Run(float seconds)
    {
        statusText.text = "Watch to the end to get 2x coins";
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            countdownText.text = Mathf.CeilToInt(seconds - t).ToString();
            progressFill.fillAmount = t / seconds;
            if (artwork) artwork.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3f) * 6f);
            yield return null;
        }
        finished = true;
        progressFill.fillAmount = 1f;
        countdownText.text = "OK";
        statusText.text = "Reward unlocked: coins doubled!";
        if (SoundFX.Instance) SoundFX.Instance.Play(SoundFX.Sfx.Reward);
        reward?.Invoke();
        reward = null;
        yield return new WaitForSecondsRealtime(1f);
        gameObject.SetActive(false);
    }

    void CloseEarly()
    {
        StopAllCoroutines();
        if (!finished) reward = null; // closed before the end: no reward, no penalty
        gameObject.SetActive(false);
    }
}
