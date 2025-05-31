using Unity.Netcode;
using UnityEngine;

public class Pawn : NetworkBehaviour
{
    public enum PawnState
    {
        InBase,
        OnBoard,
        InHomeStretch, // Reta final específica da cor
        Finished
    }

    public NetworkVariable<PawnState> State = new NetworkVariable<PawnState>(PawnState.InBase, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> CurrentPathIndex = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server); // -1 = na base, 0 = casa inicial do caminho, etc.

    private SpriteRenderer spriteRenderer;
    private Color originalColor; // Para feedback de seleção

    public PlayerDataManager.PlayerColor PawnColor { get; private set; } // Definido pelo PlayerController

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>(); // Garantir
        // A cor visual pode ser definida pelo PlayerController através do SkinManager
    }

    public void InitializePawnColor(PlayerDataManager.PlayerColor color)
    {
        PawnColor = color;
    }

    // Chamado pelo PlayerController (no servidor) para mover o peão para fora da base
    public void ServerMoveOutOfBase(Transform[] playerPath)
    {
        if (!IsServer) return;

        if (State.Value == PawnState.InBase)
        {
            State.Value = PawnState.OnBoard;
            CurrentPathIndex.Value = 0; // Casa inicial no caminho do jogador
            UpdatePawnPositionVisualClientRpc(playerPath[CurrentPathIndex.Value].position);
            Debug.Log($"[Pawn {NetworkObjectId}] movido para fora da base para a posição do tile {CurrentPathIndex.Value}");
        }
    }

    // Chamado pelo PlayerController (no servidor) para mover o peão no tabuleiro
    public void ServerMoveSteps(int steps, Transform[] playerPath)
    {
        if (!IsServer) return;
        if (State.Value != PawnState.OnBoard && State.Value != PawnState.InHomeStretch) return;

        // Lógica de movimentação (simplificada - precisa de mais detalhes para home stretch, etc.)
        // Suponha que 'playerPath.Length - 1' seja a última casa antes de entrar no "Finished"
        // e que as últimas X casas sejam o "HomeStretch".
        //int finalPathIndexForBoard = 60; // Exemplo: último índice antes da reta final (0-50 são 51 casas)
        int homeStretchStartIndex = 55; // Exemplo: início da reta final
        int totalTilesToWin = 61; // Exemplo: 51 casas no tabuleiro + 6 na reta final

        if (CurrentPathIndex.Value + steps <= totalTilesToWin) // Verifica se não ultrapassa a casa final
        {
            CurrentPathIndex.Value += steps;

            // Se entrar na reta final
            if (CurrentPathIndex.Value >= homeStretchStartIndex && State.Value == PawnState.OnBoard)
            {
                State.Value = PawnState.InHomeStretch;
            }

            // Se chegou ao fim
            if (CurrentPathIndex.Value == totalTilesToWin)
            {
                State.Value = PawnState.Finished;
                Debug.Log($"[Pawn {NetworkObjectId}] chegou ao FIM!");
                // gameObject.SetActive(false); // Opcional: desativar visualmente
                UpdatePawnPositionVisualClientRpc(playerPath[CurrentPathIndex.Value].position); // Mover para a posição final
            }
            else
            {
                UpdatePawnPositionVisualClientRpc(playerPath[CurrentPathIndex.Value].position);
            }
            Debug.Log($"[Pawn {NetworkObjectId}] movido {steps} casas para o tile {CurrentPathIndex.Value}");
        }
        else
        {
            Debug.Log($"[Pawn {NetworkObjectId}] movimento inválido. {CurrentPathIndex.Value} + {steps} ultrapassa {totalTilesToWin}");
            // O jogador perde a vez de mover este peão ou precisa de um número exato.
            // Para este exemplo, o movimento simplesmente não acontece.
            // O LudoGameManager.PlayerActionCompleted() ainda será chamado, indicando que o "processamento" da jogada terminou.
        }
    }

    // RPC para atualizar a posição visual em todos os clientes
    [ClientRpc]
    private void UpdatePawnPositionVisualClientRpc(Vector3 newPosition)
    {
        transform.position = newPosition;
    }

    // Para feedback visual ao selecionar (exemplo)
    public void SetSelected(bool isSelected)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = isSelected ? Color.yellow : originalColor; // Amarelo para destacar
        }
    }
    // Dentro de Pawn.cs
    void OnDestroy()
    {
        NetworkObject netObj = GetComponent<NetworkObject>(); 
        if (netObj != null && netObj.IsSpawned)
        {
            Debug.LogWarning($"[Pawn ID:{netObj.NetworkObjectId}, Nome:{gameObject.name}] OnDestroy chamado! IsClient: {IsClient}, IsServer: {IsServer}, IsHost: {IsHost}, IsOwner: {IsOwner}. Este peão ERA SPAWNADO.");
            if (IsClient && !IsServer) 
            {
                // ESTE É O LOG IMPORTANTE:
                Debug.LogError($"!!!!!!!!!! [Pawn ID:{netObj.NetworkObjectId}, Nome:{gameObject.name}] DESTRUIÇÃO INVÁLIDA INICIADA NO CLIENTE! StackTrace: \n{System.Environment.StackTrace}");
            }
        }
    }
}