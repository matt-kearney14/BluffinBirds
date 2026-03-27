using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Player
{
    public string playerName;

    public int stack;
    public int streetContribution;

    public bool isFolded;
    public bool isAllIn;
    public int totalContribution;
    public bool hasActed;

    public List<CardData> holeCards = new List<CardData>();

    public Player(string name, int startingStack)
    {
        playerName = name;
        stack = startingStack;
        streetContribution = 0;
        isFolded = false;
        isAllIn = false;
        hasActed = false;
    }

    public void ResetForNewHand()
    {
        holeCards.Clear();
        streetContribution = 0;
        isFolded = false;
        isAllIn = false;
        hasActed = false;
        totalContribution = 0;
    }
}