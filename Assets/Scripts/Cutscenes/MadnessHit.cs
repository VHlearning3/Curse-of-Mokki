using UnityEngine;

public class MadnessHit : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerMadness madness;

    public void Hit()
    {
        madness.TakeHit();
    }
}
