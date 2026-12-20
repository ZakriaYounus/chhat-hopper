using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Settings panel (atlas art with live controls on top): Audio (SFX) and Music volume through the AudioMixer,
/// graphics quality, vibration, show tutorial. Changes apply at once and are saved.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    [SerializeField] Slider sfxSlider;
    [SerializeField] Slider musicSlider;
    [SerializeField] Button qualityPrevButton;
    [SerializeField] Button qualityNextButton;
    [SerializeField] TMP_Text qualityLabel;
    [SerializeField] Toggle vibrationToggle;
    [SerializeField] Toggle tutorialToggle;
    [SerializeField] Button resetButton;
    [SerializeField] Button applyButton;
    [SerializeField] Button closeButton;

    static readonly string[] QualityNames = { "Low", "Medium", "High" };
    bool loading;

    void Awake()
    {
        sfxSlider.onValueChanged.AddListener(v => { if (!loading) { SaveSystem.Data.sfxVolume = v; ApplyAudio(); } });
        musicSlider.onValueChanged.AddListener(v => { if (!loading) { SaveSystem.Data.musicVolume = v; ApplyAudio(); } });
        qualityPrevButton.onClick.AddListener(() => ChangeQuality(-1));
        qualityNextButton.onClick.AddListener(() => ChangeQuality(+1));
        vibrationToggle.onValueChanged.AddListener(v => { if (!loading) SaveSystem.Data.vibration = v; });
        tutorialToggle.onValueChanged.AddListener(v => { if (!loading) SaveSystem.Data.showTutorial = v; });
        resetButton.onClick.AddListener(ResetDefaults);
        applyButton.onClick.AddListener(Close);
        closeButton.onClick.AddListener(Close);
    }

    void OnEnable() => LoadValues();

    void LoadValues()
    {
        loading = true;
        var d = SaveSystem.Data;
        sfxSlider.value = d.sfxVolume;
        musicSlider.value = d.musicVolume;
        vibrationToggle.isOn = d.vibration;
        tutorialToggle.isOn = d.showTutorial;
        qualityLabel.text = QualityNames[Mathf.Clamp(d.quality, 0, 2)];
        loading = false;
    }

    void ChangeQuality(int dir)
    {
        SaveSystem.Data.quality = (SaveSystem.Data.quality + dir + 3) % 3;
        ApplyQuality();
        qualityLabel.text = QualityNames[SaveSystem.Data.quality];
    }

    void ResetDefaults()
    {
        var fresh = new SaveData();
        var d = SaveSystem.Data;
        d.sfxVolume = fresh.sfxVolume;
        d.musicVolume = fresh.musicVolume;
        d.quality = GraphicsQuality.DefaultLevel;
        d.vibration = fresh.vibration;
        d.showTutorial = fresh.showTutorial;
        ApplyAll();
        LoadValues();
    }

    void Close()
    {
        SaveSystem.Save();
        gameObject.SetActive(false);
    }

    /// <summary>Applies saved settings at startup and after changes.</summary>
    public static void ApplyAll()
    {
        ApplyAudio();
        ApplyQuality();
    }

    static void ApplyAudio()
    {
        if (!SoundFX.Instance) return;
        SoundFX.Instance.SetSfxVolume(SaveSystem.Data.sfxVolume);
        SoundFX.Instance.SetMusicVolume(SaveSystem.Data.musicVolume);
    }

    static void ApplyQuality() => GraphicsQuality.Apply(SaveSystem.Data.quality);
}
