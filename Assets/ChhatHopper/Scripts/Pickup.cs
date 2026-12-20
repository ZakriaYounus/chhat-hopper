using System;
using UnityEngine;

public enum PickupKind { Coin, Fuel }

/// <summary>
/// A coin or fuel can. Bobs, and tells the GameManager when the athlete touches it.
/// Coins come from an object pool, so on pickup they are released back to the pool instead of destroyed.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Pickup : MonoBehaviour
{
    [SerializeField] PickupKind kind = PickupKind.Coin;
    [Tooltip("Coins: how many coins. Fuel: seconds of fuel.")]
    [SerializeField] float amount = 1f;
    [SerializeField] float bobHeight = 0.15f;
    [SerializeField] float bobSpeed = 3f;

    public PickupKind Kind => kind;
    public float Amount => amount;

    bool taken;
    Vector3 startPos;
    Action<Pickup> release;

    /// <param name="releaseToPool">Called instead of Destroy when the pickup is collected (object pool).</param>
    public void Setup(PickupKind pickupKind, float pickupAmount, Action<Pickup> releaseToPool = null)
    {
        kind = pickupKind;
        amount = pickupAmount;
        release = releaseToPool;
    }

    /// <summary>Places a (pooled) pickup and makes it collectable again.</summary>
    public void Place(Vector3 position)
    {
        transform.position = position;
        startPos = position;
        taken = false;
    }

    void Start() => startPos = transform.position;

    static Transform cam;

    /// <summary>Coin Magnet upgrade: coins closer than this (metres) fly to the athlete. 0 = off.</summary>
    public static float MagnetRadius;
    public static Transform MagnetTarget;
    const float MagnetSpeed = 26f;

    void Update()
    {
        if (kind == PickupKind.Coin && MagnetRadius > 0f && MagnetTarget && !taken)
        {
            Vector3 to = MagnetTarget.position + Vector3.up * 1.1f - transform.position;
            if (to.sqrMagnitude < MagnetRadius * MagnetRadius)
            {
                transform.position += Vector3.ClampMagnitude(to, MagnetSpeed * Time.deltaTime);
                startPos = transform.position;
                return;
            }
        }
        // Optimization (Profiler): coins behind the camera or far ahead do not need to bob.
        if (!cam) { var c = Camera.main; if (!c) return; cam = c.transform; }
        float dz = startPos.z - cam.position.z;
        if (dz < -2f || dz > 120f) return;
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + startPos.z) * bobHeight);
    }

    void OnTriggerEnter(Collider other)
    {
        if (taken || other.GetComponentInParent<PlayerController>() == null) return;
        taken = true; // stops a double pickup if two colliders touch in one step
        if (GameManager.Instance != null) GameManager.Instance.Collect(this);
        if (release != null) release(this);
        else Destroy(gameObject);
    }
}
