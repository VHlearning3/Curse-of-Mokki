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
    [SerializeField] private GameObject fishGod;
    [SerializeField] private Transform fishView;
    [SerializeField] private GameObject doorClosed;
    [SerializeField] private GameObject doorOpen;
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
    [SerializeField] private float windowSeconds = 2f;
    [SerializeField] private float zoomSeconds = 6f;
    [SerializeField] private float fishShowDrop = 17.5f;
    [SerializeField] private float fishHideDepth = 25f;
    [SerializeField] private float fishRiseSeconds = 2.5f;
    [SerializeField] private float fishShowSeconds = 1.5f;
    [SerializeField] private float fishSinkSeconds = 3f;
    [SerializeField] private float lakeSeconds = 2f;
    [SerializeField] private float finSweep = 45f;
    [SerializeField] private float finBend = 10f;
    [SerializeField] private float morningFog = 0.002f;
    [SerializeField] private string windowTip = "Walk to the window";
    [SerializeField] private string collapseSound = "";
    [SerializeField] private string music = "SFX_MUSEnding(fixed)";

    // ----- State -----
    private bool isGoingToWindow;
    private bool isFishPosed;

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
        CloseDoor();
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

    void CloseDoor()
    {
        doorClosed.SetActive(true);
        doorOpen.SetActive(false);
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
        yield return ZoomToLake();
        yield return ShowFish();
        yield return new WaitForSeconds(lakeSeconds);
        endScreen.ShowEnd();
    }

    IEnumerator ZoomToLake()
    {
        player.SetControlEnabled(false);

        Transform eye = cutsceneCamera.transform;
        Vector3 startPosition = playerCamera.transform.position;
        Quaternion startRotation = playerCamera.transform.rotation;
        float time = 0f;

        eye.SetPositionAndRotation(startPosition, startRotation);
        cutsceneCamera.fieldOfView = playerCamera.fieldOfView;
        cutsceneCamera.gameObject.SetActive(true);
        playerCamera.gameObject.SetActive(false);

        while (time < zoomSeconds)
        {
            time += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, time / zoomSeconds);
            eye.SetPositionAndRotation(Vector3.Lerp(startPosition, fishView.position, progress), Quaternion.Slerp(startRotation, fishView.rotation, progress));
            yield return null;
        }
    }

    IEnumerator ShowFish()
    {
        Vector3 shown = fishGod.transform.position + Vector3.down * fishShowDrop;
        Vector3 hidden = shown + Vector3.down * fishHideDepth;

        PoseFins();
        fishGod.transform.position = hidden;
        fishGod.SetActive(true);

        yield return MoveFish(hidden, shown, fishRiseSeconds);
        yield return new WaitForSeconds(fishShowSeconds);
        yield return MoveFish(shown, hidden, fishSinkSeconds);

        fishGod.SetActive(false);
    }

    IEnumerator MoveFish(Vector3 from, Vector3 to, float seconds)
    {
        float time = 0f;

        while (time < seconds)
        {
            time += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, time / seconds);
            fishGod.transform.position = Vector3.Lerp(from, to, progress);
            yield return null;
        }
    }

    void PoseFins()
    {
        if (isFishPosed)
        {
            return;
        }

        isFishPosed = true;

        SkinnedMeshRenderer skin = fishGod.GetComponentInChildren<SkinnedMeshRenderer>(true);
        Transform spine = skin.rootBone;
        Vector3 tail = spine.up;

        foreach (Transform bone in skin.bones)
        {
            if (!IsFinRoot(bone, spine))
            {
                continue;
            }

            Vector3 axis = Vector3.Cross(bone.up, tail).normalized;
            bone.rotation = Quaternion.AngleAxis(finSweep, axis) * bone.rotation;

            if (bone.childCount > 0)
            {
                Transform tip = bone.GetChild(0);
                tip.rotation = Quaternion.AngleAxis(finBend, axis) * tip.rotation;
            }
        }
    }

    bool IsFinRoot(Transform bone, Transform spine)
    {
        return bone != spine && bone.parent == spine.parent;
    }

    float DistanceToWindow()
    {
        Vector3 toWindow = windowSpot.position - player.transform.position;
        toWindow.y = 0f;
        return toWindow.magnitude;
    }
}
