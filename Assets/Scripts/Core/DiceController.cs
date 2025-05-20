using System.Net.NetworkInformation;
using UnityEngine;
using UnityEngine.UI;

public class DiceController : MonoBehaviour
{
  public static DiceController Instance;
  [SerializeField] private Button rollButton;
  public GameObject[] diceFaces;
  [SerializeField] private BonusSystem bonusSystem;


  private void Awake()
  {
    if (Instance != null && Instance != this)
    {
      Destroy(gameObject); // Evita duplicatas
      return;
    }

    Instance = this;
    DontDestroyOnLoad(gameObject); // Opcional: mantém entre cenas
  }

  public void RollDice()
  {
    Debug.Log(rollButton.enabled);
    DisableRollButon();
    int roll = Random.Range(1, 7);

    Debug.Log("Rolou: " + roll + (bonusSystem.getBonusDiceNumber() > 0 ? "/Bonus: " + bonusSystem.getBonusDiceNumber().ToString(): ""));

    roll = bonusSystem.applyBonusDiceNumberToRoll(roll);

    UpdateDiceFace(roll);
    PlayerAction(roll);
  }

  void PlayerAction(int roll)
  {
    PlayerManager.Instance.SetRolledValue(roll);

    var movable = PlayerManager.Instance.GetMovablePieces(roll);
    if (movable == null)
    {
      return;
    }
    if (movable.Count == 0)
    {
      if (bonusSystem.isExtraDiceRoll())
      {
        EnableRollButton();
        Debug.Log("Turno extra");
      }
      else
      {
        Debug.Log("Nenhuma peça pode se mover. Passando o turno...");
        PlayerManager.Instance.NextTurn();
        return; 
      }
    }

    PlayerManager.Instance.AllowSelection(true);
  }

  void UpdateDiceFace(int number)
  {
    for (int i = 0; i < diceFaces.Length; i++)
      diceFaces[i].SetActive(i == number - 1);
  }

  void DisableRollButon()
  {
    rollButton.interactable = false;
  }

  public void EnableRollButton()
  {
    rollButton.interactable = true;
  }
}