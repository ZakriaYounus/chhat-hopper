#if CHHAT_DEV
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// TEST BUILDS ONLY (scripting define CHHAT_DEV, never in the release build):
///  F9 = unlock every zone and add 5000 coins, so later zones and the shop can be tested quickly.
///  F8 = autopilot on/off: taps at the red line, taps on every landing and holds the jetpack when low,
///       so long zones (pigeons, boss) can be watched end to end.
/// </summary>
public class DevCheats : MonoBehaviour
{
    bool autopilot, hold;
    float tapUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (FindAnyObjectByType<DevCheats>()) return;
        var go = new GameObject("DevCheats");
        DontDestroyOnLoad(go);
        go.AddComponent<DevCheats>();
    }

    void OnEnable() => InputSystem.onBeforeUpdate += Inject;
    void OnDisable() => InputSystem.onBeforeUpdate -= Inject;

    void Inject()
    {
        if (!autopilot || Keyboard.current == null) return;
        bool down = hold || Time.unscaledTime < tapUntil;
        InputSystem.QueueStateEvent(Keyboard.current, down ? new KeyboardState(Key.Space) : new KeyboardState());
    }

    void Tap() => tapUntil = Time.unscaledTime + 0.06f;

    void Update()
    {
        var k = Keyboard.current;
        if (k != null && k.f9Key.wasPressedThisFrame)
        {
            SaveSystem.Data.unlockedZone = 9;
            Economy.AddCoins(5000);
            Debug.Log("DEV: all zones unlocked, +5000 coins");
            if (GameManager.Instance) GameManager.Instance.GoToMenu();
        }
        if (k != null && k.f8Key.wasPressedThisFrame)
        {
            autopilot = !autopilot;
            hold = false;
            Debug.Log("DEV: autopilot " + (autopilot ? "ON" : "OFF"));
        }
        if (!autopilot) return;

        var gm = GameManager.Instance;
        var p = FindAnyObjectByType<PlayerController>();
        if (!gm || !p || gm.State != GameManager.GameState.Playing) { hold = false; return; }
        var level = gm.Config.zones[gm.ZoneIndex];
        var rb = p.GetComponent<Rigidbody>();
        float vy = rb ? rb.linearVelocity.y : 0f;
        hold = false;
        switch (p.CurrentState)
        {
            case PlayerController.State.Ready:
                if (Time.frameCount % 20 == 0) Tap();
                break;
            case PlayerController.State.RunUp:
                if (p.transform.position.z >= level.takeoffLineZ - 0.4f) Tap();
                break;
            case PlayerController.State.Landed:
                Tap();
                break;
            case PlayerController.State.Airborne:
                // Burn fuel when falling low, so the run can cross wide gaps.
                hold = vy < 0f && p.transform.position.y < 2.2f && p.Fuel > 0.05f;
                break;
        }
    }
}
#endif
