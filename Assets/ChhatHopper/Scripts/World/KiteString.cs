using UnityEngine;

/// <summary>
/// A kite string across the sky (Zone 3 and 5). The trigger box covers the string;
/// touching it cuts part of the jetpack fuel. The string wobbles a little so it reads as "alive".
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class KiteString : MonoBehaviour
{
    [SerializeField] LineRenderer line;
    [SerializeField] float fuelCut = 0.3f;
    [SerializeField] float wobbleAmount = 0.15f;
    [SerializeField] float wobbleSpeed = 2f;

    Vector3 startA, startB;
    bool used;

    public void Setup(LineRenderer lineRenderer, float cut)
    {
        line = lineRenderer;
        fuelCut = cut;
        startA = line.GetPosition(0);
        startB = line.GetPosition(line.positionCount - 1);
    }

    void Update()
    {
        if (!line) return;
        // Sag in the middle and move gently.
        int n = line.positionCount;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / (n - 1);
            Vector3 p = Vector3.Lerp(startA, startB, t);
            p.y -= Mathf.Sin(t * Mathf.PI) * (0.35f + Mathf.Sin(Time.time * wobbleSpeed + transform.position.z) * wobbleAmount);
            line.SetPosition(i, p);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (used) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (!player) return;
        used = true; // one cut per string
        player.HitKiteString(fuelCut);
        if (line) line.startColor = line.endColor = new Color(1f, 1f, 1f, 0.25f);
    }
}
