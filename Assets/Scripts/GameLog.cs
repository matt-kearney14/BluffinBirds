using UnityEngine;
using TMPro;
using System.Collections.Generic;
public class GameLog : MonoBehaviour
{
    public TextMeshProUGUI logText;
    private List<string> messages = new List<string>();
    private int maxMessages = 6; // only show last 6 messages

    public void AddMessage(string message)
    {
        messages.Add(message);

        if (messages.Count > maxMessages)
            messages.RemoveAt(0);

        logText.text = string.Join("\n", messages);
    }

    public void Clear()
    {
        messages.Clear();
        logText.text = "";
    }
}