using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

public class LudoGameManager : NetworkBehaviour
{
    public static LudoGameManager Instance { get; private set; }

    private List<ulong> playerTurnOrder = new List<ulong>();
    private int currentTurnIndex = 0;

    public NetworkVariable<ulong> currentPlayerTurnId = new NetworkVariable<ulong>();
    public NetworkVariable<PlayerDataManager.PlayerColor> currentPlayerTurnColor = new NetworkVariable<PlayerDataManager.PlayerColor>();

    private Dictionary<ulong, PlayerDataManager.PlayerInfo> allPlayers; // Variável para armazenar GetAllPlayers()

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            allPlayers = PlayerDataManager.Instance.GetAllPlayers(); // Salvar GetAllPlayers()
            InitializeTurnOrder();
            RandomizeFirstTurn();
            SetNextTurn(); // Iniciar o primeiro turno

            // Exibir um item do dicionário (para debug)
            if (allPlayers.Count > 0)
            {
                var firstPlayer = allPlayers.First();
                Debug.Log($"[LudoGameManager] Primeiro jogador: ClientId={firstPlayer.Value.clientId}, Cor={firstPlayer.Value.color}, Skin={firstPlayer.Value.skin}");
            }
        }
    }

    private void InitializeTurnOrder()
    {
        playerTurnOrder.Clear();
        foreach (var player in allPlayers.Values.OrderBy(p => p.color))
        {
            playerTurnOrder.Add(player.clientId);
        }
    }

    private void RandomizeFirstTurn()
    {
        if (!IsServer) return;

        if (playerTurnOrder.Count > 0)
        {
            currentTurnIndex = Random.Range(0, playerTurnOrder.Count);
            currentPlayerTurnId.Value = playerTurnOrder[currentTurnIndex];

            var currentPlayerInfo = PlayerDataManager.Instance.GetPlayerInfo(currentPlayerTurnId.Value);
            currentPlayerTurnColor.Value = currentPlayerInfo.color;
        }
    }
    public void SetNextTurn()
    {
        if (!IsServer) return;

        currentTurnIndex++; // Incrementar o índice
        if (currentTurnIndex >= playerTurnOrder.Count)
        {
            currentTurnIndex = 0; // Voltar ao início se exceder
        }

        currentPlayerTurnId.Value = playerTurnOrder[currentTurnIndex];

        // Obter a cor do jogador atual
        var currentPlayerInfo = PlayerDataManager.Instance.GetPlayerInfo(currentPlayerTurnId.Value);
        currentPlayerTurnColor.Value = currentPlayerInfo.color;

        Debug.Log($"[LudoGameManager] Próximo turno: ClientId={currentPlayerTurnId.Value}, Cor={currentPlayerTurnColor.Value}");
    }

    public ulong GetCurrentPlayerTurnId()
    {
        return currentPlayerTurnId.Value;
    }

    public PlayerDataManager.PlayerColor GetCurrentPlayerTurnColor()
    {
        return currentPlayerTurnColor.Value;
    }
}