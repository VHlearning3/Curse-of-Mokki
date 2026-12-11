using System.Collections;
using UnityEngine;

public class EndingSequence : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private PlayerMovement player;
    [SerializeField] private PlayerMadness madness;
    [SerializeField] private Renderer playerBody;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Camera cutsceneCamera;
    [SerializeField] private FriendNPC friend;
    [SerializeField] private Transform friendSpot;
    [SerializeField] private DialogueData dialogue;
    [SerializeField] private DeathEndScreen endScreen;

    // ----- Settings -----
    [SerializeField] private float collapseSeconds = 2.5f;
    [SerializeField] private float fallHeight = 1.3f;
    [SerializeField] private float fallTilt = 70f;
    [SerializeField] private float collapseMadness = 75f;
    [SerializeField] private float wakeDelay = 1.5f;
    [SerializeField] private float endDelay = 2f;
    [SerializeField] private string collapseSound = "";
    [SerializeField] private string music = "SFX_MUSEnding";

    // ----- State -----
    private bool hasEnded;

    public void Collapse()
    {
        if (playerBody != null)
        {
            playerBody.enabled = false;
        }

        if (collapseSound != "")
        {
            AudioManager.Instance.PlaySFX(collapseSound);
        }

        StartCoroutine(FallDown());
    }

    public void WakeUp()
    {
        StopAllCoroutines();

        if (playerBody != null)
        {
            playerBody.enabled = true;
        }

        madness.ResetMadness(0f);
        player.SetControlEnabled(false);
        StartCoroutine(MeetFriend());
    }

    IEnumerator FallDown()
    {
        Transform eye = cutsceneCamera.transform;
        Vector3 startPosition = playerCamera.transform.position;
        Quaternion startRotation = playerCamera.transform.rotation;
        Vector3 endPosition = startPosition + Vector3.down * fallHeight;
        Quaternion endRotation = startRotation * Quaternion.Euler(0f, 0f, fallTilt);
        float startMadness = madness.Madness;
        float time = 0f;

        while (time < collapseSeconds)
        {
            time += Time.deltaTime;
            float progress = Mathf.Clamp01(time / collapseSeconds);
            float eased = progress * progress;
            eye.SetPositionAndRotation(Vector3.Lerp(startPosition, endPosition, eased), Quaternion.Slerp(startRotation, endRotation, eased));

            if (collapseMadness > startMadness)
            {
                madness.SetMadness(Mathf.Lerp(startMadness, collapseMadness, progress));
            }

            yield return null;
        }
    }

    IEnumerator MeetFriend()
    {
        yield return new WaitForSeconds(wakeDelay);

        if (music != "")
        {
            AudioManager.Instance.PlayMusic(music);
        }

        friend.Appear(friendSpot);
        friend.LookAt(player.transform);
        friend.OnTalkEnded += FinishGame;

        if (!friend.Talk(dialogue, false))
        {
            FinishGame();
        }
    }

    void FinishGame()
    {
        friend.OnTalkEnded -= FinishGame;

        if (!hasEnded)
        {
            hasEnded = true;
            StartCoroutine(ShowTheEnd());
        }
    }

    IEnumerator ShowTheEnd()
    {
        yield return new WaitForSeconds(endDelay);
        endScreen.ShowEnd();
    }
}
