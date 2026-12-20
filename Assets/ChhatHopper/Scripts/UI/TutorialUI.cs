using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>"How to play" panel shown before the first run (and again if Show Tutorial is on).</summary>
public class TutorialUI : MonoBehaviour
{
    [SerializeField] Button gotItButton;
    Action onDone;

    void Awake() => gotItButton.onClick.AddListener(Close);

    public void Show(Action done)
    {
        onDone = done;
        gameObject.SetActive(true);
    }

    void Close()
    {
        gameObject.SetActive(false);
        onDone?.Invoke();
    }
}
