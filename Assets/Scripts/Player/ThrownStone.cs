using UnityEngine;

public class ThrownStone : MonoBehaviour
{
    // ----- Settings -----
    [SerializeField] private float noiseRange = 12f;

    // ----- State -----
    private bool hasLanded;

    void OnCollisionEnter(Collision collision)
    {
        if (hasLanded)
        {
            return;
        }

        hasLanded = true;
        EnemyNoise.Make(transform.position, noiseRange);
        AudioManager.Instance.PlaySFXAt("SFX_StoneThrow", transform.position);
    }
}
