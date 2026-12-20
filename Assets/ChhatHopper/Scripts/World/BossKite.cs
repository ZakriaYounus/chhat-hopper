using UnityEngine;

/// <summary>
/// The Giant Patang (Zone 5 boss). Every few seconds it picks the row the athlete is in, shows a warning,
/// then swoops back along that row towards him. Change row to dodge it. A hit drops forward speed to the minimum.
/// </summary>
public class BossKite : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float laneWidth = 3.4f;
    [SerializeField] float swoopInterval = 4.5f;
    [Tooltip("Seconds the warning shows before the swoop.")]
    [SerializeField] float warningTime = 1.1f;
    [SerializeField] float swoopDuration = 1.6f;
    [SerializeField] float startAhead = 34f;
    [SerializeField] float endBehind = -8f;
    [SerializeField] float hoverHeight = 9f;
    [SerializeField] float swoopHeight = 1.9f;
    [Tooltip("The boss stops attacking this far before the goal.")]
    [SerializeField] float stopBeforeGoal = 25f;
    [SerializeField] GameObject warningMarker;

    enum Phase { Hover, Warning, Swoop }
    Phase phase = Phase.Hover;
    static readonly int PhaseParam = Animator.StringToHash("Phase");
    Animator animator;   // 3 states (Hover, Warning, Swoop) that follow this state machine
    float timer;
    int lane;
    float goalZ = float.MaxValue;
    bool active;

    public System.Action Warned;

    public void Setup(Transform player, float lanes, float interval, float goal, GameObject warning)
    {
        target = player;
        laneWidth = lanes;
        swoopInterval = interval;
        goalZ = goal;
        warningMarker = warning;
    }

    void Awake() => animator = GetComponent<Animator>();

    public void SetActive(bool on)
    {
        active = on;
        timer = 0f;
        phase = Phase.Hover;
    }

    void Update()
    {
        if (!target) return;
        if (animator) animator.SetInteger(PhaseParam, (int)phase);
        float pz = target.position.z;
        timer += Time.deltaTime;

        if (!active || pz > goalZ - stopBeforeGoal)
        {
            Hover(pz);
            if (warningMarker) warningMarker.SetActive(false);
            return;
        }

        switch (phase)
        {
            case Phase.Hover:
                Hover(pz);
                if (timer > swoopInterval - warningTime)
                {
                    lane = Mathf.Clamp(Mathf.RoundToInt(target.position.x / laneWidth), -1, 1);
                    phase = Phase.Warning;
                    timer = 0f;
                    Warned?.Invoke();
                }
                break;

            case Phase.Warning:
                Hover(pz);
                if (warningMarker)
                {
                    warningMarker.SetActive(Mathf.Repeat(timer * 6f, 1f) < 0.6f); // blink
                    warningMarker.transform.position = new Vector3(lane * laneWidth, target.position.y + 0.1f, pz + 12f);
                }
                if (timer > warningTime)
                {
                    phase = Phase.Swoop;
                    timer = 0f;
                    if (warningMarker) warningMarker.SetActive(false);
                }
                break;

            case Phase.Swoop:
                float t = timer / swoopDuration;
                float zRel = Mathf.Lerp(startAhead, endBehind, t);
                float y = Mathf.Lerp(hoverHeight, swoopHeight, Mathf.Sin(Mathf.Clamp01(t * 1.4f) * Mathf.PI * 0.5f));
                transform.position = new Vector3(lane * laneWidth, target.position.y * 0.2f + y, pz + zRel);
                if (t >= 1f)
                {
                    phase = Phase.Hover;
                    timer = 0f;
                }
                break;
        }
    }

    void Hover(float pz)
    {
        Vector3 hoverPos = new Vector3(Mathf.Sin(Time.time * 0.7f) * laneWidth, hoverHeight + Mathf.Sin(Time.time * 1.3f) * 0.6f, pz + startAhead);
        transform.position = Vector3.Lerp(transform.position, hoverPos, 3f * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (phase != Phase.Swoop) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player) player.HitByBoss();
    }
}
