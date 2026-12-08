using UnityEngine;

public class ClosetCatch : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerMovement player;
    [SerializeField] private CutscenePlayer cutscene;
    [SerializeField] private CultistAI cultist;

    // ----- State -----
    private bool wasHidden;
    private bool hasPlayed;

    void Update()
    {
        if (PlayerJustHid() && CultistIsHunting() && !hasPlayed)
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

    bool CultistIsHunting()
    {
        CultistAI.State state = cultist.CurrentState;

        return state == CultistAI.State.Chase
            || state == CultistAI.State.Attack
            || state == CultistAI.State.Search;
    }
}
