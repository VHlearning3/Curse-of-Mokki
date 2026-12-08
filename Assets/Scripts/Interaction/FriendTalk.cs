using UnityEngine;

public class FriendTalk : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private FriendNPC friend;

    public void Talk()
    {
        friend.Talk();
    }
}
