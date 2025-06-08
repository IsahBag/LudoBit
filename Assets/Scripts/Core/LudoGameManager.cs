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

    public NetworkVariable<bool> isGameOver = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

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
        }
        // Se não for 6, consecutiveSixes não é incrementado aqui, será resetado se o turno passar.

        // PlayerController agora precisa agir com base em 'lastDiceRollResult.Value'
        // Após a ação do peão, PlayerController DEVE chamar 'PlayerActionCompleted()'.
    }

    // ESTA FUNÇÃO DEVE SER CHAMADA PELO PLAYERCONTROLLER (NO SERVIDOR) APÓS O PEÃO SER MOVIDO
    public void PlayerActionCompleted()
    {
        if (!IsServer) return;

        CheckForWinner(currentPlayerTurnId.Value);
        if (isGameOver.Value) return;

        needsToMovePawn.Value = false; // Ação do peão foi concluída

        if (lastDiceRollResult.Value == 6 && consecutiveSixes.Value < 3)
        {
            // Tirou 6 (e não é o terceiro 6 consecutivo), joga novamente.
            // Prepara para a próxima rolagem do mesmo jogador
            lastDiceRollResult.Value = 0;
            // consecutiveSixes continua incrementado para a próxima rolagem.
        }
        else
        {
            // Se não tirou 6, OU se tirou o terceiro 6 consecutivo, passa o turno.
            if (lastDiceRollResult.Value == 6 && consecutiveSixes.Value >= 3)
            {
                // Algumas regras de Ludo podem ter penalidades aqui (ex: perder todos os 6s, peão volta).
                // Por enquanto, apenas passa o turno.
            }
            AdvanceToNextPlayerTurn();
        }
    }

    private void AdvanceToNextPlayerTurn()
    {
        if (!IsServer || isGameOver.Value) return;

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

    private void CheckForWinner(ulong playerId)
    {
        if (!IsServer) return;

        // Se o jogo já acabou, não precisamos verificar de novo.
        if (isGameOver.Value) return;

        int pawnsAtGoal = 0;
        const int winningPathIndex = 60; // Onde os peões precisam chegar
        const int requiredPawns = 4;     // Quantos peões precisam chegar

        // Itera por todos os objetos que o NetworkManager conhece
        foreach (var netObj in NetworkManager.Singleton.SpawnManager.SpawnedObjects.Values)
        {
            // Tenta pegar o componente Pawn do objeto
            Pawn pawn = netObj.GetComponent<Pawn>();

            // Verifica se é um peão, se pertence ao jogador que estamos checando,
            // e se ele está no "céu" (índice final do caminho)
            if (pawn != null && pawn.OwnerClientId == playerId && pawn.CurrentPathIndex.Value == winningPathIndex)
            {
                pawnsAtGoal++;
            }
        }

        // Se o número de peões no céu for 4 (ou mais, por segurança), temos um vencedor!
        if (pawnsAtGoal >= requiredPawns)
        {
            EndGame(playerId);
        }
    }
    private void EndGame(ulong winnerId)
    {
        if (!IsServer) return;

        // 1. "Trava" o estado do jogo
        isGameOver.Value = true;

        // 2. Pega as informações do vencedor para anunciar
        PlayerDataManager.PlayerInfo winnerInfo = PlayerDataManager.Instance.GetPlayerInfo(winnerId);

        // 3. Mostra no console do SERVIDOR quem venceu
        Debug.LogWarning($"!!!!!!!!!! FIM DE JOGO !!!!!!!!!!");
        Debug.LogWarning($"O Vencedor é o Jogador {winnerId} (Cor: {winnerInfo.color})!");
        
        // 4. Envia um comando para TODOS os clientes para que eles também saibam quem venceu
        AnnounceWinnerClientRpc(winnerId, winnerInfo.color);
    }

    [ClientRpc]
    private void AnnounceWinnerClientRpc(ulong winnerId, PlayerDataManager.PlayerColor winnerColor)
    {
        SoundManager.Instance.PlaySomDeVitoria();
        // Este código será executado em CADA MÁQUINA (servidor e clientes).
        // É aqui que você colocaria a lógica para mostrar um pop-up de "Fim de Jogo".
        // Por enquanto, vamos apenas mostrar no console de cada jogador.
        string winnerMessage = $"FIM DE JOGO! O jogador {winnerColor.ToString().ToUpper()} VENCEU!";
        Debug.Log(winnerMessage);
        
        // Futuramente, você pode chamar algo como:
        // UIManager.Instance.ShowGameOverPopup(winnerMessage);
    }
}