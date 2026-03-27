using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using pheval;
using System.Collections;

public class GameManager : MonoBehaviour
{
    // =========================================================
    // INSPECTOR REFERENCES
    // =========================================================

    public DeckManager deckManager;
    public Transform[] playerCardSlots;
    public Transform[] communityCardSlots;
    public bool autoPlay = false;

    // =========================================================
    // PRIVATE STATE
    // =========================================================

    private List<Player> players = new List<Player>();
    private List<CardData> communityCards = new List<CardData>();

    private List<GameObject> activeCardVisuals = new List<GameObject>();
    private List<GameObject> activeCommunityCardVisuals = new List<GameObject>();

    public PlayerUIManager playerUIManager;
    public GameLog gameLog; 
    private int currentPlayerIndex = 0;
    private int dealerIndex = 0;
    private int smallBlindIndex;
    private int bigBlindIndex;

    private int pot = 0;
    private int highestBet = 0;
    private int lastAggressorIndex = -1;
    private int minimumRaiseAmount = 0;

    private const int SmallBlindAmount = 50;
    private const int BigBlindAmount = 100;
    public GameObject raisePanel;
    public UnityEngine.UI.Slider raiseSlider;
    public TMPro.TextMeshProUGUI raiseAmountText;

    private GameState currentState;

    private bool IsHeadsUp => ActivePlayerCount() == 2;

    public enum GameState
    {
        Preflop,
        Flop,
        Turn,
        River,
        Showdown
    }

    // =========================================================
    // UNITY LIFECYCLE
    // =========================================================

    void Start()
{
    deckManager.InitializeDeck();

    if (GameSettings.Instance != null && GameSettings.Instance.players.Count >= 2)
    {
        foreach (PlayerSetup setup in GameSettings.Instance.players)
            players.Add(new Player(setup.name, setup.startingChips));
    }
    else
    {
        // Fallback for testing directly in game scene
        players.Add(new Player("Player 1", 1000));
        players.Add(new Player("Player 2", 1000));
    }
    playerUIManager.Initialize(players);
    StartNewHand();
    
}

    // =========================================================
    // HAND SETUP
    // =========================================================

    private void StartNewHand()
    {
        CancelInvoke();
        ClearCardVisuals();

        if (ActivePlayerCountWithChips() <= 1)
        {
            gameLog.AddMessage("=== Game Over ===");
            gameLog.AddMessage(players.First(p => p.stack > 0).playerName + " wins the game!");
            return;
        }

        pot = 0;
        highestBet = 0;
        lastAggressorIndex = -1;
        minimumRaiseAmount = 0;
        communityCards.Clear();

        foreach (Player p in players)
            p.ResetForNewHand();

        dealerIndex = GetNextActivePlayer(dealerIndex);

        AssignBlinds();
        deckManager.InitializeDeck();
        PostBlinds();

        minimumRaiseAmount = highestBet;

        DealHoleCards();
        currentState = GameState.Preflop;
        SetPreflopAction();

        gameLog.Clear();
        gameLog.AddMessage("=== New Hand ===");
        gameLog.AddMessage(players[smallBlindIndex].playerName + " posts small blind " + SmallBlindAmount);
        gameLog.AddMessage(players[bigBlindIndex].playerName + " posts big blind " + BigBlindAmount);

        DisplayCurrentPlayerCards();

        if (autoPlay)
            Invoke(nameof(AutoAction), 1f);
    }

    private void DealHoleCards()
    {
        foreach (Player p in players)
        {
            p.holeCards.Add(deckManager.DrawCard());
            p.holeCards.Add(deckManager.DrawCard());
        }
    }

    private void AssignBlinds()
    {
        if (IsHeadsUp)
        {
            smallBlindIndex = dealerIndex;
            bigBlindIndex = GetNextActivePlayer(dealerIndex);
        }
        else
        {
            smallBlindIndex = GetNextActivePlayer(dealerIndex);
            bigBlindIndex = GetNextActivePlayer(smallBlindIndex);
        }
    }

private void PostBlinds()
{
    Player sb = players[smallBlindIndex];
    Player bb = players[bigBlindIndex];

    CommitChips(sb, SmallBlindAmount);
    CommitChips(bb, BigBlindAmount);

    highestBet = Mathf.Max(sb.streetContribution, bb.streetContribution);
    lastAggressorIndex = -1; // ← was bigBlindIndex, this was ending rounds too early
    Debug.Log($"Blinds posted. Pot: {pot}");
}

