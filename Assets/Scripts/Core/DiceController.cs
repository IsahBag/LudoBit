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

  public void OnRollButtonPressed()
  {
    StartCoroutine(RollDice());
  }

  public System.Collections.IEnumerator RollDice()
  {
    DisableRollButon();

    int roll = Random.Range(1, 7);

    SoundManager.Instance.PlayDice();

    Debug.Log("Rolou: " + roll + (bonusSystem.getBonusDiceNumber() > 0 ? "/Bonus: " + bonusSystem.getBonusDiceNumber().ToString(): ""));
    roll = bonusSystem.applyBonusDiceNumberToRoll(roll);

    yield return StartCoroutine(RollDiceAnimation(roll));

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

  System.Collections.IEnumerator RollDiceAnimation(int result)
  {
      int totalFaces = diceFaces.Length;
      int totalSteps = totalFaces * 2 + result - 1; // 2 voltas + resultado

      int currentIndex = 0;

      for (int i = 0; i < totalSteps; i++)
      {
          // Desativa todas as faces
          for (int j = 0; j < totalFaces; j++)
          {
              diceFaces[j].SetActive(false);
          }

          // Ativa a próxima face
          diceFaces[currentIndex].SetActive(true);

          currentIndex = (currentIndex + 1) % totalFaces;

          yield return new WaitForSeconds(0.07f); // velocidade da rotação
      }

      // Corrige para ativar apenas o resultado final
      for (int j = 0; j < totalFaces; j++)
      {
          diceFaces[j].SetActive(j == result - 1);
      }
  }

}