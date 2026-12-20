using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Reads the one-thumb controls from keyboard, mouse or touch (new Input System) once per frame.
///   Action  = Space / left mouse / touch  (tap = start, jump, bounce; hold = jetpack)
///   Steer   = A,D / arrow keys / swipe left-right (change row of roofs)
/// A press that starts on a UI button (Pause...) is ignored until it is released.
/// Runs before other scripts so everyone reads the same values in Update.
/// </summary>
[DefaultExecutionOrder(-100)]
public class InputReader : MonoBehaviour
{
    [Tooltip("How far the finger must move sideways to count as a swipe, as a fraction of the screen width (works on any phone resolution).")]
    [SerializeField, Range(0.02f, 0.3f)] float swipeThresholdScreen = 0.08f;

    public bool ActionPressed { get; private set; }
    public bool ActionHeld { get; private set; }
    /// <summary>-1 = steer left, +1 = steer right, 0 = no steer this frame.</summary>
    public int SteerThisFrame { get; private set; }

    Vector2 swipeOrigin;
    bool swipeUsed;          // one swipe = one row: the next row change needs a new touch
    bool pointerBlocked;
    PointerEventData pointerData;
    readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    void Update()
    {
        bool pressed = false, held = false;
        int steer = 0;

        var kb = Keyboard.current;
        if (kb != null)
        {
            pressed |= kb.spaceKey.wasPressedThisFrame;
            held |= kb.spaceKey.isPressed;
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) steer -= 1;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) steer += 1;
        }

        // Pointer: a finger on a phone, otherwise the mouse.
        bool pointerPressed = false, pointerDown = false;
        Vector2 pointerPos = Vector2.zero;
        var touch = Touchscreen.current;
        var mouse = Mouse.current;
        if (touch != null && touch.primaryTouch.press.isPressed)
        {
            pointerPressed = touch.primaryTouch.press.wasPressedThisFrame;
            pointerDown = true;
            pointerPos = touch.primaryTouch.position.ReadValue();
        }
        else if (mouse != null)
        {
            pointerPressed = mouse.leftButton.wasPressedThisFrame;
            pointerDown = mouse.leftButton.isPressed;
            pointerPos = mouse.position.ReadValue();
        }

        if (pointerPressed) pointerBlocked = IsOverUI(pointerPos);
        if (!pointerDown) pointerBlocked = false;
        if (pointerBlocked) { pointerPressed = false; pointerDown = false; }

        // Swipe: ONE row change per touch. A long drag still moves only one row;
        // lift the finger and swipe again to move another row.
        if (pointerPressed)
        {
            swipeOrigin = pointerPos;
            swipeUsed = false;
        }
        if (pointerDown && !swipeUsed)
        {
            float dx = pointerPos.x - swipeOrigin.x;
            if (Mathf.Abs(dx) > swipeThresholdScreen * Screen.width)
            {
                steer += dx > 0 ? 1 : -1;
                swipeUsed = true;
            }
        }
        if (!pointerDown) swipeUsed = false;

        ActionPressed = pressed || pointerPressed;
        ActionHeld = held || pointerDown;
        SteerThisFrame = Mathf.Clamp(steer, -1, 1);
    }

    /// <summary>True if the screen position is on a clickable UI element.</summary>
    bool IsOverUI(Vector2 screenPos)
    {
        var es = EventSystem.current;
        if (es == null) return false;
        pointerData ??= new PointerEventData(es);
        pointerData.position = screenPos;
        uiHits.Clear();
        es.RaycastAll(pointerData, uiHits);
        return uiHits.Count > 0;
    }
}
