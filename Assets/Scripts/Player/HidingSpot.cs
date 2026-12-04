using UnityEngine;

public class HidingSpot : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private Transform hidePoint;

    public Transform HidePoint => hidePoint;
}
