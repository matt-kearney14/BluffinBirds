using System.Collections.Generic;
using UnityEngine;

public class GameSettings : MonoBehaviour
{
    public static GameSettings Instance;

    public List<PlayerSetup> players = new List<PlayerSetup>();

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
}

[System.Serializable]
public class PlayerSetup
{
    public string name;
    public int startingChips;
}