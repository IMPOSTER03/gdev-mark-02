using UnityEngine;
using TMPro;

public class PlayerSeatController : MonoBehaviour
{
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text chipBalanceText;
    [SerializeField] private Transform handContainer;
    [SerializeField] private CardController cardPrefab;

    private Player player;
    private bool isLocalPlayer;

    public void Initialize(Player player, bool isLocalPlayer)
    {
        // Your implementation
        this.player = player;
        this.isLocalPlayer = isLocalPlayer;
        RefreshPlayerInfo();
        RenderHand();
    }

    public void RefreshPlayerInfo()
    {
        // Your implementation
        playerNameText.text = isLocalPlayer ? $"{player.Name} (YOU)": player.Name;
        chipBalanceText.text = $"{player.Chips} Chips";
    }

    public void RenderHand()
    {
        // Your implementation
        ClearHandUI();
        foreach (Card card in player.Hand)
        {
            CardController cardView = Instantiate(
                cardPrefab,
                handContainer
            );

            cardView.SetCard(card);
            cardView.SetFaceUp(isLocalPlayer);
        }
    }

    private void ClearHandUI()
    {
        foreach (Transform child in handContainer)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }
    public void SetCurrentTurn(bool isCurrentTurn)
    {
        playerNameText.color = isCurrentTurn
            ? new Color32(233, 196, 106, 255)
            : Color.white;
    }
    public void SetFoldedState()
    {
        float opacity = player.IsFolded ? 0.4f : 1f;

        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = opacity;
        }
    }
    public void RevealHand()
    {
        if (player.IsFolded)
        {
            return;
        }

        foreach (Transform child in handContainer)
        {
            CardController card =
                child.GetComponent<CardController>();

            if (card != null)
            {
                card.SetFaceUp(true);
            }
        }
    }
    public void UpdateNetworkPlayer(
        PublicPlayerData player,
        bool isLocalPlayer)
    {
        string displayName = player.name;

        if (isLocalPlayer)
        {
            displayName += " (YOU)";
        }

        if (!player.isConnected)
        {
            displayName += " (Disconnected)";
        }

        playerNameText.text = displayName;

        chipBalanceText.text = $"{player.chips} Chips";

        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup != null)
        {
            canvasGroup.alpha = !player.isConnected
                ? 0.25f
                : player.isFolded
                    ? 0.4f
                    : 1f;
        }
    }
    public void RenderHiddenHand(int cardCount)
    {
        ClearHandUI();

        for (int i = 0; i < cardCount; i++)
        {
            CardController cardView = Instantiate(
                cardPrefab,
                handContainer
            );

            cardView.SetHiddenCard();
        }
    }
    public void RenderNetworkHand(
        System.Collections.Generic.List<NetworkCard> cards)
    {
        ClearHandUI();

        if (cards == null)
            return;

        foreach (NetworkCard card in cards)
        {
            CardController cardView = Instantiate(
                cardPrefab,
                handContainer
            );

            cardView.SetCard(card);
        }
    }
}