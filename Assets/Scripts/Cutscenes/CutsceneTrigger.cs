using UnityEngine;

public class CutsceneTrigger : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private CutscenePlayer cutscene;

    // ----- State -----
    private bool hasPlayed;

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMovement>() != null)
        {
            if (!hasPlayed)
            {
                hasPlayed = true;
                cutscene.StartCutscene();
            }
        }
    }
}
