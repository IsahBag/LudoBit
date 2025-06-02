using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class SalaManager : NetworkBehaviour
{
    [Header("Botões de Cor")]
    public Button botaoVermelho;
    public Button botaoAzul;
    public Button botaoVerde;
    public Button botaoAmarelo;
    
    [Header("Botão Jogar")]
    public Button botaoJogar;
    
    [Header("Seleção de Skin")]
    public Image skinThumbnailImage; // Imagem para mostrar a miniatura da skin
    public Button botaoSkinAnterior;
    public Button botaoSkinProxima;
    
    // Lista de nomes das skins disponíveis (correspondem aos nomes das pastas em Resources/Skins)
    private List<string> availableSkinNames = new List<string> { "Standard", "Jungle", "HarryPotter", "StarWars" };
    private int currentSkinIndex = 0;
    private string selectedSkinName;

    private void Awake()
    {
        // Configura os listeners dos botões
        botaoVermelho.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.red));
        botaoAzul.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.blue));
        botaoVerde.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.green));
        botaoAmarelo.onClick.AddListener(() => RegistrarCor(PlayerDataManager.PlayerColor.yellow));

        botaoJogar.onClick.AddListener(ValidarEJogar);

        // Configura os listeners dos botões do carrossel de skins
        if (botaoSkinAnterior != null)
            botaoSkinAnterior.onClick.AddListener(SelecionarSkinAnterior);
        if (botaoSkinProxima != null)
            botaoSkinProxima.onClick.AddListener(SelecionarSkinProxima);

        // Inicializa a seleção de skin
        if (availableSkinNames.Count > 0)
        {
            AtualizarDisplaySkin();
        }
        else
        {
            Debug.LogError("[SalaManager] Nenhuma skin configurada na lista availableSkinNames!");
            if (skinThumbnailImage != null) skinThumbnailImage.gameObject.SetActive(false); // Opcional: esconder se não há skins
        }
    }

    public override void OnNetworkSpawn()
    {
        // Mostra "Jogar" apenas para o HOST
        botaoJogar.gameObject.SetActive(IsServer);
    }

    private void SelecionarSkinAnterior()
    {
        if (availableSkinNames.Count == 0) return;
        currentSkinIndex--;
        if (currentSkinIndex < 0)
        {
            currentSkinIndex = availableSkinNames.Count - 1;
        }
        AtualizarDisplaySkin();
    }

    private void SelecionarSkinProxima()
    {
        if (availableSkinNames.Count == 0) return;
        currentSkinIndex++;
        if (currentSkinIndex >= availableSkinNames.Count)
        {
            currentSkinIndex = 0;
        }
        AtualizarDisplaySkin();
    }

    private void AtualizarDisplaySkin()
    {
        if (availableSkinNames.Count == 0 || currentSkinIndex < 0 || currentSkinIndex >= availableSkinNames.Count)
        {
            Debug.LogError("[SalaManager] Índice de skin inválido ou lista de skins vazia.");
            if (skinThumbnailImage != null) skinThumbnailImage.sprite = null; // Limpa a imagem
            selectedSkinName = "Standard"; // Fallback para Standard se algo der errado
            return;
        }

        selectedSkinName = availableSkinNames[currentSkinIndex];
        Debug.Log($"<color=magenta>[UI]</color> Skin selecionada: {selectedSkinName}");

        if (skinThumbnailImage != null)
        {
            skinThumbnailImage.sprite = SkinManager.LoadSkinThumbnail(selectedSkinName);
            if (skinThumbnailImage.sprite == null)
            {
                Debug.LogWarning($"<color=yellow>[UI]</color> Miniatura para a skin '{selectedSkinName}' não pôde ser carregada. Verifique o caminho e o nome do arquivo.");
                // Poderia definir um sprite padrão aqui se a miniatura não for encontrada
            }
        }
    }

    // Chamado quando um botão de cor é clicado
    private void RegistrarCor(PlayerDataManager.PlayerColor cor)
    {
        if (!IsClient) return;

        string skinParaRegistrar = string.IsNullOrEmpty(selectedSkinName) ? "Standard" : selectedSkinName;
        PlayerDataManager.Instance.RequestPlayerRegistration(cor, skinParaRegistrar);

        Debug.Log($"<color=cyan>[UI]</color> Registrando cor: {cor} com skin: {skinParaRegistrar}");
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