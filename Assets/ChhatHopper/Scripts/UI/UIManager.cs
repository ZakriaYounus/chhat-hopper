using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Switches between the screens of the UI flow:
/// Main Menu → Zone Select → HUD (play) ⇄ Pause → Win / Lose, with Shop and Settings as overlays,
/// plus the mock-ad confirmation, the ad screen, the tutorial and small popups.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] GameObject menuScreen;
    [SerializeField] GameObject levelSelectScreen;
    [SerializeField] GameObject hudScreen;
    [SerializeField] GameObject pauseScreen;
    [SerializeField] SettingsUI settings;
    [SerializeField] ShopUI shop;
    [SerializeField] ResultUI result;
    [SerializeField] AdUI ad;
    [SerializeField] TutorialUI tutorial;
    [SerializeField] HUD hud;
    [SerializeField] MenuUI menu;

    [Header("Popups")]
    [SerializeField] GameObject confirmAdPopup;
    [SerializeField] Button confirmYesButton;
    [SerializeField] Button confirmNoButton;
    [SerializeField] Button confirmCloseButton;
    [SerializeField] GameObject fuelPopup;
    [SerializeField] Button fuelPopupCloseButton;
    [SerializeField] float fuelPopupSeconds = 2f;

    public HUD Hud => hud;
    Action pendingReward;

    void Awake()
    {
        confirmYesButton.onClick.AddListener(() =>
        {
            confirmAdPopup.SetActive(false);
            ad.Play(GameManager.Instance.Config.adSeconds, pendingReward);
        });
        confirmNoButton.onClick.AddListener(() => confirmAdPopup.SetActive(false));
        confirmCloseButton.onClick.AddListener(() => confirmAdPopup.SetActive(false));
        fuelPopupCloseButton.onClick.AddListener(() => fuelPopup.SetActive(false));
        hud.PauseButton.onClick.AddListener(() => GameManager.Instance.Pause());
    }

    void HideAll()
    {
        menuScreen.SetActive(false);
        levelSelectScreen.SetActive(false);
        hudScreen.SetActive(false);
        pauseScreen.SetActive(false);
        settings.gameObject.SetActive(false);
        shop.gameObject.SetActive(false);
        result.gameObject.SetActive(false);
        ad.gameObject.SetActive(false);
        tutorial.gameObject.SetActive(false);
        confirmAdPopup.SetActive(false);
        fuelPopup.SetActive(false);
    }

    public void ShowMenu()
    {
        HideAll();
        menuScreen.SetActive(true);
    }

    public void ShowOfflineEarnings(int coins) => menu.ShowOfflineEarnings(coins);

    public void ShowLevelSelect()
    {
        HideAll();
        levelSelectScreen.SetActive(true);
    }

    public void ShowGameplay()
    {
        HideAll();
        hudScreen.SetActive(true);
    }

    public void ShowPause(bool paused)
    {
        pauseScreen.SetActive(paused);
        hud.PauseButton.gameObject.SetActive(!paused);
        if (!paused) settings.gameObject.SetActive(false);
    }

    public void OpenSettings() => settings.gameObject.SetActive(true);
    public void OpenShop() => shop.gameObject.SetActive(true);

    public void ShowResult(bool won, string reason, float distance, float best, bool newBest, int earned, int stars, string starRule, bool hasNext)
    {
        hud.PauseButton.gameObject.SetActive(false);
        result.Show(won, reason, distance, best, newBest, earned, stars, starRule, hasNext);
    }

    public void ShowTutorial(Action done) => tutorial.Show(done);

    /// <summary>Rewarded ad is always the player's choice: ask first, then play the fake ad.</summary>
    public void ConfirmAndWatchAd(Action reward)
    {
        pendingReward = reward;
        confirmAdPopup.SetActive(true);
    }

    public void ShowFuelPopup()
    {
        StopCoroutine(nameof(HideFuelPopupLater));
        fuelPopup.SetActive(true);
        StartCoroutine(nameof(HideFuelPopupLater));
    }

    IEnumerator HideFuelPopupLater()
    {
        yield return new WaitForSecondsRealtime(fuelPopupSeconds);
        fuelPopup.SetActive(false);
    }

    public void PlayZone(int zone) => GameManager.Instance.PlayZone(zone);

    public void Quit()
    {
        SaveSystem.MarkSeenNow();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
