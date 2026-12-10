using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TipBox : MonoBehaviour
{
    // ----- References -----
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text label;

    // ----- Settings -----
    [SerializeField] private float showSeconds = 5f;
    [SerializeField] private float fadeTime = 0.4f;

    // ----- State -----
    private Queue<string> waiting = new Queue<string>();
    private float timeLeft;

    void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft > 0f)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.deltaTime / fadeTime);
            return;
        }

        group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.deltaTime / fadeTime);
        if (group.alpha <= 0f && waiting.Count > 0)
        {
            label.text = waiting.Dequeue();
            timeLeft = showSeconds;
        }
    }

    public void Show(string text)
    {
        waiting.Enqueue(text);
    }
}
