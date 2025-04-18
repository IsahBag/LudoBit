using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public int numberOfPlayers;
    public string currentTurn = "RED";
    public bool gameEnded = false;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void SetPlayers(int count)
    {
        numberOfPlayers = count;
        SceneManager.LoadScene("Ludo");
    }

    public void EndGame()
    {
        gameEnded = true;
        Debug.Log("Fim de jogo");
    }

    public void ChangeTurn()
    {
        Debug.Log("Trocar vez");
    }
}
