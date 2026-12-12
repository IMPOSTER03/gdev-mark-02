using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private CardController cardPrefab;
    [SerializeField] private Transform playerHand;
    private readonly DeckManager deckManager = new DeckManager();
    private const int CardsPerPlayer = 3;

    void Start()
    {
        deckManager.GenerateDeck();
        deckManager.ShuffleDeck();
        for (int i = 0; i < CardsPerPlayer; i++)
        {
            Card card = deckManager.DrawCard();
            CreateCard(card);
        }
        Debug.Log($"Remaining cards: {deckManager.RemainingCards}");
    }

    private void CreateCard(Card card)
    {
        CardController cardView = Instantiate(
            cardPrefab,
            playerHand
        );

        cardView.SetCard(card);
    }
}