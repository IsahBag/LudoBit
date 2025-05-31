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
    
    private Dictionary<ulong, PlayerDataManager.PlayerInfo> allPlayers;

    // --- Novas Variáveis de Estado ---
    // Conta os seis consecutivos para a regra de "3 seis passa a vez" ou "joga de novo"
    private NetworkVariable<int> consecutiveSixes = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    // Armazena o resultado do último dado rolado para o jogador atual agir
    public NetworkVariable<int> lastDiceRollResult = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    // Indica se o jogador atual precisa mover um peão com base no lastDiceRollResult
    public NetworkVariable<bool> needsToMovePawn = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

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
            allPlayers = PlayerDataManager.Instance.GetAllPlayers();
            InitializeTurnOrder();
            StartFirstGameTurn(); // Modificado para configurar o primeiro turno corretamente
            
            if (allPlayers.Count > 0) //
            {
                var firstPlayer = allPlayers.First(); //
                Debug.Log($"[LGM] Primeiro jogador debug: ID={firstPlayer.Value.clientId}, Cor={firstPlayer.Value.color}");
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

    private void StartFirstGameTurn()
    {
        if (!IsServer || playerTurnOrder.Count == 0) return;

        // Randomiza o primeiro jogador
        currentTurnIndex = Random.Range(0, playerTurnOrder.Count);
        currentPlayerTurnId.Value = playerTurnOrder[currentTurnIndex];
        var currentPlayerInfo = PlayerDataManager.Instance.GetPlayerInfo(currentPlayerTurnId.Value);
        currentPlayerTurnColor.Value = currentPlayerInfo.color;

        // Inicializa as variáveis de estado do turno
        consecutiveSixes.Value = 0;
        lastDiceRollResult.Value = 0;
        needsToMovePawn.Value = false;

        Debug.Log($"[LGM] Primeiro turno iniciado para: ClientId={currentPlayerTurnId.Value}, Cor={currentPlayerTurnColor.Value}");
    }

    // Chamado pelo DiceController (no servidor) após o dado ser rolado
    public void ProcessDiceRollResult(int diceResult)
    {
        if (!IsServer) return;

        lastDiceRollResult.Value = diceResult;
        needsToMovePawn.Value = true; // Agora o jogador precisa mover um peão

        if (diceResult == 6)
        {
            consecutiveSixes.Value++;
            Debug.Log($"[LGM] Jogador {currentPlayerTurnId.Value} tirou um 6! (Total de 6s: {consecutiveSixes.Value})");
        }
        // Se não for 6, consecutiveSixes não é incrementado aqui, será resetado se o turno passar.

        // PlayerController agora precisa agir com base em 'lastDiceRollResult.Value'
        // Após a ação do peão, PlayerController DEVE chamar 'PlayerActionCompleted()'.
    }

    // ESTA FUNÇÃO DEVE SER CHAMADA PELO PLAYERCONTROLLER (NO SERVIDOR) APÓS O PEÃO SER MOVIDO
    public void PlayerActionCompleted()
    {
        if (!IsServer) return;

        needsToMovePawn.Value = false; // Ação do peão foi concluída

        if (lastDiceRollResult.Value == 6 && consecutiveSixes.Value < 3)
        {
            // Tirou 6 (e não é o terceiro 6 consecutivo), joga novamente.
            Debug.Log($"[LGM] Jogador {currentPlayerTurnId.Value} ({currentPlayerTurnColor.Value}) tirou 6 e joga novamente.");
            // Prepara para a próxima rolagem do mesmo jogador
            lastDiceRollResult.Value = 0;
            // consecutiveSixes continua incrementado para a próxima rolagem.
        }
        else
        {
            // Se não tirou 6, OU se tirou o terceiro 6 consecutivo, passa o turno.
            if (lastDiceRollResult.Value == 6 && consecutiveSixes.Value >= 3)
            {
                Debug.Log($"[LGM] Jogador {currentPlayerTurnId.Value} tirou o terceiro 6. Turno passará.");
                // Algumas regras de Ludo podem ter penalidades aqui (ex: perder todos os 6s, peão volta).
                // Por enquanto, apenas passa o turno.
            }
            AdvanceToNextPlayerTurn();
        }
    }
    
    private void AdvanceToNextPlayerTurn()
    {
        if (!IsServer) return;

        currentTurnIndex++;
        if (currentTurnIndex >= playerTurnOrder.Count)
        {
            currentTurnIndex = 0;
        }
        currentPlayerTurnId.Value = playerTurnOrder[currentTurnIndex];
        var currentPlayerInfo = PlayerDataManager.Instance.GetPlayerInfo(currentPlayerTurnId.Value);
        currentPlayerTurnColor.Value = currentPlayerInfo.color;

        // Reseta o estado para o novo turno
        consecutiveSixes.Value = 0;
        lastDiceRollResult.Value = 0;
        needsToMovePawn.Value = false;

        Debug.Log($"[LGM] Próximo turno: ClientId={currentPlayerTurnId.Value}, Cor={currentPlayerTurnColor.Value}");
    }

    // Método público para manter compatibilidade com chamadas existentes se houver
    // Mas a lógica principal de "passar o turno" agora está em PlayerActionCompleted -> AdvanceToNextPlayerTurn
    public void SetNextTurn() 
    {
        if (!IsServer) return;
        Debug.LogWarning("[LGM] SetNextTurn() foi chamado diretamente. Isso deve ser gerenciado por PlayerActionCompleted(). Forçando avanço.");
        AdvanceToNextPlayerTurn();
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