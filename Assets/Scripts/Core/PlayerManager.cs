using System.Collections.Generic;
using Unity.VisualScripting; // Usado em player.GameObject().name == "YellowPlayer"
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance;

    public List<PlayerController> players = new List<PlayerController>();
    private int currentPlayerIndex = 0;

    public PlayerPiece selectedPiece;
    private bool canSelect = false;
    private int rolledValue = 0;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Start()
    {
        if (players.Count > 0)
        {
            players[0].EnableTurn();
        }
    }

    public void RegisterPlayer(PlayerController player)
    {
        players.Add(player);

        // TODO: Set skin default
        string playerName = player.GameObject().name.Replace("Player", "");
        string skinFileName = $"{playerName.ToLower()}Standart.png";
        player.SetPieceSkin(skinFileName);
    }

    public void NextTurn(string next = null)
    {
        // Finaliza o turno atual
        ClearSelection();
        SetRolledValue(0);
        AllowSelection(false);

        if (selectedPiece != null)
        {
            selectedPiece.SetSelected(false);
            selectedPiece = null;
        }

        TurnTimer.Instance.StopTimer(); // Garante que o timer seja interrompido

        players[currentPlayerIndex].DisableTurn();

        // Passa para o próximo jogador
        currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;

        // Inicia novo turno
        players[currentPlayerIndex].EnableTurn();
        TurnTimer.Instance.StartTimer(); // Reinicia o timer para o novo jogador

        DiceController.Instance.EnableRollButton();

        if (!string.IsNullOrEmpty(next) && next == "repeat")
        {
            Debug.Log("Repetindo jogada: peça nova");
            return;
        }

        players[currentPlayerIndex].DisableTurn();
        currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
        players[currentPlayerIndex].EnableTurn();

    }

    public PlayerController GetCurrentPlayer()
    {
        return players[currentPlayerIndex];
    }

    public void AllowSelection(bool value) => canSelect = value;
    public void SetRolledValue(int value) => rolledValue = value;
    public int GetRolledValue() => rolledValue;

    public List<PlayerPiece> GetMovablePieces(int roll)
    {
        var currentPlayer = GetCurrentPlayer();
        var movablePieces = new List<PlayerPiece>();

        var autoMove = GetCurrentPlayer().HasExactlyOneValidPiece();
        if (autoMove != null && roll != 6)
        {
            Debug.Log("Movendo Jogador Automaticamente");
            autoMove.Move(roll);
            NextTurn();
        }
        var autoMovablePiece = currentPlayer.HasExactlyOneValidPiece();
        if (autoMovablePiece != null && roll != 6)
        {
            Debug.Log("Movendo Jogador Automaticamente");
            autoMovablePiece.Move(roll);
            movablePieces = null;
            return movablePieces;
        }

        foreach (var piece in GetCurrentPlayer().pieces)
        {
            if (IsPieceMovable(piece, roll))
            {
                movablePieces.Add(piece);
            }
        }
        return movablePieces;
    }

    private bool IsPieceMovable(PlayerPiece piece, int roll)
    {
        return (piece.currentStep == -1 && roll == 6) || (piece.currentStep >= 0);
    }

    public void SelectPiece(PlayerPiece piece)
    {
        if (!canSelect || !GetCurrentPlayer().HasPiece(piece)) return;

        var movable = GetMovablePieces(rolledValue);
        if (!movable.Contains(piece))
        {
            Debug.Log("Essa peça não pode se mover com esse valor.");
            return;
        }

        if (selectedPiece != null) selectedPiece.SetSelected(false);

        string newPiece = null;

        if (piece.currentStep == -1)
        {
            newPiece = "repeat";
        }
        Debug.Log(newPiece);

        selectedPiece = piece;
        selectedPiece.SetSelected(true);
        selectedPiece.Move(rolledValue, newPiece);

        ClearSelection();
        selectedPiece = null;
        canSelect = false;


    }

    public void ClearSelection()
    {
        if (selectedPiece != null)
        {
            selectedPiece.SetSelected(false);
            selectedPiece = null;
        }
    }

    public bool IsBlockedByEnemy(Transform stepPosition, string movingColor)
    {
        Dictionary<string, int> countByColor = new();

        foreach (var player in players)
        {
            foreach (var piece in player.pieces)
            {
                if (piece.currentStep >= 0 &&
                    BoardManager.Instance.GetStep(piece.color, piece.currentStep) == stepPosition)
                {
                    if (!countByColor.ContainsKey(piece.color))
                        countByColor[piece.color] = 0;

                    countByColor[piece.color]++;
                }
            }
        }

        foreach (var kvp in countByColor)
        {
            if (kvp.Key != movingColor && kvp.Value >= 2)
            {
                return true; // Bloqueado por duas peças de outra cor
            }
        }

        return false;
    }

    public void CheckCapture(PlayerPiece mover)
    {
        Transform pos = BoardManager.Instance.GetStep(mover.color, mover.currentStep);

        foreach (var player in players)
        {
            if (player.pieces[0].color == mover.color) continue;

            List<PlayerPiece> enemiesOnSameSpot = new();

            foreach (var piece in player.pieces)
            {
                if (piece.currentStep >= 0 &&
                    BoardManager.Instance.GetStep(piece.color, piece.currentStep) == pos)
                {
                    enemiesOnSameSpot.Add(piece);
                }
            }

            if (enemiesOnSameSpot.Count == 1)
            {
                var toCapture = enemiesOnSameSpot[0];

                Debug.Log($"Peça {toCapture.color} capturada!");
                toCapture.currentStep = -1;
                toCapture.transform.position = toCapture.GetStartPosition();
            }
        }
    }
}