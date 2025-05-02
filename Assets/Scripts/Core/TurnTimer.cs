using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TurnTimer : MonoBehaviour
{
    public static TurnTimer Instance;

    public float turnDuration = 30f;
    private float timer;
    private int seconds;
    private bool isRunning = false;

    public TMP_Text timerText; // Atribua no Inspector

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    void Update()
    {
        if (!isRunning) return;

        timer -= Time.deltaTime;
        if (timerText != null)
            seconds = Mathf.FloorToInt(timer);
            timerText.text = $"00:{seconds:D2}";

        if (timer <= 0f)
        {
            StopTimer();
            Debug.Log("Tempo esgotado! Passando o turno...");
            
            // Limpa estado do turno atual antes de passar
            PlayerManager.Instance.ClearSelection();
            PlayerManager.Instance.SetRolledValue(0);
            PlayerManager.Instance.AllowSelection(false);
            
            PlayerManager.Instance.NextTurn();
        }
    }

    public void StartTimer()
    {
        timer = turnDuration;
        isRunning = true;
    }

    public void StopTimer()
    {
        isRunning = false;
    }
}
