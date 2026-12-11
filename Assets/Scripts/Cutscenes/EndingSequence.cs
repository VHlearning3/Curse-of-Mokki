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
    [SerializeField] private FriendBedtime bedtime;
    [SerializeField] private Transform friendSpot;
    [SerializeField] private Transform windowSpot;
    [SerializeField] private DialogueData dialogue;
    [SerializeField] private TipBox tips;
    [SerializeField] private DeathEndScreen endScreen;

    // ----- Settings -----
    [SerializeField] private float collapseSeconds = 2.5f;
    [SerializeField] private float fallHeight = 1.3f;
    [SerializeField] private float fallTilt = 70f;
    [SerializeField] private float collapseMadness = 75f;
    [SerializeField] private float wakeDelay = 1.5f;
    [SerializeField] private float friendHeadHeight = 1.5f;
    [SerializeField] private float windowDistance = 1.5f;
    [SerializeField] private float windowSeconds = 6f;
    [SerializeField] private float morningFog = 0.002f;
    [SerializeField] private string windowTip = "Walk to the window";
    [SerializeField] private string collapseSound = "";
    [SerializeField] private string music = "SFX_MUSEnding";

    // ----- State -----
    private bool isGoingToWindow;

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

        if (bedtime != null)
        {
            bedtime.enabled = false;
        }

        madness.ResetMadness(0f);
        RenderSettings.fogDensity = morningFog;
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

        PlaceFriend();
    }

    IEnumerator MeetFriend()
    {
        PlaceFriend();
        player.GetComponent<PlayerCamera>().LookAt(friend.transform.position + Vector3.up * friendHeadHeight, wakeDelay);

        if (music != "")
        {
            AudioManager.Instance.PlayMusic(music);
        }

        yield return new WaitForSeconds(wakeDelay);

        friend.OnTalkEnded += GoToWindow;

        if (!friend.Talk(dialogue, false))
        {
            GoToWindow();
        }
    }

    void PlaceFriend()
    {
        friend.Appear(friendSpot);
        friend.LookAt(player.transform);
    }

    void GoToWindow()
    {
        friend.OnTalkEnded -= GoToWindow;

        if (isGoingToWindow)
        {
            return;
        }

        isGoingToWindow = true;
        player.SetControlEnabled(true);
        friend.PointAt(windowSpot);

        if (tips != null && windowTip != "")
        {
            tips.Show(windowTip);
        }

        StartCoroutine(WaitAtWindow());
    }

    IEnumerator WaitAtWindow()
    {
        while (DistanceToWindow() > windowDistance)
        {
            yield return null;
        }

        yield return new WaitForSeconds(windowSeconds);
        endScreen.ShowEnd();
    }

    float DistanceToWindow()
    {
        Vector3 toWindow = windowSpot.position - player.transform.position;
        toWindow.y = 0f;
        return toWindow.magnitude;
    }
}
