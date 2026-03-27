using UnityEngine;

public class Card : MonoBehaviour
{
    private Sprite frontSprite;
    private Sprite backSprite;
    private SpriteRenderer spriteRenderer;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

  public void SetCard(CardData card, Sprite back)
{
    frontSprite = card.sprite;
    backSprite = back;
    ShowBack();
}

    public void ShowFront()
    {
        spriteRenderer.sprite = frontSprite;
    }

    public void ShowBack()
    {
        spriteRenderer.sprite = backSprite;
    }
}