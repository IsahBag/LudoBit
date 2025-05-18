using UnityEngine;

public class TestPieceMover : MonoBehaviour
{
    public PlayerPiece pieceToMove;
    public int stepsToMove = 3;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            pieceToMove.Move(stepsToMove);
            PlayerManager.Instance.CheckCapture(pieceToMove);
        }
    }

}
