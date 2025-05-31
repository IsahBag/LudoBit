using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class SalaManager : NetworkBehaviour
{
    [Header("Botões de Cor")]
    public Button botaoVermelho;
    public Button botaoAzul;
    public Button botaoVerde;
    public Button botaoAmarelo;
    
    [Header("Botão Jogar")]
    public Button botaoJogar;

    private void Awake()
    {
        // Configura os listeners dos botões
        botaoVermelho.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.red));
        botaoAzul.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.blue));
        botaoVerde.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.green));
        botaoAmarelo.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.yellow));
        
        botaoJogar.onClick.AddListener(ValidarEJogar);

        
    }

    public override void OnNetworkSpawn()
    {
        // Mostra "Jogar" apenas para o HOST
        botaoJogar.gameObject.SetActive(IsServer);
    }

    // Chamado quando um botão de cor é clicado
    private void RegistrarCor(PlayerDataManager.PlayerColor cor)
    {
        if (!IsClient) return;

        string skin = "Standard"; // Pode ser customizado posteriormente
        PlayerDataManager.Instance.RequestPlayerRegistration(cor, skin);

        Debug.Log($"<color=cyan>[UI]</color> Registrando cor: {cor}");
    }

    // Chamado quando "Jogar" é pressionado
    private void ValidarEJogar()
    {
        if (!IsServer) return;

        var players = PlayerDataManager.Instance.GetAllPlayers();
        string errorMessage = "";

        // Validação
        if (players.Count < 2 || players.Count > 4)
        {
            errorMessage = "Número de jogadores inválido (mín: 2, máx: 4).";
            Debug.LogError($" {errorMessage}");
            return;
        }

        foreach (var player in players.Values)
        {
            if (player.color == PlayerDataManager.PlayerColor.None)
            {
                errorMessage = $"Jogador {player.clientId} não escolheu cor!";
                Debug.LogError($" {errorMessage}");
                return;
            }
        }

        // Se todas as validações passarem
        NetworkManager.Singleton.SceneManager.LoadScene("Ludo", LoadSceneMode.Single);
        Debug.Log("<color=green></color> Iniciando jogo na cena Ludo...");
    }

    // Atualiza UI com cores disponíveis
    private void Update()
    {
        if (!IsClient) return;

        var coresDisponiveis = PlayerDataManager.Instance.GetAvailableColors();
        botaoVermelho.interactable = coresDisponiveis.Contains(PlayerDataManager.PlayerColor.red);
        botaoAzul.interactable = coresDisponiveis.Contains(PlayerDataManager.PlayerColor.blue);
        botaoVerde.interactable = coresDisponiveis.Contains(PlayerDataManager.PlayerColor.green);
        botaoAmarelo.interactable = coresDisponiveis.Contains(PlayerDataManager.PlayerColor.yellow);
    }
}