using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [Header("Player Count")]
    public Slider playerCountSlider;
    public TextMeshProUGUI playerCountText;

    [Header("Player Entry Panel")]
    public GameObject playerEntryPrefab;   // prefab for one player's row
    public Transform playerEntryContainer; // scroll view content or panel

    [Header("Start")]
    public Button startButton;

    [Header("Avatars")]
    public Sprite[] avatarSprites;         // assign in Inspector

    private List<PlayerEntryUI> playerEntries = new List<PlayerEntryUI>();

    private int minPlayers = 2;
    private int maxPlayers = 8;

    void Start()
    {
        playerCountSlider.minValue = minPlayers;
        playerCountSlider.maxValue = maxPlayers;
        playerCountSlider.wholeNumbers = true;
        playerCountSlider.value = 2;

        playerCountSlider.onValueChanged.AddListener(OnPlayerCountChanged);
        startButton.onClick.AddListener(OnStartPressed);

        OnPlayerCountChanged(2);
    }

    private void OnPlayerCountChanged(float value)
    {
        int count = (int)value;
        playerCountText.text = count.ToString();

        // Add entries if we need more
        while (playerEntries.Count < count)
        {
            GameObject obj = Instantiate(playerEntryPrefab, playerEntryContainer);
            PlayerEntryUI entry = obj.GetComponent<PlayerEntryUI>();
            entry.SetPlayerNumber(playerEntries.Count + 1);
            playerEntries.Add(entry);
        }

        // Hide entries we don't need
        for (int i = 0; i < playerEntries.Count; i++)
            playerEntries[i].gameObject.SetActive(i < count);
    }

    private void OnStartPressed()
    {
        if (GameSettings.Instance == null)
        {
            GameObject gs = new GameObject("GameSettings");
            gs.AddComponent<GameSettings>();
        }

        GameSettings.Instance.players.Clear();

        int count = (int)playerCountSlider.value;

        for (int i = 0; i < count; i++)
        {
            PlayerSetup setup = playerEntries[i].GetSetup();

            if (string.IsNullOrEmpty(setup.name))
                setup.name = "Player " + (i + 1);

            GameSettings.Instance.players.Add(setup);
        }

        SceneManager.LoadScene("SampleScene"); // match your game scene name
    }
}