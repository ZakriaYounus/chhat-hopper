using UnityEngine;

/// <summary>Marks a building as a landable roof and tells the player which RoofType it is.</summary>
public class Roof : MonoBehaviour
{
    [SerializeField] RoofType type;

    public RoofType Type => type;

    public void Setup(RoofType roofType) => type = roofType;
}
