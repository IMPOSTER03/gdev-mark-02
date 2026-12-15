using UnityEngine;
using TMPro;

public class CardController : MonoBehaviour
{
    [SerializeField] private TMP_Text rankTop;
    [SerializeField] private TMP_Text rankBottom;
    [SerializeField] private TMP_Text suitText;
    [SerializeField] private GameObject cardBack;

    private bool isFaceUp = true;

    private string GetRankText(Rank rank)
    {
        return rank switch
        {
            Rank.Ace => "A",
            Rank.King => "K",
            Rank.Queen => "Q",
            Rank.Jack => "J",
            _ => ((int)rank).ToString()
        };
    }

    private string GetSuitText(Suit suit)
    {
        return suit switch
        {
            Suit.Hearts => "♥",
            Suit.Diamonds => "♦",
            Suit.Clubs => "♣",
            Suit.Spades => "♠",
            _ => throw new System.ArgumentOutOfRangeException(nameof(suit))
        };
    }

    public void SetCard(Card card)
    {
        string rank = GetRankText(card.Rank);
        string suit = GetSuitText(card.Suit);
        rankTop.text = rank;
        rankBottom.text = rank;
        suitText.text = suit;

        Color cardColor;

        if (suit == "♥" || suit == "♦")
        {
            cardColor = Color.red;
        }
        else
        {
            cardColor = Color.black;
        }

        rankTop.color = cardColor;
        rankBottom.color = cardColor;
        suitText.color = cardColor;
    }

    public void SetFaceUp(bool faceUp)
    {
        isFaceUp = faceUp;
        cardBack.SetActive(!faceUp);
    }

    public void FlipCard()
    {
        SetFaceUp(!isFaceUp);
    }
}
