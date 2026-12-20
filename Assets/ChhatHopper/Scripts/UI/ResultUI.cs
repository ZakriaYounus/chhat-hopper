using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Win and Lose screens (atlas cards with live numbers on top). Shows distance, best, coins earned,
/// stars, and the buttons: 2x coins (mock ad), Next / Collect, Retry, Shop, Menu.
/// </summary>
public class ResultUI : MonoBehaviour
{
    [Header("Win card")]
    [SerializeField] GameObject winGroup;
    [SerializeField] TMP_Text winDistanceText;
    [SerializeField] TMP_Text winBestText;
    [SerializeField] TMP_Text winCoinsText;
    [SerializeField] Image[] winStars;
    [SerializeField] TMP_Text winStarRuleText;
    [SerializeField] Button winDoubleButton;
    [SerializeField] Button winCollectButton;
    [SerializeField] TMP_Text winCollectHint;

    [Header("Lose card")]
    [SerializeField] GameObject loseGroup;
    [SerializeField] TMP_Text loseDistanceText;
    [SerializeField] TMP_Text loseBestText;
    [SerializeField] TMP_Text loseCoinsText;
    [SerializeField] TMP_Text loseReasonText;
    [SerializeField] Button loseRetryButton;
    [SerializeField] Button loseMenuButton;
    [SerializeField] Button loseDoubleButton;

    [Header("Shared row")]
    [SerializeField] Button retryButton;
    [SerializeField] Button shopButton;
    [SerializeField] Button menuButton;
    [SerializeField] Color starOffColor = new Color(0.2f, 0.15f, 0.3f, 0.85f);

    [SerializeField] UIManager ui;
    int earned;
    bool doubled;

    void Awake()
    {
        winDoubleButton.onClick.AddListener(AskDouble);
        loseDoubleButton.onClick.AddListener(AskDouble);
        winCollectButton.onClick.AddListener(() => GameManager.Instance.NextZoneOrMenu());
        loseRetryButton.onClick.AddListener(() => GameManager.Instance.Retry());
        loseMenuButton.onClick.AddListener(() => GameManager.Instance.GoToMenu());
        retryButton.onClick.AddListener(() => GameManager.Instance.Retry());
        shopButton.onClick.AddListener(ui.OpenShop);
        menuButton.onClick.AddListener(() => GameManager.Instance.GoToMenu());
    }

    public void Show(bool won, string reason, float distance, float best, bool newBest, int coinsEarned, int stars, string starRule, bool hasNextZone)
    {
        gameObject.SetActive(true);
        winGroup.SetActive(won);
        loseGroup.SetActive(!won);
        earned = coinsEarned;
        doubled = false;
        string bestLine = newBest ? $"Best: {best:0} m  <color=#F2A900>NEW!</color>" : $"Best: {best:0} m";

        if (won)
        {
            winDistanceText.text = $"Distance: <color=#FFD23F>{distance:0} m</color>";
            winBestText.text = bestLine;
            for (int i = 0; i < winStars.Length; i++) winStars[i].color = i < stars ? Color.white : starOffColor;
            StopAllCoroutines();
            StartCoroutine(PopStars(stars));
            winStarRuleText.text = starRule;
            winCollectHint.text = hasNextZone ? "COLLECT = next zone" : "COLLECT = back to menu";
        }
        else
        {
            loseDistanceText.text = $"Distance: <color=#FFD23F>{distance:0} m</color>";
            loseBestText.text = bestLine;
            loseReasonText.text = reason;
        }
        UpdateCoins();
        winDoubleButton.interactable = loseDoubleButton.interactable = coinsEarned > 0;
    }

    /// <summary>Juice: the stars pop in one after another with a rising chime.</summary>
    System.Collections.IEnumerator PopStars(int earnedStars)
    {
        foreach (var s in winStars) s.transform.localScale = Vector3.zero;
        yield return new WaitForSecondsRealtime(0.35f);
        for (int i = 0; i < winStars.Length; i++)
        {
            bool earned = i < earnedStars;
            if (earned && SoundFX.Instance) SoundFX.Instance.Play(SoundFX.Sfx.Perfect, 1f + i * 0.15f);
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                winStars[i].transform.localScale = Vector3.one * UIPopIn.EaseOutBack(t / 0.3f) * (earned ? 1f : 0.8f);
                yield return null;
            }
            winStars[i].transform.localScale = Vector3.one * (earned ? 1f : 0.8f);
            yield return new WaitForSecondsRealtime(0.12f);
        }
    }

    void UpdateCoins()
    {
        string text = doubled ? $"+{earned}  <size=60%>(x2!)</size>" : $"+{earned}";
        winCoinsText.text = text;
        loseCoinsText.text = $"Coins {text}";
    }

    void AskDouble()
    {
        if (doubled) return;
        ui.ConfirmAndWatchAd(() =>
        {
            GameManager.Instance.GiveAdReward(earned);
            earned *= 2;
            doubled = true;
            UpdateCoins();
            winDoubleButton.interactable = loseDoubleButton.interactable = false;
        });
    }
}
