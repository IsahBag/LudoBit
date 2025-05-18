using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class SkinManager
{
    private const string basePath = "Assets/Art/Skins/";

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

    public static List<Sprite> LoadDiceSprites(string skinName)
    {
        List<Sprite> diceSprites = new List<Sprite>();
        for (int i = 1; i <= 6; i++)
        {
            string path = $"Skins/{skinName}/Dice/{i}";
            var sprite = Resources.Load<Sprite>(path);

            if (sprite != null)
                diceSprites.Add(sprite);
            else
                Debug.LogWarning($"Sprite NÃO encontrado: {path}");
        }
        return diceSprites;
    }
    
    public static void ApplyDiceSkin(string skinName, Transform diceFacesTransform)
    {
        if (diceFacesTransform == null)
        {
            Debug.LogError("diceFacesTransform é null");
            return;
        }

        List<Sprite> diceSprites = LoadDiceSprites(skinName);

        if (diceSprites == null || diceSprites.Count == 0)
        {
            Debug.LogError("Nenhum sprite de dado carregado para a skin: " + skinName);
            return;
        }

        for (int i = 0; i < 6; i++)
        {
            string faceName = "DiceFace" + (i + 1);
            Transform faceTransform = diceFacesTransform.Find(faceName);

            if (faceTransform == null)
            {
                Debug.LogWarning($"Filho {faceName} não encontrado em DiceFaces");
                continue;
            }

            SpriteRenderer sr = faceTransform.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                Debug.LogWarning($"{faceName} não possui SpriteRenderer");
                continue;
            }

            if (i < diceSprites.Count && diceSprites[i] != null)
            {
                sr.sprite = diceSprites[i];
                // Removido Debug.Log de aplicação de sprite para evitar excesso de logs
            }
            else
            {
                Debug.LogWarning($"Sprite para {faceName} não encontrado ou é null");
            }
        }
    }

    public static Sprite LoadThumbnail(string skinName)
    {
        string path = $"{basePath}{skinName}/Thumbnail/thumbnail.png";
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}