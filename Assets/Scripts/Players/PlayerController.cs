using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public PlayerPiece[] pieces;

    void Start()
    {
        PlayerManager.Instance.RegisterPlayer(this);
    }

    public void EnableTurn()
    {
        Debug.Log($"É a vez do jogador: {pieces[0].color}");
        Debug.Log("É sua vez!");
    }

    public bool HasPiece(PlayerPiece piece)
    {
        foreach (var p in pieces)
            if (p == piece) return true;
        return false;
    }

    public void DisableTurn()
    {
        Debug.Log("Sua vez acabou!");
    }

    public void Move(int diceValue)
    {
        pieces[0].Move(diceValue);
    }
}