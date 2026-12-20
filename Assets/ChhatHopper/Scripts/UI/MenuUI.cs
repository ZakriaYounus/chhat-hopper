using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Main menu: Play, Settings, Shop, Quit, Credits, coin balance, live Lahore wind and the offline-earnings popup.</summary>
public class MenuUI : MonoBehaviour
{
    [SerializeField] UIManager ui;
    [SerializeField] Button playButton;
    [SerializeField] Button settingsButton;
    [SerializeField] Button shopButton;
    [SerializeField] Button quitButton;
    [SerializeField] TMP_Text coinsText;
    [SerializeField] GameObject offlinePanel;
    [SerializeField] TMP_Text offlineText;
    [SerializeField] Button offlineCollectButton;
    [SerializeField] Button creditsButton;
    [SerializeField] GameObject creditsPanel;
    [SerializeField] Button creditsCloseButton;
    [SerializeField] TMP_Text windText;

    void Awake()
    {
        playButton.onClick.AddListener(ui.ShowLevelSelect);
        settingsButton.onClick.AddListener(ui.OpenSettings);
        shopButton.onClick.AddListener(ui.OpenShop);
        quitButton.onClick.AddListener(ui.Quit);
        offlineCollectButton.onClick.AddListener(() => offlinePanel.SetActive(false));
        creditsButton.onClick.AddListener(() => creditsPanel.SetActive(true));
        creditsCloseButton.onClick.AddListener(() => creditsPanel.SetActive(false));
        // Quit means nothing in a browser tab.
        if (Application.platform == RuntimePlatform.WebGLPlayer) quitButton.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        Refresh();
        Economy.CoinsChanged += Refresh;
        LahoreWind.Changed += RefreshWind;
        RefreshWind();
    }

    void OnDisable()
    {
        Economy.CoinsChanged -= Refresh;
        LahoreWind.Changed -= RefreshWind;
    }

    void RefreshWind() { if (windText) windText.text = LahoreWind.Describe(); }

    void Refresh() => coinsText.text = Economy.Coins.ToString();

    public void ShowOfflineEarnings(int coins)
    {
        offlinePanel.SetActive(true);
        offlineText.text = $"Welcome back!\nWhile you were away your\nrooftop stall earned\n<color=#F2A900><size=130%>+{coins} coins</size></color>";
        if (SoundFX.Instance) SoundFX.Instance.Play(SoundFX.Sfx.Reward);
    }
}
