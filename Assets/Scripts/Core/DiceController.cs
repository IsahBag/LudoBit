using UnityEngine;
using UnityEngine.UI;

public class DiceController : MonoBehaviour
{
    public Button rollButton;
    public GameObject[] diceFaces; // Elementos que mostram as animações
    private int diceResult = 0;

    public void RollDice()
    {
        int roll = Random.Range(1, 7);
        Debug.Log("Rolou: " + roll);

        if (PlayerManager.Instance.selectedPiece != null)
        {
            PlayerManager.Instance.selectedPiece.Move(roll);
            PlayerManager.Instance.ClearSelection();
            PlayerManager.Instance.selectedPiece.SetSelected(false);
            PlayerManager.Instance.selectedPiece = null;
        }
        else
        {
            Debug.Log("Nenhuma peça selecionada.");
        }
    }


    void UpdateDiceFace(int number)
    {
        for (int i = 0; i < diceFaces.Length; i++)
            diceFaces[i].SetActive(i == number - 1);
    }

    public void EnableRoll()
    {
        rollButton.interactable = true;
    }
}
