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
    public void SetCard(NetworkCard card)
    {
        if (card == null)
            return;

        if (card.rank < 2 || card.rank > 14)
        {
            Debug.LogError("Invalid card rank: " + card.rank);
            return;
        }

        if (!System.Enum.TryParse<Suit>(
            card.suit,
            true,
            out Suit suit))
        {
            Debug.LogError("Invalid card suit: " + card.suit);
            return;
        }

        Card localCard = new Card((Rank)card.rank, suit);

        SetCard(localCard);
        SetFaceUp(true);
    }

    public void SetHiddenCard()
    {
        rankTop.text = "";
        rankBottom.text = "";
        suitText.text = "";

        SetFaceUp(false);
    }
}
