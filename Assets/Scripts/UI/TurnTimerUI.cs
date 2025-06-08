using UnityEngine;
using TMPro; // Namespace para usar TextMeshPro

[RequireComponent(typeof(TextMeshProUGUI))]
public class TurnTimerUI : MonoBehaviour
{
    // Singleton para fácil acesso.
    public static TurnTimerUI Instance { get; private set; }

    private TextMeshProUGUI timerText;

    // Cores para o feedback visual.
    public Color fullTimeColor = Color.green;
    public Color midTimeColor = Color.yellow;
    public Color lowTimeColor = Color.red;

    void Awake()
    {
        // Configuração do Singleton.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }

        timerText = GetComponent<TextMeshProUGUI>();
    }

    public void UpdateTimer(float currentTime, float maxTime)
    {
        // Garante que o tempo não seja negativo para exibição.
        currentTime = Mathf.Max(0, currentTime);

        // Formata o tempo para o formato MM:SS (minutos:segundos).
        int minutes = Mathf.FloorToInt(currentTime / 60);
        int seconds = Mathf.FloorToInt(currentTime % 60);
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);

        // Calcula a porcentagem de tempo restante.
        float timePercentage = currentTime / maxTime;

        // Altera a cor do texto com base na porcentagem.
        if (timePercentage > 0.5f)
        {
            timerText.color = fullTimeColor;
        }
        else if (timePercentage > 0.25f)
        {
            timerText.color = midTimeColor;
        }
        else
        {
            timerText.color = lowTimeColor;
        }
    }
}