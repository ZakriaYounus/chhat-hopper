using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Upgrade shop (atlas panel with live level, value and price on each card).
/// Costs come from the UpgradeData ScriptableObjects and grow by x1.5 per level.
/// </summary>
public class ShopUI : MonoBehaviour
{
    [Serializable]
    public class UpgradeCard
    {
        public UpgradeType type;
        public TMP_Text levelText;
        public TMP_Text valueText;
        public TMP_Text priceText;
        public Button buyButton;
    }

    [SerializeField] UpgradeCard[] cards;
    [SerializeField] TMP_Text coinsText;
    [SerializeField] TMP_Text messageText;
    [SerializeField] Button closeButton;
    [SerializeField] GameObject successPopup;
    [SerializeField] float successSeconds = 1.4f;

    GameConfig config;

    void Awake()
    {
        closeButton.onClick.AddListener(() => gameObject.SetActive(false));
        foreach (var card in cards)
        {
            var c = card;
            c.buyButton.onClick.AddListener(() => Buy(c));
        }
    }

    void OnEnable()
    {
        config = GameManager.Instance.Config;
        messageText.text = "";
        successPopup.SetActive(false);
        Refresh();
    }

    void Refresh()
    {
        coinsText.text = Economy.Coins.ToString();
        foreach (var card in cards)
        {
            var u = config.Upgrade(card.type);
            int level = Economy.LevelOf(config, card.type);
            bool maxed = u.IsMaxed(level);
            card.levelText.text = card.type == UpgradeType.OfflineEarnings
                ? $"{u.ValueAt(level):0}/min"
                : $"Lv.{level + 1}";
            card.valueText.text = maxed ? "MAX LEVEL" : string.Format(u.descriptionFormat, u.ValueAt(level), u.ValueAt(level + 1));
            card.priceText.text = maxed ? "MAX" : u.CostAt(level).ToString();
            card.priceText.color = !maxed && Economy.Coins < u.CostAt(level) ? new Color(1f, 0.75f, 0.75f) : Color.white;
        }
    }

    void Buy(UpgradeCard card)
    {
        if (Economy.TryBuy(config, card.type))
        {
            if (SoundFX.Instance) SoundFX.Instance.Play(SoundFX.Sfx.Purchase);
            Refresh();
            StopAllCoroutines();
            StartCoroutine(ShowSuccess());
        }
        else
        {
            if (SoundFX.Instance) SoundFX.Instance.Play(SoundFX.Sfx.Fail, 1.6f);
            var u = config.Upgrade(card.type);
            messageText.text = u.IsMaxed(Economy.LevelOf(config, card.type)) ? "Already at max level!" : "Not enough coins - play a run!";
            StartCoroutine(Shake(card.buyButton.transform));
        }
    }

    IEnumerator ShowSuccess()
    {
        messageText.text = "";
        successPopup.SetActive(true);
        yield return new WaitForSecondsRealtime(successSeconds);
        successPopup.SetActive(false);
    }

    IEnumerator Shake(Transform t)
    {
        Vector3 start = t.localPosition;
        for (float time = 0f; time < 0.3f; time += Time.unscaledDeltaTime)
        {
            t.localPosition = start + Vector3.right * Mathf.Sin(time * 60f) * 10f * (1f - time / 0.3f);
            yield return null;
        }
        t.localPosition = start;
    }
}
