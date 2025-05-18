using System.Collections.Generic;
using UnityEngine;

public class BoardManager : MonoBehaviour
{
    public static BoardManager Instance;

    public List<Transform> redPath;
    public List<Transform> bluePath;
    public List<Transform> greenPath;
    public List<Transform> yellowPath;

    public SpriteRenderer boardBackground;
    public Transform Dice;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
    void Start()
    {
        ApplySkin("Standard");
    }

    public Transform GetStep(string color, int index)
    {
        switch (color)
        {
            case "RED": return redPath[index];
            case "BLUE": return bluePath[index];
            case "GREEN": return greenPath[index];
            case "YELLOW": return yellowPath[index];
            default: return null;
        }
    }
    public void ApplySkin(string skinName = "Standard")
    {
#if UNITY_EDITOR
        // Trocar background
        var bg = SkinManager.LoadBoardBackground(skinName);
        if (bg != null && boardBackground != null)
            boardBackground.sprite = bg;

        // Trocar dados
        if (Dice == null)
        {
            Debug.LogError("diceFaces não definido no BoardManager");
            return;
        }

        SkinManager.ApplyDiceSkin(skinName, Dice);
#endif
    }
}