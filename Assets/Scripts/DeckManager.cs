using UnityEngine;
using System.Collections.Generic;

public class DeckManager : MonoBehaviour
{
    public Sprite[] cardSprites; // 52 ordered sprites
    public Sprite cardBack;
    public GameObject cardPrefab;

    private List<CardData> deck = new List<CardData>();
    private int currentIndex = 0;

    public void InitializeDeck()
    {
        BuildDeck();
        Shuffle();
        currentIndex = 0;
    }

    private void BuildDeck()
    {
        deck.Clear();

        int spriteIndex = 0;

        for (int r = 0; r < 13; r++)
        {
            for (int s = 0; s < 4; s++)
            {
                deck.Add(new CardData(
                    (Rank)r,
                    (Suit)s,
                    cardSprites[spriteIndex]
                ));

                spriteIndex++;
            }
        }
    }

    private void Shuffle()
    {
        for (int i = 0; i < deck.Count; i++)
        {
            int rand = Random.Range(i, deck.Count);

            CardData temp = deck[i];
            deck[i] = deck[rand];
            deck[rand] = temp;
        }
    }

    public CardData DrawCard()
    {
        if (currentIndex >= deck.Count)
        {
            Debug.LogError("Deck empty.");
            return null;
        }

        return deck[currentIndex++];
    }
}