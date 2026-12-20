using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pause menu (wooden panel from the atlas): Resume, Settings, Main Menu.</summary>
public class PauseUI : MonoBehaviour
{
    [SerializeField] UIManager ui;
    [SerializeField] Button resumeButton;
    [SerializeField] Button settingsButton;
    [SerializeField] Button menuButton;

    void Awake()
    {
        resumeButton.onClick.AddListener(() => GameManager.Instance.Resume());
        settingsButton.onClick.AddListener(ui.OpenSettings);
        menuButton.onClick.AddListener(() => GameManager.Instance.GoToMenu());
    }
}