    // =========================================================
    // PLAYER ACTIONS
    // =========================================================

    public void OnFoldPressed()  => PlayerFold();
    public void OnCallPressed()  => PlayerCall();
    public void OnRaisePressed()
{
    Player p = players[currentPlayerIndex];
    int callAmount = highestBet - p.streetContribution;
    int minRaise = minimumRaiseAmount;
    int maxRaise = p.stack - callAmount; // can't raise more than remaining stack

    if (maxRaise <= minRaise)
    {
        // Not enough chips to raise, just call instead
        PlayerCall();
        return;
    }

    raiseSlider.minValue = minRaise;
    raiseSlider.maxValue = maxRaise;
    raiseSlider.value = minRaise;

    UpdateRaiseText();
    raisePanel.SetActive(true);
}

public void OnRaiseSliderChanged()
{
    UpdateRaiseText();
}

public void OnConfirmRaisePressed()
{
    raisePanel.SetActive(false);
    PlayerRaise((int)raiseSlider.value);
}

public void OnCancelRaisePressed()
{
    raisePanel.SetActive(false);
}

private void UpdateRaiseText()
{
    raiseAmountText.text = "Raise: " + (int)raiseSlider.value;
}

    public void PlayerFold()
    {
        players[currentPlayerIndex].hasActed = true;   // ← ADD
        players[currentPlayerIndex].isFolded = true;
        Debug.Log(players[currentPlayerIndex].playerName + " FOLDS");
        gameLog.AddMessage(players[currentPlayerIndex].playerName + " folds");
        AdvanceTurn();
    }

    public void PlayerCall()
    {
        Player p = players[currentPlayerIndex];
            p.hasActed = true;                             // ← ADD
        int amountToCall = highestBet - p.streetContribution;
        CommitChips(p, amountToCall);
        Debug.Log($"{p.playerName} CALLS {amountToCall}. Stack: {p.stack}. Pot: {pot}");
        if (amountToCall == 0)
            gameLog.AddMessage(p.playerName + " checks");
        else
            gameLog.AddMessage(p.playerName + " calls " + amountToCall);
        AdvanceTurn();
    }

    public void PlayerRaise(int raiseAmount)
    {
        if (raiseAmount < minimumRaiseAmount)
            return;

        Player p = players[currentPlayerIndex];
            p.hasActed = true;                             // ← ADD
        int totalCommit = (highestBet - p.streetContribution) + raiseAmount;

        CommitChips(p, totalCommit);

        minimumRaiseAmount = raiseAmount;
        highestBet = p.streetContribution;
        lastAggressorIndex = currentPlayerIndex;

        Debug.Log($"{p.playerName} RAISES by {raiseAmount}. Total commit: {totalCommit}. Pot: {pot}");
        gameLog.AddMessage(p.playerName + " raises by " + raiseAmount);
        AdvanceTurn();
    }

    private void CommitChips(Player p, int amount)
    {
        if (amount >= p.stack)
        {
            amount = p.stack;
            p.isAllIn = true;
            gameLog.AddMessage(p.playerName + " is all in!");
        }

        p.stack -= amount;
        p.streetContribution += amount;
        p.totalContribution += amount;
        pot += amount;
        playerUIManager.UpdateChips();
    }

    // =========================================================
    // TURN FLOW
    // =========================================================

    private void AdvanceTurn()
    {
        if (autoPlay)
        {
            Invoke(nameof(AutoAction), 1f);
            return;
        }

        if (OnlyOnePlayerRemaining())
        {
            EndHandEarly();
            return;
        }

        if (AllRemainingPlayersAllIn())
        {
            FastForwardToShowdown();
            return;
        }

        int nextIndex = GetNextActivePlayer(currentPlayerIndex);

        if (IsBettingRoundComplete(nextIndex))
        {
            EndBettingRound();
            return;
        }

        currentPlayerIndex = nextIndex;
        Debug.Log("Switching to: " + players[currentPlayerIndex].playerName);
        DisplayCurrentPlayerCards();
    }

