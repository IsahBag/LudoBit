using UnityEngine;

public class QuadrantHighlighter : MonoBehaviour
{
    public static QuadrantHighlighter Instance;

    public GameObject redHighlight;
    public GameObject blueHighlight;
    public GameObject greenHighlight;
    public GameObject yellowHighlight;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void Highlight(string color)
    {
        redHighlight.SetActive(color == "RED");
        blueHighlight.SetActive(color == "BLUE");
        greenHighlight.SetActive(color == "GREEN");
        yellowHighlight.SetActive(color == "YELLOW");
    }

    public void ClearAll()
    {
        redHighlight.SetActive(false);
        blueHighlight.SetActive(false);
        greenHighlight.SetActive(false);
        yellowHighlight.SetActive(false);
    }
}