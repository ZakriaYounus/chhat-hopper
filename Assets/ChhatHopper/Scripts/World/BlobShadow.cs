using UnityEngine;

/// <summary>
/// A soft round shadow under the athlete, projected onto the roof below him. It shrinks and fades
/// the higher he flies, which makes heights and landing spots much easier to judge (sprites cast no shadow).
/// </summary>
public class BlobShadow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] SpriteRenderer shadow;
    [SerializeField] float size = 1.1f;
    [SerializeField] float fadeHeight = 9f;
    [SerializeField] float maxAlpha = 0.55f;

    void LateUpdate()
    {
        if (!target || !shadow) return;
        Vector3 origin = target.position + Vector3.up * 0.4f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore))
        {
            float h = target.position.y - hit.point.y;
            float t = Mathf.Clamp01(h / fadeHeight);
            shadow.enabled = true;
            shadow.transform.SetPositionAndRotation(hit.point + hit.normal * 0.03f, Quaternion.LookRotation(-hit.normal));
            shadow.transform.localScale = Vector3.one * (size * Mathf.Lerp(1f, 0.45f, t));
            var c = shadow.color;
            c.a = maxAlpha * (1f - t * 0.8f);
            shadow.color = c;
        }
        else shadow.enabled = false;
    }
}
