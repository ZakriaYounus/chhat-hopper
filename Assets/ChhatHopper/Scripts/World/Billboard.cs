using UnityEngine;

/// <summary>
/// Turns a flat sprite to face the camera (around the vertical axis only), so 2D art from the
/// prop atlas reads as an object in the 3D world. Optional gentle sway for kites, bob for pickups.
/// </summary>
public class Billboard : MonoBehaviour
{
    [Tooltip("Sway left/right in degrees (kites).")]
    [SerializeField] float swayDegrees;
    [SerializeField] float swaySpeed = 1.2f;
    [Tooltip("Spin the sprite like a coin by squashing its width.")]
    [SerializeField] bool coinSpin;
    [SerializeField] float spinSpeed = 4f;
    [Tooltip("Drift sideways (flying birds, clouds), metres per second.")]
    [SerializeField] float driftSpeed;

    static Transform cam;
    const float CullAhead = 120f;   // metres in front of the camera that are still animated
    float seed;
    Vector3 baseScale;

    public void Configure(float sway, bool spin, float drift)
    {
        swayDegrees = sway;
        coinSpin = spin;
        driftSpeed = drift;
    }

    void Start()
    {
        seed = Random.value * 10f;
        baseScale = transform.localScale;
    }

    void LateUpdate()
    {
        if (!cam)
        {
            var c = Camera.main;
            if (!c) return;
            cam = c.transform;
        }
        // Optimization (Profiler): skip sprites behind the camera or too far ahead to notice.
        float dz = transform.position.z - cam.position.z;
        if (dz < -2f || dz > CullAhead) return;
        Vector3 toCam = transform.position - cam.position;
        toCam.y = 0f;
        if (toCam.sqrMagnitude < 0.001f) return;
        Quaternion face = Quaternion.LookRotation(toCam);
        if (swayDegrees != 0f) face *= Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * swaySpeed + seed) * swayDegrees);
        transform.rotation = face;

        if (coinSpin)
        {
            float s = Mathf.Abs(Mathf.Cos(Time.time * spinSpeed + seed));
            transform.localScale = new Vector3(baseScale.x * Mathf.Max(0.15f, s), baseScale.y, baseScale.z);
        }
        if (driftSpeed != 0f) transform.position += Vector3.right * (driftSpeed * Time.deltaTime);
    }
}
