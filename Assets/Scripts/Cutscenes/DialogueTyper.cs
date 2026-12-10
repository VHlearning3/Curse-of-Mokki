using TMPro;
using UnityEngine;

public class DialogueTyper : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private TextMeshProUGUI label;

    // ----- Settings -----
    [SerializeField] private float lettersPerSecond = 45f;

    // ----- State -----
    private string shownText;
    private float visibleLetters;

    void LateUpdate()
    {
        if (label.text != shownText)
        {
            shownText = label.text;
            visibleLetters = 0f;
        }
        visibleLetters = Mathf.Min(visibleLetters + lettersPerSecond * Time.deltaTime, shownText.Length);
        label.maxVisibleCharacters = (int)visibleLetters;
    }
}
