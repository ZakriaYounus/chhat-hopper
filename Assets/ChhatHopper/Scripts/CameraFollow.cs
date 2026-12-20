using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Drives the Cinemachine chase camera (course topic: Cinemachine follow + shake).
///  - Cinemachine does the following: a CinemachineCamera with a Follow body (damped offset behind the athlete)
///    and a Hard Look At aim. This script only moves two small proxy targets that it gives to Cinemachine:
///    "CamFollowTarget" (follows the athlete but only part of the row changes, and stops at the gully)
///    and "CamLookTarget" (a point ahead of the athlete).
///  - Shake = Cinemachine Impulse: a CinemachineImpulseSource here, a CinemachineImpulseListener on the camera.
///  - Speed feel: field of view widens with speed and "kicks" on jumps; the lens Dutch angle banks into row changes.
/// GameManager still calls Kick() and Shake() exactly as before.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] CinemachineCamera vcam;
    [SerializeField] CinemachineImpulseSource impulse;
    [SerializeField] Transform followTarget;
    [SerializeField] Transform lookTarget;
    [Tooltip("Look this many metres in front of the athlete.")]
    [SerializeField] float lookAhead = 9f;
    [SerializeField] float lookHeight = 1f;
    [Tooltip("0 = ignore row changes, 1 = follow sideways fully.")]
    [SerializeField, Range(0f, 1f)] float sideFollow = 0.55f;
    [Tooltip("The camera stops following the athlete below this height (falling into a gap).")]
    [SerializeField] float minTargetHeight = -3f;

    [Header("Speed feel (lens)")]
    [SerializeField] float baseFov = 62f;
    [Tooltip("Extra field of view per m/s above the base speed.")]
    [SerializeField] float fovPerSpeed = 0.9f;
    [SerializeField] float baseSpeed = 9f;
    [SerializeField] float maxFov = 76f;
    [SerializeField] float fovSharpness = 4f;
    [Tooltip("Degrees of lens Dutch (roll) per m/s of sideways speed.")]
    [SerializeField] float bankPerSideSpeed = 0.7f;

    [Header("Shake (Cinemachine Impulse)")]
    [Tooltip("Impulse force per unit of shake strength asked for by the game.")]
    [SerializeField] float impulsePerStrength = 1.6f;

    float kick, bank, fov;
    Rigidbody targetBody;

    void Start()
    {
        targetBody = target ? target.GetComponent<Rigidbody>() : null;
        fov = baseFov;
        MoveProxies();
        if (vcam) vcam.ForceCameraPosition(vcam.transform.position, vcam.transform.rotation);
    }

    /// <summary>A short burst of extra field of view (take-off, perfect, thrust start).</summary>
    public void Kick(float degrees) => kick = Mathf.Max(kick, degrees);

    /// <summary>Screen shake through Cinemachine Impulse. Strength ~ metres of shake, duration in seconds.</summary>
    public void Shake(float strength, float duration)
    {
        if (!impulse || strength <= 0f || duration <= 0f) return;
        impulse.ImpulseDefinition.ImpulseDuration = duration;
        impulse.GenerateImpulseWithVelocity(Random.onUnitSphere * (strength * impulsePerStrength));
    }

    void MoveProxies()
    {
        if (!target) return;
        Vector3 p = target.position;
        float y = Mathf.Max(p.y, minTargetHeight);
        if (followTarget) followTarget.position = new Vector3(p.x * sideFollow, y, p.z);
        if (lookTarget) lookTarget.position = new Vector3(p.x * sideFollow, y + lookHeight, p.z + lookAhead);
    }

    void LateUpdate()
    {
        if (!target) return;
        float dt = Time.deltaTime;
        MoveProxies();
        if (!vcam) return;

        Vector3 v = targetBody ? targetBody.linearVelocity : Vector3.zero;
        bank = Mathf.Lerp(bank, -v.x * bankPerSideSpeed, 1f - Mathf.Exp(-6f * dt));
        kick = Mathf.MoveTowards(kick, 0f, 14f * dt);
        float speedFov = baseFov + Mathf.Max(0f, v.z - baseSpeed) * fovPerSpeed + kick;
        fov = Mathf.Lerp(fov, Mathf.Min(maxFov, speedFov), 1f - Mathf.Exp(-fovSharpness * dt));

        var lens = vcam.Lens;
        lens.FieldOfView = fov;
        lens.Dutch = bank;
        vcam.Lens = lens;
    }
}
