using System.Collections.Generic;
using System.Numerics;
using UnityEditor;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance;
    public PlayerPiece[] pieces;
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject); // Evita duplicatas
            return;
        }
    }

    void Start()
    {
        PlayerManager.Instance.RegisterPlayer(this);
    }

    public void SetPieceSkin(string Skin)
    {
        foreach (var p in pieces)
        {
            p.SetSkin(Skin);
        }
    }

    public void EnableTurn()
    {
        Debug.Log($"É a vez do jogador: {pieces[0].color}");
        TurnTimer.Instance.StartTimer();
        
        QuadrantHighlighter.Instance.Highlight(pieces[0].color);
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
        TurnTimer.Instance.StopTimer();

        QuadrantHighlighter.Instance.ClearAll();
    }

    public void Move(int diceValue)
    {
        pieces[0].Move(diceValue);
    }

    public PlayerPiece HasExactlyOneValidPiece()
    {
        PlayerPiece foundPiece = null;
        int count = 0;

        foreach (var piece in pieces)
        {
            if (piece.currentStep != -1)
            {
                count++;
                if (count > 1)
                {
                    return null;
                }
                foundPiece = piece;
            }
        }
        return count == 1 ? (PlayerPiece)foundPiece : null;
    }
}