
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameUIController : MonoBehaviour
{
    [Header("Game Manager")]
    [SerializeField] private GameManager gameManager;

    [Header("Game Information")]
    [SerializeField] private TMP_Text potText;
    [SerializeField] private TMP_Text currentBetText;
    [SerializeField] private TMP_Text turnText;
    [SerializeField] private TMP_Text winnerText;

    [Header("Action Controls")]
    [SerializeField] private Button callButton;
    [SerializeField] private Button raiseButton;
    [SerializeField] private Button foldButton;
    [SerializeField] private Button nextRoundButton;

    [SerializeField] private TMP_InputField raiseAmountInput;

    [SerializeField] private TMP_Text callButtonText;

    private void OnEnable()
    {
        gameManager.OnGameStateChanged += RefreshUI;

        callButton.onClick.AddListener(OnCallClicked);

        raiseButton.onClick.AddListener(OnRaiseClicked);

        foldButton.onClick.AddListener(OnFoldClicked);

        nextRoundButton.onClick.AddListener(OnNextRoundClicked);

        raiseAmountInput.onValueChanged.AddListener(
            OnRaiseAmountChanged
        );

        RefreshUI();
    }

    private void OnDisable()
    {
        gameManager.OnGameStateChanged -= RefreshUI;

        callButton.onClick.RemoveListener(OnCallClicked);

        raiseButton.onClick.RemoveListener(OnRaiseClicked);

        foldButton.onClick.RemoveListener(OnFoldClicked);

        nextRoundButton.onClick.RemoveListener(OnNextRoundClicked);

        raiseAmountInput.onValueChanged.RemoveListener(
            OnRaiseAmountChanged
        );
    }

    private void OnCallClicked()
    {
        gameManager.PerformAction(
            gameManager.CurrentPlayer,
            PlayerAction.Call
        );
    }

    private void OnRaiseClicked()
    {
        if (!int.TryParse(
            raiseAmountInput.text,
            out int raiseAmount))
        {
            return;
        }

        gameManager.PerformAction(
            gameManager.CurrentPlayer,
            PlayerAction.Raise,
            raiseAmount
        );
    }

    private void OnFoldClicked()
    {
        gameManager.PerformAction(
            gameManager.CurrentPlayer,
            PlayerAction.Fold
        );
    }

    private void OnNextRoundClicked()
    {
        gameManager.StartNewRound();
    }

    private void OnRaiseAmountChanged(string value)
    {
        RefreshActionButtons();
    }

    public void RefreshUI()
    {
        potText.text = $"Pot: {gameManager.Pot}";

        currentBetText.text =
            $"Current Bet: {gameManager.CurrentBet}";

        winnerText.text = gameManager.WinnerMessage;

        bool isBetting =
            gameManager.State == RoundState.Betting;

        bool isCompleted =
            gameManager.State == RoundState.Completed;

        if (isBetting && gameManager.CurrentPlayer != null)
        {
            turnText.text =
                $"{gameManager.CurrentPlayer.Name}'s Turn";
        }
        else if (isCompleted)
        {
            turnText.text = "Round Completed";
        }
        else
        {
            turnText.text = "Waiting...";
        }

        callButton.gameObject.SetActive(isBetting);

        raiseButton.gameObject.SetActive(isBetting);

        foldButton.gameObject.SetActive(isBetting);

        raiseAmountInput.gameObject.SetActive(isBetting);

        nextRoundButton.gameObject.SetActive(isCompleted);

        nextRoundButton.interactable =
            gameManager.CanStartNewRound;

        RefreshActionButtons();
    }

    private void RefreshActionButtons()
    {
        Player currentPlayer = gameManager.CurrentPlayer;

        callButton.interactable =
            gameManager.CanPerformAction(
                currentPlayer,
                PlayerAction.Call
            );

        foldButton.interactable =
            gameManager.CanPerformAction(
                currentPlayer,
                PlayerAction.Fold
            );

        bool validRaiseAmount = int.TryParse(
            raiseAmountInput.text,
            out int raiseAmount
        );

        raiseButton.interactable =
            validRaiseAmount &&
            gameManager.CanPerformAction(
                currentPlayer,
                PlayerAction.Raise,
                raiseAmount
            );

        int amountToCall = gameManager.AmountToCall;

        callButtonText.text =
            amountToCall == 0
                ? "CHECK"
                : $"CALL {amountToCall}";
    }
}