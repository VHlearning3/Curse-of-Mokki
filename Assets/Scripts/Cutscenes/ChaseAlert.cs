using UnityEngine;

public class ChaseAlert : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private WolfChase wolf;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private TipBox tips;

    // ----- Settings -----
    [SerializeField] private string tipText = "RUN! Hold Shift and get to the cave!";
    [SerializeField] private float lookSeconds = 1f;
    [SerializeField] private float lookHeight = 0.8f;

    void OnEnable()
    {
        wolf.OnChaseStarted += Alert;
    }

    void OnDisable()
    {
        wolf.OnChaseStarted -= Alert;
    }

    void Alert()
    {
        Vector3 wolfHead = wolf.transform.position + Vector3.up * lookHeight;
        player.GetComponent<PlayerCamera>().LookAt(wolfHead, lookSeconds);
        tips.Show(tipText);
    }
}
