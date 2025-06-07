using UnityEngine;
using Unity.Netcode;

public class PawnSkinApplier : NetworkBehaviour
{
    public SpriteRenderer pawnSpriteRenderer;
    public Pawn pawnScript;
    private bool colorIsInitialized = false;

    [Header("Configuração de Escala")]
    [Tooltip("Fator de escala para aplicar apenas aos peões da skin 'StarWars'. 1 = 100% (normal).")]
    public float starWarsPawnScale = 0.15f;

    [Tooltip("Fator de escala para TODAS as outras skins que não são a 'StarWars'.")]
    public float defaultPawnScale = 0.20f;

    void Awake()
    {
        if (pawnSpriteRenderer == null)
            Debug.LogError($"[PawnSkinApplier] ({gameObject.name}) Componente SpriteRenderer não encontrado!", this);
        if (pawnScript == null)
            Debug.LogError($"[PawnSkinApplier] ({gameObject.name}) Script 'Pawn.cs' não encontrado!", this);
    }

    public void AttemptApplySkin()
    {
        colorIsInitialized = true;
        ApplySkinWithLocalTheme();
    }

    private void ApplySkinWithLocalTheme()
    {
        if (!colorIsInitialized)
        {
            return;
        }
        if (pawnSpriteRenderer == null || pawnScript == null)
        {
            Debug.LogError($"[PawnSkinApplier] ({gameObject.name}) SpriteRenderer ou PawnScript nulo em ApplySkinWithLocalTheme. Retornando.");
            return;
        }

        if (LocalSkinManager.Instance == null || !LocalSkinManager.Instance.IsInitialized)
        {
            Debug.LogWarning($"[PawnSkinApplier] ({gameObject.name}) LocalSkinManager não pronto. Instância Nula: {LocalSkinManager.Instance == null}, Não Inicializado: {(LocalSkinManager.Instance != null && !LocalSkinManager.Instance.IsInitialized)}. Tentando novamente em 0.5s.", this);
            Invoke(nameof(AttemptApplySkin), 0.5f); // Chama AttemptApplySkin que então chama este método
            return;
        }

        PlayerDataManager.PlayerColor colorEnum = pawnScript.OwnerPlayerColor.Value;
        if (colorEnum == PlayerDataManager.PlayerColor.None)
        {
            Debug.LogWarning($"[PawnSkinApplier] ({gameObject.name}) Cor do peão ainda é 'None' no momento de aplicar a skin. O Pawn.cs deveria chamar AttemptApplySkin novamente quando a cor for definida.", this);
            return;
        }

        string themeToApply = LocalSkinManager.Instance.LocalPlayerSelectedSkin;
        string colorString = ConvertPlayerColorToString(colorEnum);

        if (string.IsNullOrEmpty(colorString))
        {
            Debug.LogError($"[PawnSkinApplier] ({gameObject.name}) String da cor é nula ou vazia para colorEnum '{colorEnum}'. Não é possível carregar sprite.", this);
            return;
        }

        if (string.IsNullOrEmpty(themeToApply)) // Fallback caso LocalPlayerSelectedSkin seja nulo/vazio por algum motivo
        {
            Debug.LogWarning($"[PawnSkinApplier] ({gameObject.name}) 'themeToApply' (de LocalPlayerSelectedSkin) está vazio. Usando 'Standard'.", this);
            themeToApply = "Standard";
        }

        Sprite loadedSprite = SkinManager.LoadPawnSprite(themeToApply, colorString);
        pawnSpriteRenderer.sprite = loadedSprite;

        if (loadedSprite == null)
        {
            // O SkinManager.cs já deve ter logado um erro específico se o sprite (tema ou standard) não foi encontrado.
            // Este log confirma que o resultado final no PawnSkinApplier é um sprite nulo.
            Debug.LogWarning($"[PawnSkinApplier] ({gameObject.name}) FALHA FINAL AO CARREGAR SPRITE do peão. O SpriteRenderer.sprite é NULO após tentar carregar: Tema '{themeToApply}', Cor '{colorString}'. Verifique se os arquivos existem em Resources (incluindo o fallback para 'Standard').", this);
        }
        else
        {
            if (string.Equals(themeToApply, "StarWars", System.StringComparison.InvariantCultureIgnoreCase))
            {
                // Se a skin for "StarWars", aplica a escala customizada
                transform.localScale = new Vector3(starWarsPawnScale, starWarsPawnScale, 1f);
            }
            else
            {
                // Para qualquer outra skin, agora usa a variável de escala padrão
                transform.localScale = new Vector3(defaultPawnScale, defaultPawnScale, 1f); // Modifique esta linha
                transform.rotation = Quaternion.identity;
            }
        }
    }

    private string ConvertPlayerColorToString(PlayerDataManager.PlayerColor playerColor)
    {
        return playerColor switch
        {
            PlayerDataManager.PlayerColor.blue => "blue",
            PlayerDataManager.PlayerColor.red => "red",
            PlayerDataManager.PlayerColor.green => "green",
            PlayerDataManager.PlayerColor.yellow => "yellow",
            _ => null
        };
    }
}