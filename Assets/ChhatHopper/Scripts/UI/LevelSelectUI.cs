using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Zone select: ten zones in a scroll list, unlocked one after another, each with its best distance and stars.</summary>
public class LevelSelectUI : MonoBehaviour
{
    [Serializable]
    public class ZoneCard
    {
        public Button button;
        public TMP_Text title;
        public TMP_Text info;
        public Image[] stars;
        public GameObject lockOverlay;
    }

    [SerializeField] UIManager ui;
    [SerializeField] ZoneCard[] cards;
    [SerializeField] Button backButton;
    [SerializeField] TMP_Text coinsText;
    [SerializeField] Color starOffColor = new Color(0.25f, 0.2f, 0.35f, 0.9f);

    void Awake()
    {
        backButton.onClick.AddListener(ui.ShowMenu);
        for (int i = 0; i < cards.Length; i++)
        {
            int zone = i;
            cards[i].button.onClick.AddListener(() => ui.PlayZone(zone));
        }
    }

    void OnEnable()
    {
        var config = GameManager.Instance.Config;
        var save = SaveSystem.Data;
        coinsText.text = Economy.Coins.ToString();
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i];
            bool exists = i < config.zones.Length;
            card.button.gameObject.SetActive(exists);
            if (!exists) continue;
            var zone = config.zones[i];
            bool unlocked = i <= save.unlockedZone;
            card.button.interactable = unlocked;
            card.lockOverlay.SetActive(!unlocked);
            card.title.text = zone.zoneName.ToUpper();
            // Long zone names shrink to fit on one line instead of wrapping into the info text.
            card.title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            card.title.enableAutoSizing = true;
            card.title.fontSizeMin = 28f;
            card.title.fontSizeMax = 46f;
            card.info.text = unlocked
                ? $"Goal {zone.goalDistance:0} m   ·   Best {save.bestDistance[i]:0} m\n<size=80%>Star 3: {zone.ThirdStarText}</size>"
                : $"Clear Zone {i} to unlock";
            for (int s = 0; s < card.stars.Length; s++)
                card.stars[s].color = s < save.stars[i] ? Color.white : starOffColor;
        }
    }
}
