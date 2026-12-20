using UnityEngine;

/// <summary>
/// A flock of pigeons (kabootar) over the roofs, from Zone 6. It either sweeps from row to row or circles
/// over one row. Flying into it costs forward speed, so the player has to read its rhythm and pick a row.
/// One hit per flock; afterwards the birds scatter upwards.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class PigeonFlock : MonoBehaviour
{
    [SerializeField] float laneWidth = 3.4f;
    [SerializeField] bool sweeps = true;
    [SerializeField] float sweepSpeed = 1.3f;
    [SerializeField] float flapBob = 0.25f;
    [Tooltip("Part of the forward speed lost on a hit (0.35 = 35%).")]
    [SerializeField, Range(0f, 1f)] float speedLoss = 0.35f;
    [SerializeField] Transform[] birds;

    Vector3 home;
    float phase;
    bool scattered;
    float scatterTime;

    public void Setup(float lanes, bool sweepAcross, Transform[] birdSprites, float seed)
    {
        laneWidth = lanes;
        sweeps = sweepAcross;
        birds = birdSprites;
        phase = seed;
        home = transform.position;
    }

    void Start()
    {
        if (home == Vector3.zero) home = transform.position;
    }

    void Update()
    {
        float t = Time.time * sweepSpeed + phase;
        if (scattered)
        {
            scatterTime += Time.deltaTime;
            transform.position += new Vector3(0f, 7f, 3f) * Time.deltaTime;
            if (scatterTime > 3f) gameObject.SetActive(false);
            return;
        }
        Vector3 p = home;
        if (sweeps) p.x = Mathf.Sin(t) * laneWidth * 1.1f;          // row to row
        else p.x = home.x + Mathf.Sin(t * 1.7f) * 0.6f;             // circles over its row
        p.y = home.y + Mathf.Sin(t * 2.3f) * 0.35f;
        transform.position = p;
        if (birds != null)
            for (int i = 0; i < birds.Length; i++)
                if (birds[i]) birds[i].localPosition = new Vector3(birds[i].localPosition.x, Mathf.Sin(Time.time * 9f + i * 1.7f) * flapBob, birds[i].localPosition.z);
    }

    void OnTriggerEnter(Collider other)
    {
        if (scattered) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (!player) return;
        scattered = true;
        player.HitByPigeons(speedLoss);
    }
}
