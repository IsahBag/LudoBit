using System.Collections.Generic;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    public static PlayerManager Instance;

    public List<PlayerController> players = new List<PlayerController>();
    private int currentPlayerIndex = 0;

    public PlayerPiece selectedPiece;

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
    }
    public void NextTurn()
    {
        players[currentPlayerIndex].DisableTurn();
        currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
        players[currentPlayerIndex].EnableTurn();
    }

    public PlayerController GetCurrentPlayer()
    {
        return players[currentPlayerIndex];
    }

    public void SelectPiece(PlayerPiece piece)
    {
        // Verifica se a peça pertence ao jogador atual
        if (!GetCurrentPlayer().HasPiece(piece))
        {
            Debug.Log("Essa peça não pertence ao jogador da vez.");
            return;
        }

        // Se já havia uma peça selecionada, desmarca ela
        if (selectedPiece != null)
            selectedPiece.SetSelected(false);

        // Marca a nova peça
        selectedPiece = piece;
        selectedPiece.SetSelected(true);
    }

    public void ClearSelection()
    {
        if (selectedPiece != null)
        {
            selectedPiece.SetSelected(false);
            selectedPiece = null;
        }
    }
}
