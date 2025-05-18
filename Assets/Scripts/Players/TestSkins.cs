using UnityEngine;

public class TestSkins : MonoBehaviour
{
    public string skinName = "Standard";
    public GameObject boardBackground;
    public GameObject redPlayer;
    public GameObject bluePlayer;
    public GameObject yellowPlayer;
    public GameObject greenPlayer;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            TrocaSkinBoard();
        }

        if (Input.GetKeyDown(KeyCode.DownArrow))
        {
            TrocarSkinDoPlayer(redPlayer, "red");
            TrocarSkinDoPlayer(bluePlayer, "blue");
            TrocarSkinDoPlayer(yellowPlayer, "yellow");
            TrocarSkinDoPlayer(greenPlayer, "green");
        }
    }

    public void TrocaSkinBoard()
    {
        var bg = SkinManager.LoadBoardBackground(skinName);
        if (bg != null && boardBackground != null)
        {
            boardBackground.GetComponent<SpriteRenderer>().sprite = bg;
            // Removido Debug.Log de sucesso
        }
        else
        {
            Debug.LogError("Falha ao aplicar skin. Sprite ou GameObject nulo.");
        }
    }

    private void TrocarSkinDoPlayer(GameObject player, string color)
    {
        if (player == null)
        {
            Debug.LogError($"{color}Pawn não atribuído no Inspector.");
            return;
        }

        var sprite = SkinManager.LoadPawnSprite(skinName, color);
        if (sprite == null)
        {
            Debug.LogError($"Falha ao carregar sprite do peão {color}.");
            return;
        }

        for (int i = 0; i < player.transform.childCount; i++)
        {
            Transform child = player.transform.GetChild(i);
            var sr = child.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = sprite;
                // Removido Debug.Log de troca de sprite para evitar excesso de logs
            }
            else
            {
                Debug.LogWarning($"SpriteRenderer não encontrado no filho {child.name} do {color}Pawn");
            }
        }
    }
}