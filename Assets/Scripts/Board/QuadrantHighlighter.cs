using UnityEngine;

public class QuadrantHighlighter : MonoBehaviour
{

    public static QuadrantHighlighter Instance { get; private set; }

    public GameObject redHighlight;
    public GameObject blueHighlight;
    public GameObject greenHighlight;
    public GameObject yellowHighlight;

    private void Awake()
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
    }

    public void Highlight(string color)
    {
        // Usar uma string torna a chamada mais simples a partir de outros scripts.
        // A comparação não diferencia maiúsculas de minúsculas por segurança.
        redHighlight.SetActive(color.Equals("RED", System.StringComparison.OrdinalIgnoreCase));
        blueHighlight.SetActive(color.Equals("BLUE", System.StringComparison.OrdinalIgnoreCase));
        greenHighlight.SetActive(color.Equals("GREEN", System.StringComparison.OrdinalIgnoreCase));
        yellowHighlight.SetActive(color.Equals("YELLOW", System.StringComparison.OrdinalIgnoreCase));
    }

    public void ClearAll()
    {
        redHighlight.SetActive(false);
        blueHighlight.SetActive(false);
        greenHighlight.SetActive(false);
        yellowHighlight.SetActive(false);
    }
}