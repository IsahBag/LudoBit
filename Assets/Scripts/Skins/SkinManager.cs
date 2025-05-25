using UnityEngine;

public class SkinManager
{

    public static Sprite LoadPawnSprite(string skinName, string color)
    {
        string path = $"Skins/{skinName}/Pawn/{color}";
        var sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
            Debug.LogError($"Peão não encontrado em: Resources/{path}");
        return sprite;
    }

    public static Sprite LoadBoardBackground(string skinName)
    {
        string path = $"Skins/{skinName}/Board/background";
        var sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
            Debug.LogError($"Sprite não encontrado em: Resources/{path}");
        return sprite;
    }

    public static Sprite LoadDiceSprite(string faceNumber,string skinName = "Standard")
    {
        string path = $"Skins/{skinName}/Dice/{faceNumber}";
        Sprite sprite = Resources.Load<Sprite>(path);
        
        if (sprite == null)
        {
            Debug.LogError($"Face {faceNumber} não encontrada em: {path}");
            return Resources.Load<Sprite>("Skins/Standard/Dice/1"); // Fallback
        }
        return sprite;
    }
}