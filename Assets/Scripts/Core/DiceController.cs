using UnityEngine;
using UnityEngine.UI;

public class DiceController : MonoBehaviour
{
    public Button rollButton;
    public GameObject[] diceFaces;

    public void RollDice()
    {
        int roll = Random.Range(1, 7);
        Debug.Log("Rolou: " + roll);
        UpdateDiceFace(roll);

        PlayerManager.Instance.SetRolledValue(roll);

        var movable = PlayerManager.Instance.GetMovablePieces(roll);
        if (movable == null)
        {
            return;
        }

        if (movable.Count == 0)
        {
          Debug.Log("Nenhuma peça pode se mover. Passando o turno...");
          PlayerManager.Instance.NextTurn();
          return;
        }

        PlayerManager.Instance.AllowSelection(true);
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