    private void EndBettingRound()
{
    foreach (Player p in players)
    {
        p.streetContribution = 0;
        p.hasActed = false;  // ← ADD THIS
    }

    highestBet = 0;
    lastAggressorIndex = -1;
    minimumRaiseAmount = 0;

    switch (currentState)
    {
        case GameState.Preflop:
            DealFlop();
            currentState = GameState.Flop;
            break;

        case GameState.Flop:
            DealTurn();
            currentState = GameState.Turn;
            break;

        case GameState.Turn:
            DealRiver();
            currentState = GameState.River;
            break;

        case GameState.River:
            ResolveShowdown();
            return;
    }

    Debug.Log("STATE: " + currentState);
    DisplayCommunityCards();

    if (AllRemainingPlayersAllIn())
    {
        FastForwardToShowdown();
        return;
    }

    SetPostflopAction();
    DisplayCurrentPlayerCards();

    if (autoPlay)
        Invoke(nameof(AutoAction), 1f);
}

    // =========================================================
    // STREETS
    // =========================================================

    private void DealFlop()
    {
        communityCards.Add(deckManager.DrawCard());
        communityCards.Add(deckManager.DrawCard());
        communityCards.Add(deckManager.DrawCard());
    }

    private void DealTurn()  => communityCards.Add(deckManager.DrawCard());
    private void DealRiver() => communityCards.Add(deckManager.DrawCard());

    private void RevealRemainingCommunityCards()
    {
        while (communityCards.Count < 5)
            communityCards.Add(deckManager.DrawCard());
    }

    private void FastForwardToShowdown()
    {
        gameLog.AddMessage("All players all in — running it out");
        RevealRemainingCommunityCards();
        DisplayCommunityCards();
        ResolveShowdown();
    }

    // =========================================================
    // SHOWDOWN
    // =========================================================

    private void ResolveShowdown()
    {
        List<Player> activePlayers = players
            .Where(p => !p.isFolded && p.totalContribution > 0)
            .ToList();

        Dictionary<Player, int> scores = new Dictionary<Player, int>();

        foreach (Player p in activePlayers)
        {
            scores[p] = Eval.Eval7(
                ToPHEvalId(p.holeCards[0]),
                ToPHEvalId(p.holeCards[1]),
                ToPHEvalId(communityCards[0]),
                ToPHEvalId(communityCards[1]),
                ToPHEvalId(communityCards[2]),
                ToPHEvalId(communityCards[3]),
                ToPHEvalId(communityCards[4])
            );
        }

        foreach (SidePot potLayer in BuildSidePots())
        {
            int bestScore = potLayer.eligiblePlayers.Min(p => scores[p]);

            var winners = potLayer.eligiblePlayers
                .Where(p => scores[p] == bestScore)
                .ToList();

            int share = potLayer.amount / winners.Count;

            foreach (Player winner in winners)
            {
                winner.stack += share;
                Debug.Log($"{winner.playerName} wins {share}");
                gameLog.AddMessage(winner.playerName + " wins " + share + " chips");
            }
        }

        pot = 0;
        StartNewHand();
    }

    private List<SidePot> BuildSidePots()
    {
        List<SidePot> pots = new List<SidePot>();

        List<Player> activePlayers = players
            .Where(p => !p.isFolded && p.totalContribution > 0)
            .OrderBy(p => p.totalContribution)
            .ToList();

        int previousContribution = 0;

        while (activePlayers.Count > 0)
        {
            int currentContribution = activePlayers[0].totalContribution;
            int layerSize = currentContribution - previousContribution;

            if (layerSize > 0)
            {
                SidePot newPot = new SidePot();

                foreach (Player p in activePlayers)
                {
                    newPot.amount += layerSize;
                    newPot.eligiblePlayers.Add(p);
                }

                pots.Add(newPot);
                previousContribution = currentContribution;
            }

            activePlayers.RemoveAll(p => p.totalContribution == currentContribution);
        }

        return pots;
    }

    private byte ToPHEvalId(CardData card)
    {
        return (byte)(((int)card.rank * 4) + (int)card.suit);
    }

    // =========================================================
    // BETTING ROUND HELPERS
    // =========================================================

    // Replace IsBettingRoundComplete
private bool IsBettingRoundComplete(int nextIndex)
{
    if (!AllBetsMatched()) return false;
    if (!AllPlayersActed()) return false;

    if (lastAggressorIndex != -1)
        return nextIndex == lastAggressorIndex;

    return true;
}


    private bool AllBetsMatched()
    {
        return players
            .Where(p => !p.isFolded && !p.isAllIn)
            .All(p => p.streetContribution == highestBet);
    }

