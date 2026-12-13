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
}