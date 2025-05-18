#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class SkinManager
{
    private const string basePath = "Assets/Art/Skins/";

    //public static SkinManager Instance;

    public static Sprite LoadPawnSprite(string skinName, string color)
    {
        string path = $"{basePath}{skinName}/Pawn/{color.ToLower()}.png";
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    public static Sprite LoadBoardBackground(string skinName)
    {
        string path = $"{basePath}{skinName}/Board/background.png"; // atualizado
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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
                Debug.Log($"Sprite aplicado em {faceName}");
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
#endif