using UnityEngine;

public class LookPrompt : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject prompt;

    // ----- Settings -----
    [SerializeField] private float lookDistance = 3f;

    void Update()
    {
        prompt.SetActive(LooksAtHidingSpot());
    }

    bool LooksAtHidingSpot()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, lookDistance, ~0, QueryTriggerInteraction.Collide))
        {
            return hit.collider.CompareTag("HidingSpot");
        }

        return false;
    }
}
