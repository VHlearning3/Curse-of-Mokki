using UnityEngine;

public class FriendBedtime : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private FriendNPC friend;
    [SerializeField] private Interactable friendInteract;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private PatrolPath bedPath;
    [SerializeField] private GameObject bedInteract;

    // ----- Settings -----
    [SerializeField] private string wakeSound = "SFX_InteractionDoor";

    void OnEnable()
    {
        friend.OnTalkStarted += LockPlayer;
        friend.OnTalkEnded += GoToBed;
    }

    void OnDisable()
    {
        friend.OnTalkStarted -= LockPlayer;
        friend.OnTalkEnded -= GoToBed;
    }

    void LockPlayer()
    {
        player.SetControlEnabled(false);
    }

    void GoToBed()
    {
        friend.OnTalkStarted -= LockPlayer;
        friend.OnTalkEnded -= GoToBed;
        player.SetControlEnabled(true);
        Destroy(friendInteract);
        friend.WalkPath(bedPath);
        bedInteract.SetActive(true);
    }

    public void PlayWakeSound()
    {
        AudioManager.Instance.PlaySFX(wakeSound);
    }
}