    private bool AllPlayersActed()
{
    return players
        .Where(p => !p.isFolded && !p.isAllIn)
        .All(p => p.hasActed);
}

    private bool OnlyOnePlayerRemaining() => players.Count(p => !p.isFolded) == 1;

    private bool AllRemainingPlayersAllIn()
    {
        return players
            .Where(p => !p.isFolded)
            .All(p => p.isAllIn);
    }

    private void EndHandEarly()
    {
        Player winner = players.First(p => !p.isFolded);
        winner.stack += pot;
        pot = 0;
        gameLog.AddMessage(winner.playerName + " wins uncontested pot of " + pot);
        StartNewHand();
    }

    // =========================================================
    // POSITION HELPERS
    // =========================================================

    private int GetNextActivePlayer(int fromIndex)
    {
        int index = fromIndex;

        do
        {
            index = (index + 1) % players.Count;
        }
        while (players[index].isFolded || players[index].isAllIn);

        return index;
    }

    private void SetPreflopAction()
    {
        currentPlayerIndex = IsHeadsUp
            ? smallBlindIndex
            : GetNextActivePlayer(bigBlindIndex);
    }

    private void SetPostflopAction()
    {
        currentPlayerIndex = GetNextActivePlayer(dealerIndex);
    }

    private int ActivePlayerCount() => players.Count(p => !p.isFolded);
    private int ActivePlayerCountWithChips() => players.Count(p => p.stack > 0);

    // =========================================================
    // AUTO PLAY
    // =========================================================

    private void AutoAction()
    {
        Player player = players[currentPlayerIndex];

        if (player.isFolded || player.isAllIn)
        {
            GoToNextPlayer();
            return;
        }

        int callAmount = highestBet - player.streetContribution;

        if (callAmount <= 0)
        {
            Debug.Log(player.playerName + " checks");
        }
        else
        {
            player.stack -= callAmount;
            player.streetContribution += callAmount;
            player.totalContribution += callAmount;
            pot += callAmount;
            Debug.Log($"{player.playerName} calls {callAmount}");
        }

        GoToNextPlayer();
    }

    private void GoToNextPlayer()
    {
        int nextIndex = (currentPlayerIndex + 1) % players.Count;

        if (IsBettingRoundComplete(nextIndex))
            EndBettingRound();
        else
        {
            currentPlayerIndex = nextIndex;
            AdvanceTurn();
        }
    }

    // =========================================================
    // VISUALS
    // =========================================================

    private void ClearCardVisuals()
    {
        foreach (GameObject obj in activeCardVisuals)
            Destroy(obj);
        activeCardVisuals.Clear();

        foreach (GameObject obj in activeCommunityCardVisuals)
            Destroy(obj);
        activeCommunityCardVisuals.Clear();
    }

    private void DisplayCurrentPlayerCards()
    {
        foreach (GameObject obj in activeCardVisuals)
            Destroy(obj);
        activeCardVisuals.Clear();

        Player p = players[currentPlayerIndex];

        for (int i = 0; i < 2; i++)
        {
            GameObject cardObj = Instantiate(deckManager.cardPrefab);
            cardObj.transform.position = playerCardSlots[i].position;

            Card cardVisual = cardObj.GetComponent<Card>();
            cardVisual.SetCard(p.holeCards[i], deckManager.cardBack);
            cardVisual.ShowFront();

            activeCardVisuals.Add(cardObj);
        }

         gameLog.AddMessage(p.playerName + "'s turn");
    }

    private void DisplayCommunityCards()
{
    for (int i = activeCommunityCardVisuals.Count; i < communityCards.Count; i++)
    {
        GameObject cardObj = Instantiate(deckManager.cardPrefab);
        cardObj.transform.position = communityCardSlots[i].position;

        Card cardVisual = cardObj.GetComponent<Card>();
        cardVisual.SetCard(communityCards[i], deckManager.cardBack);
        cardVisual.ShowBack();

        activeCommunityCardVisuals.Add(cardObj);

        int capturedIndex = i;
        Card capturedCard = cardVisual;
        StartCoroutine(RevealCardAfterDelay(capturedCard, capturedIndex * 0.1f));
    }
}

private IEnumerator RevealCardAfterDelay(Card card, float delay)
{
    yield return new WaitForSeconds(delay);
    if (card != null)
        card.ShowFront();
}
}