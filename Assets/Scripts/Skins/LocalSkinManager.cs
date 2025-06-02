using UnityEngine;
using Unity.Netcode; // Necessário para NetworkManager.Singleton.LocalClientId

public class LocalSkinManager : MonoBehaviour
{
    // Singleton para fácil acesso
    public static LocalSkinManager Instance { get; private set; }

    [Header("Referências da Cena")]
    [Tooltip("Arraste o SpriteRenderer do objeto Tabuleiro aqui.")]
    public SpriteRenderer boardRenderer;

    // Armazena a skin que o jogador local selecionou
    private string _localPlayerSelectedSkin = "Standard"; // Padrão inicial
    public string LocalPlayerSelectedSkin => _localPlayerSelectedSkin; // Propriedade pública para leitura

    private bool _isInitialized = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[LocalSkinManager] Destruindo instância duplicada de LocalSkinManager em {gameObject.name}.");
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // DontDestroyOnLoad(gameObject); // Use se este objeto precisar persistir entre cargas de cena (geralmente não necessário se ele estiver apenas na cena Ludo)
    }

    void Start()
    {
        // Tenta inicializar. Se NetworkManager ou PlayerDataManager não estiverem prontos,
        // InitializeLocalSkin tentará novamente com Invoke.
        InitializeLocalSkin();
    }

    public void InitializeLocalSkin() // Tornando público caso precise ser chamado externamente
    {
        if (_isInitialized) return; // Evita reinicialização

        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsClient || !NetworkManager.Singleton.IsConnectedClient)
        {
            Debug.LogWarning("[LocalSkinManager] NetworkManager não está pronto ou não é um cliente conectado. Tentando inicializar skin local novamente em 0.5s.");
            Invoke(nameof(InitializeLocalSkin), 0.5f); // Tenta novamente
            return;
        }

        if (PlayerDataManager.Instance == null)
        {
            Debug.LogWarning("[LocalSkinManager] PlayerDataManager.Instance não disponível. Tentando inicializar skin local novamente em 0.5s.");
            Invoke(nameof(InitializeLocalSkin), 0.5f); // Tenta novamente
            return;
        }

        ulong localClientId = NetworkManager.Singleton.LocalClientId;
        if (PlayerDataManager.Instance.GetAllPlayers().TryGetValue(localClientId, out PlayerDataManager.PlayerInfo localPlayerInfo))
        {
            if (!string.IsNullOrEmpty(localPlayerInfo.skin))
            {
                _localPlayerSelectedSkin = localPlayerInfo.skin;
            }
            else
            {
                _localPlayerSelectedSkin = "Standard"; // Fallback se a skin do jogador não estiver definida no PlayerData
                Debug.LogWarning($"[LocalSkinManager] Skin para o jogador local ({localClientId}) não definida no PlayerDataManager. Usando 'Standard'.");
            }
        }
        else
        {
            _localPlayerSelectedSkin = "Standard"; // Fallback se o jogador local não for encontrado (ex: observador?)
            Debug.LogWarning($"[LocalSkinManager] Informações do jogador local ({localClientId}) não encontradas no PlayerDataManager. Usando 'Standard'.");
        }

        Debug.Log($"[LocalSkinManager] Skin do jogador local ({localClientId}) definida como: '{_localPlayerSelectedSkin}'.");
        _isInitialized = true; // Marca como inicializado
        ApplySkinToBoard();

        // Notifica outros scripts que podem estar esperando pela skin local
        // (Alternativa ao Invoke nos outros scripts, ou eles podem simplesmente checar _isInitialized)
        // Exemplo: public static event System.Action OnLocalSkinInitialized; OnLocalSkinInitialized?.Invoke();
    }

    void ApplySkinToBoard()
    {
        if (!_isInitialized)
        {
            Debug.LogWarning("[LocalSkinManager] Tentando aplicar skin ao tabuleiro antes da inicialização da skin local.");
            return;
        }

        if (boardRenderer != null)
        {
            boardRenderer.sprite = SkinManager.LoadBoardBackground(_localPlayerSelectedSkin);
            if (boardRenderer.sprite == null)
            {
                Debug.LogWarning($"[LocalSkinManager] Não foi possível carregar o fundo do tabuleiro para a skin local: '{_localPlayerSelectedSkin}'. Verifique o caminho em Resources e o nome do arquivo 'background'.");
            }
            else
            {
                Debug.Log($"[LocalSkinManager] Tabuleiro local atualizado com skin: '{_localPlayerSelectedSkin}'.");
            }
        }
        else
        {
            Debug.LogWarning("[LocalSkinManager] Referência do 'boardRenderer' (SpriteRenderer do Tabuleiro) não configurada no Inspector.");
        }
    }

    /// <summary>
    /// Propriedade para outros scripts verificarem se a skin local já foi determinada.
    /// </summary>
    public bool IsInitialized => _isInitialized;
}