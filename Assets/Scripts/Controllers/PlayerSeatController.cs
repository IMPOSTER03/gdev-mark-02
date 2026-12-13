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
        // Your implementation
        foreach (Transform child in handContainer)
        {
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
}