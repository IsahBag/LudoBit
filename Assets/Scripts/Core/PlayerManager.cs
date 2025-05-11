using System.Collections.Generic;
using System.Security.Cryptography;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance;

    public List<PlayerController> players = new List<PlayerController>();
    private readonly List<string> turnOrder = new() { "RED", "GREEN", "YELLOW", "BLUE" };
    private int currentPlayerIndex = 0;
    private int startPlayerSort;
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
            players.Sort((a, b) =>
            {
                int indexA = turnOrder.IndexOf(a.pieces[0].color);
                int indexB = turnOrder.IndexOf(b.pieces[0].color);
                return indexA.CompareTo(indexB);
            });
            currentPlayerIndex = UnityEngine.Random.Range(0, players.Count);
            players[currentPlayerIndex].EnableTurn();
        }
    }

    public void RegisterPlayer(PlayerController player)
    {
        players.Add(player);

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
                if (piece.currentStep >= 0)
                {
                    Vector3 piecePosition = BoardManager.Instance.GetStep(piece.color, piece.currentStep).position;
                    if (piecePosition == stepPosition.position)
                    {
                        if (!countByColor.ContainsKey(piece.color))
                        {
                            countByColor[piece.color] = 0;
                        }
                        countByColor[piece.color]++;
                    }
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
        Vector3 pos = BoardManager.Instance.GetStep(mover.color, mover.currentStep).position;

        foreach (var player in players)
        {
            if (player.pieces[0].color == mover.color) continue;

            List<PlayerPiece> enemiesOnSameSpot = new List<PlayerPiece>();

            foreach (var piece in player.pieces)
            {
                Debug.Log("piece.currentStep = " + piece.currentStep);
                if (piece.currentStep >= 0)
                {
                    Vector3 enemyPosition = BoardManager.Instance.GetStep(piece.color, piece.currentStep).position;
                    if (enemyPosition == pos)
                    {
                        enemiesOnSameSpot.Add(piece);
                        Debug.Log("enemiesOnSameSpot on same spot =" + enemiesOnSameSpot);
                    }
                }
            }

            if (enemiesOnSameSpot.Count == 1)
            {

                var toCapture = enemiesOnSameSpot[0];

                Debug.Log($"Peça {toCapture.color} capturada!");
                SoundManager.Instance.PlayCapture();
                toCapture.currentStep = -1;
                toCapture.transform.position = toCapture.startPosition;
            }
        }
    }
}