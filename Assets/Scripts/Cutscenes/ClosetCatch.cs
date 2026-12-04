using UnityEngine;

public class ClosetCatch : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerMovement player;
    [SerializeField] private CutscenePlayer cutscene;

    // ----- State -----
    private bool wasHidden;
    private bool hasPlayed;

    void Update()
    {
        if (PlayerJustHid() && !hasPlayed)
        {
            hasPlayed = true;
            cutscene.StartCutscene();
        }

        wasHidden = player.IsHidden;
    }

    bool PlayerJustHid()
    {
        return player.IsHidden && !wasHidden;
    }
}
