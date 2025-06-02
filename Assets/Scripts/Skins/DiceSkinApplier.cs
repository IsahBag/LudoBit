using UnityEngine;
using Unity.Netcode;

public class DiceSkinApplier : NetworkBehaviour
{
    [Tooltip("Arraste os SpriteRenderers das 6 faces do dado aqui, na ordem da face 1 à face 6.")]
    public SpriteRenderer[] faceRenderers = new SpriteRenderer[6];

    void Awake()
    {
        // Validação dos faceRenderers (como antes)
        bool renderersOk = true;
        if (faceRenderers == null || faceRenderers.Length != 6)
        {
            Debug.LogError("[DiceSkinApplier] Array 'faceRenderers' precisa conter exatamente 6 SpriteRenderers. Configure no prefab!", this);
            renderersOk = false;
        }
        else
        {
            for (int i = 0; i < faceRenderers.Length; i++)
            {
                if (faceRenderers[i] == null)
                {
                    Debug.LogError($"[DiceSkinApplier] SpriteRenderer da Face {i + 1} não está atribuído no array 'faceRenderers'.", this);
                    renderersOk = false;
                    break;
                }
            }
        }
        if (!renderersOk) this.enabled = false;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        AttemptApplySkin();
    }
    
    public void AttemptApplySkin()
    {
        ApplySkinWithLocalTheme();
    }

    private void ApplySkinWithLocalTheme()
    {
        // MODIFICAÇÃO CHAVE AQUI:
        if (LocalSkinManager.Instance == null || !LocalSkinManager.Instance.IsInitialized)
        {
            Debug.LogWarning($"[DiceSkinApplier] LocalSkinManager.Instance não encontrado ou NÃO INICIALIZADO para {gameObject.name}. Tentando aplicar skin mais tarde.", this);
            Invoke(nameof(AttemptApplySkin), 0.5f); // Tenta novamente
            return;
        }
        if (faceRenderers == null || faceRenderers.Length != 6) return;

        string themeToApply = LocalSkinManager.Instance.LocalPlayerSelectedSkin;
        if (string.IsNullOrEmpty(themeToApply))
        {
            Debug.LogWarning($"[DiceSkinApplier] Tema local do LocalSkinManager está vazio para {gameObject.name}. Usando 'Standard'.", this);
            themeToApply = "Standard";
        }

        //Debug.Log($"[DiceSkinApplier] Aplicando tema local '{themeToApply}' ao dado {gameObject.name}.");
        for (int i = 0; i < faceRenderers.Length; i++)
        {
            if (faceRenderers[i] != null)
            {
                string faceNumber = (i + 1).ToString();
                faceRenderers[i].sprite = SkinManager.LoadDiceSprite(faceNumber, themeToApply);
                if (faceRenderers[i].sprite == null)
                    Debug.LogWarning($"[DiceSkinApplier] Falha ao carregar sprite da face {faceNumber} do dado: Tema Local '{themeToApply}'. Verifique Recursos.", this);
            }
        }
    }
}