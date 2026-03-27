using UnityEngine;

public enum Suit { Clubs, Diamonds, Hearts, Spades }

public enum Rank
{
    Two, Three, Four, Five, Six, Seven,
    Eight, Nine, Ten, Jack, Queen, King, Ace
}

[System.Serializable]
public class CardData
{
    public Rank rank;
    public Suit suit;
    public Sprite sprite;

    public CardData(Rank r, Suit s, Sprite spr)
    {
        rank = r;
        suit = s;
        sprite = spr;
    }
}