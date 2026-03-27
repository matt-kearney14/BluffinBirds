using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class PlayerUIManager : MonoBehaviour
{
    public GameObject playerUIPrefab;
    public Transform playerUIContainer;

    private List<TextMeshProUGUI> chipDisplays = new List<TextMeshProUGUI>();
    private List<Player> trackedPlayers;

   public void Initialize(List<Player> players)
{
    Debug.Log("Initialize called with " + players.Count + " players");
    trackedPlayers = players;

    foreach (Player p in players)
    {
        GameObject obj = Instantiate(playerUIPrefab, playerUIContainer);

        Debug.Log("Children: ");
        foreach (Transform child in obj.transform)
            Debug.Log(child.name);

        TextMeshProUGUI nameText = obj.transform.Find("NameText").GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI chipsText = obj.transform.Find("ChipsText").GetComponent<TextMeshProUGUI>();

        nameText.text = p.playerName;
        chipsText.text = p.stack.ToString();

        chipDisplays.Add(chipsText);
    }
}

    public void UpdateChips()
    {
        for (int i = 0; i < trackedPlayers.Count; i++)
            chipDisplays[i].text = trackedPlayers[i].stack.ToString();
    }
}