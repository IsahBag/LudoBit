// PlayerController.cs
using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class PlayerController : NetworkBehaviour
{
    [Header("Caminho do Tabuleiro")]
    [SerializeField] private GameObject pathPrefab;
    public Transform[] path { get; private set; }

    [Header("Configurações da Base")]
    [Tooltip("Transforms representando os slots da base para os peões deste jogador.")]
    [SerializeField] private Transform[] myPawnBaseSlots;

    public List<Pawn> myPawns = new List<Pawn>();

    private Pawn selectedPawnForMove = null;
    private bool acaoDeMovimentoAnunciada = false;

    // Static cache for easy lookup of PlayerControllers by their OwnerClientId
    public static Dictionary<ulong, PlayerController> PlayerControllersByOwnerId = new Dictionary<ulong, PlayerController>();

    public override void OnNetworkSpawn()
    {
        if (PlayerControllersByOwnerId.ContainsKey(OwnerClientId))
        {
            // Se já existir uma entrada (improvável, a menos que haja um re-spawn sem despawn adequado),
            // atualize-a ou logue um aviso.
            Debug.LogWarning($"[PlayerController] Chave {OwnerClientId} já existe em PlayerControllersByOwnerId. Substituindo instância.");
            PlayerControllersByOwnerId[OwnerClientId] = this;
        }
        else
        {
            PlayerControllersByOwnerId.Add(OwnerClientId, this);
        }

        // CHAME InstantiatePath() AQUI PARA TODOS OS CLIENTES
        // Cada PlayerController (para cada jogador na partida) instanciará seu próprio conjunto de Transforms de caminho.
        InstantiatePath();

        if (IsOwner)
        {
            // Client specific logic
        }
        // Server specific logic for initializing pawns could also go here if needed
        // e.g. ensuring pawns are correctly parented or references are set up.
    }

    public override void OnNetworkDespawn()
    {
        if (PlayerControllersByOwnerId.ContainsKey(OwnerClientId) && PlayerControllersByOwnerId[OwnerClientId] == this)
        {
            PlayerControllersByOwnerId.Remove(OwnerClientId);
        }
        base.OnNetworkDespawn();
    }

    private void InstantiatePath()
    {
        Debug.Log($"[PlayerController {OwnerClientId} (IsOwner: {IsOwner}, IsServer: {IsServer})] Tentando instanciar caminho. pathPrefab é {(pathPrefab == null ? "NULO" : "Atribuído")}");
        if (pathPrefab == null)
        {
            Debug.LogError($"[PlayerController {OwnerClientId} (IsOwner: {IsOwner}, IsServer: {IsServer})] Path Prefab não está atribuído no Inspector!");
            return;
        }

        // Instantiate the path under this PlayerController so it's uniquely identified
        GameObject pathInstance = Instantiate(pathPrefab, Vector3.zero, Quaternion.identity, this.transform);
        path = new Transform[pathInstance.transform.childCount];
        for (int i = 0; i < path.Length; i++)
        {
            path[i] = pathInstance.transform.GetChild(i);
        }

        if (path.Length > 0)
        {
            Debug.Log($"[PlayerController {OwnerClientId} (IsOwner: {IsOwner}, IsServer: {IsServer})] Caminho instanciado com {path.Length} pontos. Posição do primeiro ponto: {path[0].position}");
        }
        else
        {
            Debug.LogWarning($"[PlayerController {OwnerClientId} (IsOwner: {IsOwner}, IsServer: {IsServer})] Caminho instanciado, mas com 0 pontos (verifique o prefab '{pathPrefab.name}').");
        }
    }

    [ClientRpc]
    public void RegisterSpawnedPawnsClientRpc(ulong[] pawnNetIds, ClientRpcParams clientRpcParams = default)
    {
        if (!IsOwner) return; // Only the owner of this PlayerController should populate its myPawns list.
        Debug.Log($"[PlayerController {OwnerClientId}] Recebido ClientRpc RegisterSpawnedPawnsClientRpc com {pawnNetIds.Length} IDs de peões.");
        myPawns.Clear();
        foreach (ulong pawnId in pawnNetIds)
        {
            if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(pawnId, out NetworkObject pawnNetObj))
            {
                Pawn pawnScript = pawnNetObj.GetComponent<Pawn>();
                if (pawnScript != null)
                {
                    myPawns.Add(pawnScript);
                    // Initialize pawn with its color (controller reference is no longer directly passed)
                    // pawnScript.InitializePawn(GetPlayerColor()); // Pawn now gets PC dynamically
                    Debug.Log($"[PlayerController {OwnerClientId}] Peão {pawnScript.NetworkObjectId} (Nome: {pawnScript.gameObject.name}) registrado. Estado: {pawnScript.State.Value}, GlobalTileID: {pawnScript.CurrentGlobalTileId.Value}");
                }
                else
                {
                    Debug.LogError($"[PlayerController {OwnerClientId}] NetworkObject com ID {pawnId} não possui script Pawn.cs.");
                }
            }
            else
            {
                Debug.LogError($"[PlayerController {OwnerClientId}] Falha ao encontrar NetworkObject do Peão com ID {pawnId}.");
            }
        }
        if (myPawns.Count > 0) // Check for any pawns, not just 4, as count might vary
        {
            Debug.Log($"[PlayerController {OwnerClientId}] {myPawns.Count} peões registrados.");
        }
    }
    void Update()
    {
        if (!IsOwner) return;

        if (LudoGameManager.Instance != null &&
            LudoGameManager.Instance.GetCurrentPlayerTurnId() == OwnerClientId)
        {
            if (LudoGameManager.Instance.needsToMovePawn.Value)
            {
                if (!acaoDeMovimentoAnunciada)
                {
                    int diceResult = LudoGameManager.Instance.lastDiceRollResult.Value;
                    HandleMyTurnActions(diceResult);
                    acaoDeMovimentoAnunciada = true;
                }
                if (Input.GetMouseButtonDown(0))
                {
                    TrySelectPawn();
                }
            }
            else
            {
                acaoDeMovimentoAnunciada = false;
                if (selectedPawnForMove != null)
                {
                    selectedPawnForMove.SetSelected(false);
                    selectedPawnForMove = null;
                }
                // Deselect all pawns if it's our turn but no move is pending
                foreach (Pawn p in myPawns) { if (p != null && p.gameObject.activeSelf) p.SetSelected(false); }
            }
        }
        else
        {
            acaoDeMovimentoAnunciada = false;
            // If it's not our turn, ensure no pawns are visually selected by this client
            if (selectedPawnForMove != null)
            {
                selectedPawnForMove.SetSelected(false);
                selectedPawnForMove = null;
            }
            foreach (Pawn p in myPawns) { if (p != null && p.gameObject.activeSelf) p.SetSelected(false); }
        }
    }

    private void HandleMyTurnActions(int diceResult)
    {
        List<Pawn> movablePawns = GetMovablePawns(diceResult);
        foreach (Pawn p in myPawns)
        {
            if (p != null && p.gameObject.activeSelf) p.SetSelected(false); // Limpa seleções anteriores
        }
        if (selectedPawnForMove != null)
        {
            selectedPawnForMove.SetSelected(false);
            selectedPawnForMove = null;
        }

        if (movablePawns.Count == 0 && myPawns.Any(p => p != null && p.State.Value != Pawn.PawnState.Finished))
        {
            Debug.LogWarning($"[PlayerController {OwnerClientId}] Nenhum peão pode ser movido com o resultado {diceResult}. Passando a vez automaticamente.");
            RequestNoValidMoveServerRpc();
        }
        else if (movablePawns.Count > 0)
        {
            Debug.Log($"[PlayerController {OwnerClientId}] Minha vez de mover! Dado: {diceResult}. Selecione um peão. Peões movíveis: {movablePawns.Count}");
            foreach (Pawn p_movable in movablePawns)
            {
                if (p_movable != null && p_movable.gameObject.activeSelf) p_movable.SetSelected(true);
            }
        }
        else if (movablePawns.Count == 0 && !myPawns.Any(p => p != null && p.State.Value != Pawn.PawnState.Finished))
        {
            // All pawns are finished or list is empty/invalid
            Debug.Log($"[PlayerController {OwnerClientId}] Todos os peões estão finalizados ou nenhum peão disponível. Passando a vez.");
            RequestNoValidMoveServerRpc();
        }
    }

    private void TrySelectPawn()
    {
        Debug.Log($"[PlayerController {OwnerClientId}] TrySelectPawn INICIADO.");
        if (myPawns.Count == 0) { Debug.LogWarning($"[PlayerController {OwnerClientId}] TrySelectPawn: myPawns está vazio."); return; }
        if (path == null) { Debug.LogWarning($"[PlayerController {OwnerClientId}] TrySelectPawn: path é nulo."); return; }
        if (path.Length == 0) { Debug.LogWarning($"[PlayerController {OwnerClientId}] TrySelectPawn: path tem tamanho 0."); return; }
        if (LudoGameManager.Instance == null) { Debug.LogError($"[PlayerController {OwnerClientId}] TrySelectPawn: LudoGameManager.Instance é NULO."); return; }
        if (!LudoGameManager.Instance.needsToMovePawn.Value) { Debug.LogWarning($"[PlayerController {OwnerClientId}] TrySelectPawn: LudoGameManager.Instance.needsToMovePawn.Value é FALSE."); return; }

        Debug.Log($"[PlayerController {OwnerClientId}] TrySelectPawn: Verificações iniciais passaram. NeedsToMovePawn: {LudoGameManager.Instance.needsToMovePawn.Value}");

        Vector2 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mousePosition, Vector2.zero);

        if (hit.collider != null)
        {
            Debug.Log($"[PlayerController {OwnerClientId}] Raycast ATINGIU: {hit.collider.gameObject.name} (Layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)})");

            Pawn clickedPawn = hit.collider.GetComponent<Pawn>();

            if (clickedPawn == null)
            {
                Debug.LogWarning($"[PlayerController {OwnerClientId}] O objeto atingido '{hit.collider.gameObject.name}' não tem o componente Pawn.");
                return;
            }

            Debug.Log($"[PlayerController {OwnerClientId}] Peão clicado via Raycast: {clickedPawn.gameObject.name}, Dono do peão: {clickedPawn.OwnerClientId}, Cor do Peão: {clickedPawn.OwnerPlayerColor.Value}");

            int diceResult = LudoGameManager.Instance.lastDiceRollResult.Value;
            List<Pawn> movablePawns = GetMovablePawns(diceResult);

            bool isInMyPawns = myPawns.Contains(clickedPawn);
            bool isInMovablePawns = movablePawns.Contains(clickedPawn);
            Debug.Log($"[PlayerController {OwnerClientId}] Verificando peão: {clickedPawn.gameObject.name}. Está em myPawns? {isInMyPawns}. Está em movablePawns? {isInMovablePawns}.");

            if (clickedPawn != null && myPawns.Contains(clickedPawn) && movablePawns.Contains(clickedPawn))
            {
                selectedPawnForMove = clickedPawn;
                Debug.Log($"[PlayerController {OwnerClientId}] Peão {selectedPawnForMove.NetworkObjectId} clicado e confirmado para ação. Dado: {diceResult}");

                // Limpa a seleção visual de todos, o SetSelected(true) em HandleMyTurnActions já destacou os movíveis
                // A seleção real acontece aqui, antes do RPC. Se quiser, destaque apenas o 'selectedPawnForMove'
                foreach (Pawn p in myPawns) { if (p != null && p.gameObject.activeSelf && p != selectedPawnForMove) p.SetSelected(false); }
                selectedPawnForMove.SetSelected(true); // Garante que APENAS o clicado fique destacado

                acaoDeMovimentoAnunciada = false; // Reset for next potential action

                if (diceResult == 6 && selectedPawnForMove.State.Value == Pawn.PawnState.InBase)
                {
                    Debug.Log($"[PlayerController {OwnerClientId}] Solicitando mover peão {selectedPawnForMove.NetworkObjectId} da base.");
                    RequestMovePawnFromBaseServerRpc(selectedPawnForMove.NetworkObjectId);
                }
                else if (selectedPawnForMove.State.Value == Pawn.PawnState.OnBoard || selectedPawnForMove.State.Value == Pawn.PawnState.InHomeStretch)
                {
                    Debug.Log($"[PlayerController {OwnerClientId}] Solicitando mover peão {selectedPawnForMove.NetworkObjectId} {diceResult} casas.");
                    RequestMovePawnOnBoardServerRpc(selectedPawnForMove.NetworkObjectId, diceResult);
                }
                else
                {
                    Debug.LogWarning($"[PlayerController {OwnerClientId}] Peão {selectedPawnForMove.NetworkObjectId} está em estado inesperado ({selectedPawnForMove.State.Value}) para mover com dado {diceResult}.");
                }
            }
            else if (isInMyPawns && !isInMovablePawns)
            {
                Debug.LogWarning($"[PlayerController {OwnerClientId}] Peão {clickedPawn.NetworkObjectId} ({clickedPawn.gameObject.name}) é meu, MAS NÃO PODE ser movido com o resultado do dado ({diceResult}).");
            }
            else if (!isInMyPawns)
            {
                Debug.LogWarning($"[PlayerController {OwnerClientId}] Peão clicado {clickedPawn.gameObject.name} NÃO PERTENCE a este PlayerController (myPawns).");
            }
        }
        else
        {
            Debug.LogWarning($"[PlayerController {OwnerClientId}] Raycast não atingiu NADA. Posição do mouse no mundo: {mousePosition}");
        }
    }

    // IsMoveValidOnBoard remains largely the same, ensure your path length logic is correct
    private bool IsMoveValidOnBoard(Pawn pawn, int steps)
    {
        if (pawn == null || (pawn.State.Value != Pawn.PawnState.OnBoard && pawn.State.Value != Pawn.PawnState.InHomeStretch))
            return false;

        if (path == null || path.Length == 0) return false;
        int finalValidPathIndex = path.Length - 1; // This is the true last index of your path array.

        int targetBoardPos = pawn.CurrentPathIndex.Value + steps;
        return targetBoardPos <= finalValidPathIndex;
    }

    public List<Pawn> GetMovablePawns(int diceResult)
    {
        List<Pawn> movable = new List<Pawn>();
        if (myPawns.Count == 0 && IsOwner)
        {
            // Debug.LogWarning($"[PlayerController {OwnerClientId}] GetMovablePawns: myPawns list is empty.");
            return movable;
        }

        foreach (Pawn pawn in myPawns)
        {
            if (pawn == null || !pawn.gameObject.activeSelf || pawn.State.Value == Pawn.PawnState.Finished) continue;

            if (diceResult == 6 && pawn.State.Value == Pawn.PawnState.InBase)
            {
                movable.Add(pawn);
            }
            else if ((pawn.State.Value == Pawn.PawnState.OnBoard || pawn.State.Value == Pawn.PawnState.InHomeStretch) &&
                     IsMoveValidOnBoard(pawn, diceResult))
            {
                movable.Add(pawn);
            }
        }
        return movable;
    }

    [ServerRpc]
    private void RequestNoValidMoveServerRpc(ServerRpcParams rpcParams = default)
    {
        if (LudoGameManager.Instance == null) return;
        if (rpcParams.Receive.SenderClientId != OwnerClientId ||
            LudoGameManager.Instance.GetCurrentPlayerTurnId() != OwnerClientId) // Extra check
        {
            Debug.LogWarning($"[Server PC {this.OwnerClientId}] RequestNoValidMoveServerRpc de client não autorizado: {rpcParams.Receive.SenderClientId}");
            return;
        }
        Debug.Log($"[Server PC {this.OwnerClientId}] ({PlayerDataManager.Instance?.GetPlayerInfo(rpcParams.Receive.SenderClientId).color}) reportou nenhum movimento válido com o dado {LudoGameManager.Instance?.lastDiceRollResult.Value}.");
        LudoGameManager.Instance?.PlayerActionCompleted();
    }

    [ServerRpc]
    private void RequestMovePawnFromBaseServerRpc(ulong pawnNetworkId, ServerRpcParams rpcParams = default)
    {
        if (LudoGameManager.Instance == null) return;
        if (rpcParams.Receive.SenderClientId != this.OwnerClientId ||
            LudoGameManager.Instance.GetCurrentPlayerTurnId() != OwnerClientId) // Extra check
        {
            Debug.LogWarning($"[Server PC {this.OwnerClientId}] RequestMovePawnFromBaseServerRpc de client não autorizado: {rpcParams.Receive.SenderClientId}");
            LudoGameManager.Instance?.PlayerActionCompleted(); // Penalize/force end turn
            return;
        }

        Pawn pawn = GetPawnFromNetworkId(pawnNetworkId);
        if (LudoGameManager.Instance.lastDiceRollResult.Value != 6 || pawn == null || pawn.OwnerClientId != this.OwnerClientId || pawn.State.Value != Pawn.PawnState.InBase)
        {
            Debug.LogError($"[Server PC {this.OwnerClientId}] Tentativa inválida de mover da base. Dado: {LudoGameManager.Instance.lastDiceRollResult.Value}, Peão: {pawnNetworkId}, Estado: {pawn?.State.Value}");
            LudoGameManager.Instance.PlayerActionCompleted(); // Invalid action
            return;
        }

        int initialPathIndex = 0; // First tile of this player's path
        if (this.path == null || initialPathIndex >= this.path.Length || this.path[initialPathIndex] == null)
        {
            Debug.LogError($"[Server PC {this.OwnerClientId}] Caminho inválido ou tile inicial nulo para mover da base. Path Length: {(this.path?.Length ?? -1)}");
            LudoGameManager.Instance.PlayerActionCompleted();
            return;
        }
        TileInfo initialTileInfo = this.path[initialPathIndex].GetComponent<TileInfo>();
        if (initialTileInfo == null)
        {
            Debug.LogError($"[Server PC {this.OwnerClientId}] Tile inicial ({this.path[initialPathIndex].name}) não possui TileInfo.");
            LudoGameManager.Instance.PlayerActionCompleted();
            return;
        }
        int initialGlobalTileId = initialTileInfo.globalTileId;

        // Future: Check for blockade on exit square if applicable to your rules.
        // For now, allow move out. ServerMoveOutOfBase doesn't take the playerPath array anymore.
        pawn.ServerMoveOutOfBase(initialPathIndex, initialGlobalTileId);
        LudoGameManager.Instance.PlayerActionCompleted();
    }

    [ServerRpc]
    private void RequestMovePawnOnBoardServerRpc(ulong pawnNetworkId, int steps, ServerRpcParams rpcParams = default)
    {
        if (LudoGameManager.Instance == null) { LudoGameManager.Instance?.PlayerActionCompleted(); return; } // Segurança para LGM nulo

        // --- Validações Iniciais ---
        if (rpcParams.Receive.SenderClientId != this.OwnerClientId ||
            LudoGameManager.Instance.GetCurrentPlayerTurnId() != OwnerClientId)
        {
            Debug.LogWarning($"[Server PC {this.OwnerClientId}] RequestMovePawnOnBoardServerRpc de cliente não autorizado: {rpcParams.Receive.SenderClientId}");
            LudoGameManager.Instance.PlayerActionCompleted();
            return;
        }

        Pawn movingPawn = GetPawnFromNetworkId(pawnNetworkId);
        if (movingPawn == null || movingPawn.OwnerClientId != this.OwnerClientId ||
            (movingPawn.State.Value != Pawn.PawnState.OnBoard && movingPawn.State.Value != Pawn.PawnState.InHomeStretch) ||
            steps <= 0 || steps > 6 || // Validação básica do dado
            steps != LudoGameManager.Instance.lastDiceRollResult.Value) // Verifica se o número de passos corresponde ao resultado do dado sincronizado
        {
            Debug.LogError($"[Server PC {this.OwnerClientId}] RequestMovePawnOnBoardServerRpc: Validação básica falhou. Peão: {pawnNetworkId}, Estado: {movingPawn?.State.Value}, Passos: {steps}, Dado: {LudoGameManager.Instance.lastDiceRollResult.Value}");
            LudoGameManager.Instance.PlayerActionCompleted();
            return;
        }

        // Verificação da prontidão do caminho
        if (this.path == null || this.path.Length == 0) // 'path' é Transform[]
        {
            Debug.LogError($"[Server PC {this.OwnerClientId}] Caminho não inicializado ou vazio para PlayerController.");
            LudoGameManager.Instance.PlayerActionCompleted();
            return;
        }

        // --- Verificação de Bloqueio Passo a Passo ---
        int currentPathIndexOnServer = movingPawn.CurrentPathIndex.Value;
        int actualFinalPathIndex = currentPathIndexOnServer; // Onde o peão realmente pousará
        int actualGlobalTileIdForLanding = movingPawn.CurrentGlobalTileId.Value; // GID da casa em que o peão está atualmente
        int stepsSuccessfullyTaken = 0;

        for (int i = 1; i <= steps; i++)
        {
            int nextStepPathIndex = currentPathIndexOnServer + i;

            if (nextStepPathIndex >= this.path.Length) // Verifica se este passo sai do caminho definido
            {
                Debug.LogWarning($"[Server PC {this.OwnerClientId}] Tentativa de mover para PathIndex {nextStepPathIndex} que está fora dos limites do caminho (Total: {this.path.Length}). Parando no PathIndex anterior: {actualFinalPathIndex}");
                break; // Para: não pode mover além do que o caminho permite
            }

            Transform nextStepPathTransform = this.path[nextStepPathIndex];
            if (nextStepPathTransform == null)
            {
                Debug.LogError($"[Server PC {this.OwnerClientId}] Transform nulo no caminho no índice {nextStepPathIndex}.");
                break; // Para a simulação se um transform do caminho estiver faltando
            }
            TileInfo nextStepTileInfo = nextStepPathTransform.GetComponent<TileInfo>();
            if (nextStepTileInfo == null)
            {
                Debug.LogError($"[Server PC {this.OwnerClientId}] Casa de destino ({nextStepPathTransform.name} no PathIndex {nextStepPathIndex}) não possui TileInfo.");
                break; 
            }
            int nextStepGlobalTileId = nextStepTileInfo.globalTileId;

            // Verifica se há bloqueio nesta nextStepGlobalTileId
            List<Pawn> pawnsOnNextStepTile = GetAllPawnsOnGlobalTile(nextStepGlobalTileId, movingPawn.NetworkObjectId); // Exclui o próprio peão em movimento da verificação
            Dictionary<ulong, int> opponentPawnCountsOnNextStep = new Dictionary<ulong, int>();
            foreach (Pawn p_on_square in pawnsOnNextStepTile)
            {
                if (p_on_square.OwnerClientId != movingPawn.OwnerClientId) // Peão do oponente
                {
                    if (!opponentPawnCountsOnNextStep.ContainsKey(p_on_square.OwnerClientId))
                        opponentPawnCountsOnNextStep[p_on_square.OwnerClientId] = 0;
                    opponentPawnCountsOnNextStep[p_on_square.OwnerClientId]++;
                }
            }

            bool isBlockedAtThisStep = false;
            foreach (var entry in opponentPawnCountsOnNextStep)
            {
                if (entry.Value >= 2) // 2 ou mais peões do MESMO oponente formam um bloqueio
                {
                    isBlockedAtThisStep = true;
                    break;
                }
            }

            if (isBlockedAtThisStep)
            {
                Debug.Log($"[Server PC {this.OwnerClientId}] Movimento para GlobalTileID {nextStepGlobalTileId} (PathIndex {nextStepPathIndex}) BLOQUEADO. Peão para no GID {actualGlobalTileIdForLanding} (PathIndex {actualFinalPathIndex}).");
                break; // Para no tile anterior a este bloqueado (actualFinalPathIndex)
            }
            else
            {
                // Este passo está livre, atualiza o local de pouso potencial
                actualFinalPathIndex = nextStepPathIndex;
                actualGlobalTileIdForLanding = nextStepGlobalTileId;
                stepsSuccessfullyTaken = i;
            }
        }

        if (stepsSuccessfullyTaken == 0) // Se o peão não pôde dar nem o primeiro passo
        {
            Debug.Log($"[Server PC {this.OwnerClientId}] Peão {movingPawn.NetworkObjectId} foi IMEDIATAMENTE BLOQUEADO no PathIndex {currentPathIndexOnServer} ou não pôde se mover. Nenhuma ação de movimento.");
            LudoGameManager.Instance.PlayerActionCompleted(); // Ação concluída, nenhum movimento ocorreu
            return;
        }

        // --- Lógica de Captura (aplica-se a actualFinalPathIndex) ---
        // Obtém TileInfo para o local de pouso real:
        Transform actualLandingPathTransform = this.path[actualFinalPathIndex];
        TileInfo actualLandingTileInfo = actualLandingPathTransform.GetComponent<TileInfo>();
        
        if (actualLandingTileInfo == null) { // Verificação de segurança adicional
            Debug.LogError($"[Server PC {this.OwnerClientId}] TileInfo para o local de pouso final (PathIndex {actualFinalPathIndex}) é nulo. Abortando captura e movimento.");
            LudoGameManager.Instance.PlayerActionCompleted();
            return;
        }
        bool isTargetSafeSquare = actualLandingTileInfo.isSafeSquare; // Propriedade do TileInfo no caminho

        if (!isTargetSafeSquare)
        {
            // Usa actualGlobalTileIdForLanding que foi atualizado no loop
            List<Pawn> pawnsOnLandingTile = GetAllPawnsOnGlobalTile(actualGlobalTileIdForLanding, movingPawn.NetworkObjectId);
            List<Pawn> pawnsToCapture = new List<Pawn>();
            foreach (Pawn otherPawnOnSquare in pawnsOnLandingTile)
            {
                // Garante que é um peão do oponente e não o próprio peão em movimento
                // (GetAllPawnsOnGlobalTile já exclui movingPawn se seu ID de rede for passado)
                if (otherPawnOnSquare.OwnerClientId != movingPawn.OwnerClientId)
                {
                    pawnsToCapture.Add(otherPawnOnSquare);
                }
            }

            foreach (Pawn capturedPawn in pawnsToCapture)
            {
                Debug.Log($"[Server PC {this.OwnerClientId}] Capturando peão {capturedPawn.NetworkObjectId} (Dono: {capturedPawn.OwnerClientId}) no GlobalTileID {actualGlobalTileIdForLanding}.");
                PlayerController capturedPawnOwnerPC = GetPlayerControllerForOwner(capturedPawn.OwnerClientId);
                if (capturedPawnOwnerPC != null)
                {
                    Vector3 basePos = capturedPawnOwnerPC.GetNextAvailableBaseSlotPositionForPawn(capturedPawn.NetworkObjectId);
                    if (basePos != Vector3.negativeInfinity)
                    {
                        capturedPawn.ServerSendToBase(basePos);
                    }
                    else { Debug.LogError($"[Server PC {this.OwnerClientId}] Falha ao obter posição da base para peão capturado {capturedPawn.NetworkObjectId}."); }
                }
                else { Debug.LogError($"[Server PC {this.OwnerClientId}] Falha ao encontrar PlayerController para dono do peão capturado {capturedPawn.OwnerClientId}."); }
            }
        }

        // Executa o movimento real no Peão
        // Nota: movingPawn.ServerMoveSteps atualiza as NetworkVariables do peão para CurrentPathIndex e CurrentGlobalTileId.
        // O RPC de animação do cliente usará esses novos valores.
        movingPawn.ServerMoveSteps(stepsSuccessfullyTaken, actualFinalPathIndex, actualGlobalTileIdForLanding);
        LudoGameManager.Instance.PlayerActionCompleted();
    }


    private Pawn GetPawnFromNetworkId(ulong networkId)
    {
        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(networkId, out NetworkObject netObj))
        {
            return netObj.GetComponent<Pawn>();
        }
        Debug.LogError($"[PlayerController {this.OwnerClientId}] Peão com Network ID {networkId} não encontrado no SpawnManager.");
        return null;
    }

    // Helper to get all pawns on a global tile, optionally excluding one.
    private List<Pawn> GetAllPawnsOnGlobalTile(int targetGlobalTileId, ulong excludePawnNetId = 0)
    {
        List<Pawn> pawnsFound = new List<Pawn>();
        if (targetGlobalTileId == -1) return pawnsFound; // -1 means base or off-board

        foreach (var netObj in NetworkManager.Singleton.SpawnManager.SpawnedObjects.Values)
        {
            if (excludePawnNetId != 0 && netObj.NetworkObjectId == excludePawnNetId) continue;

            Pawn pawn = netObj.GetComponent<Pawn>();
            if (pawn != null &&
                pawn.State.Value != Pawn.PawnState.InBase &&    // Not in base
                pawn.State.Value != Pawn.PawnState.Finished &&  // Not finished
                pawn.CurrentGlobalTileId.Value == targetGlobalTileId) // Matches target global ID
            {
                pawnsFound.Add(pawn);
            }
        }
        return pawnsFound;
    }

    // Helper: Find PlayerController instance for a specific owner client ID using the static cache
    private PlayerController GetPlayerControllerForOwner(ulong ownerClientId)
    {
        if (PlayerControllersByOwnerId.TryGetValue(ownerClientId, out PlayerController pc))
        {
            return pc;
        }
        Debug.LogWarning($"[Server PC {this.OwnerClientId}] GetPlayerControllerForOwner: PlayerController para ClientID {ownerClientId} não encontrado no cache estático.");
        return null;
    }

    // Modified to be on the PlayerController instance itself.
    public Vector3 GetNextAvailableBaseSlotPositionForPawn(ulong pawnToPlaceId)
    {
        if (myPawnBaseSlots == null || myPawnBaseSlots.Length == 0)
        {
            Debug.LogError($"[PC {OwnerClientId}] GetNextAvailableBaseSlotPosition: myPawnBaseSlots não configurado ou vazio para jogador {OwnerClientId}.");
            return Vector3.negativeInfinity;
        }

        // Get all pawns owned by THIS player controller that are currently in base
        List<Pawn> pawnsInMyBase = new List<Pawn>();
        foreach (var netObj in NetworkManager.Singleton.SpawnManager.SpawnedObjects.Values)
        {
            Pawn p = netObj.GetComponent<Pawn>();
            if (p != null && p.OwnerClientId == this.OwnerClientId && p.State.Value == Pawn.PawnState.InBase)
            {
                // If this is the pawn we are trying to place, and it's already in base,
                // we should return its current position to avoid moving it to another base slot.
                if (p.NetworkObjectId == pawnToPlaceId)
                {
                    // Debug.Log($"[PC {OwnerClientId}] Pawn {pawnToPlaceId} is already in base at {p.transform.position}. Returning its current position.");
                    // return p.transform.position; // This could be problematic if its transform isn't perfectly on a slot.
                    // Better to find the slot it's closest to or just find any free slot.
                    // For now, let's assume we always find a new free slot or the first one if all are "taken".
                }
                pawnsInMyBase.Add(p);
            }
        }

        for (int i = 0; i < myPawnBaseSlots.Length; i++)
        {
            if (myPawnBaseSlots[i] == null)
            {
                Debug.LogWarning($"[PC {OwnerClientId}] Slot de base {i} é nulo em myPawnBaseSlots.");
                continue;
            }
            Vector3 slotPosition = myPawnBaseSlots[i].position;
            bool slotOccupied = false;
            foreach (Pawn p_in_base in pawnsInMyBase)
            {
                // If we are placing a pawn that is ALREADY in base (e.g. a refresh call), don't count it as occupying its own slot for this check.
                if (p_in_base.NetworkObjectId == pawnToPlaceId) continue;

                if (Vector3.Distance(p_in_base.transform.position, slotPosition) < 0.1f)
                {
                    slotOccupied = true;
                    break;
                }
            }
            if (!slotOccupied)
            {
                // Debug.Log($"[PC {OwnerClientId}] Found available base slot {i} at {slotPosition} for player {OwnerClientId}");
                return slotPosition;
            }
        }

        Debug.LogWarning($"[PC {OwnerClientId}] Todos os {myPawnBaseSlots.Length} slots de base para jogador {OwnerClientId} parecem ocupados. Retornando o primeiro slot {myPawnBaseSlots[0].position} como fallback.");
        return myPawnBaseSlots[0].position; // Fallback
    }


    public Transform GetPathPoint(int index)
    {
        if (path == null)
        {
            Debug.LogError($"[PlayerController {OwnerClientId}] Tentativa de GetPathPoint mas 'path' é nulo.");
            return null;
        }
        if (index >= 0 && index < path.Length)
        {
            return path[index];
        }
        Debug.LogWarning($"[PlayerController {OwnerClientId}] Tentativa de GetPathPoint com índice {index} fora dos limites (Caminho com {path.Length} pontos).");
        return null;
    }

    public PlayerDataManager.PlayerColor GetPlayerColor()
    {
        if (PlayerDataManager.Instance == null)
        {
            Debug.LogError($"[PlayerController {OwnerClientId}] PlayerDataManager.Instance é nulo ao tentar GetPlayerColor.");
            return PlayerDataManager.PlayerColor.None;
        }
        PlayerDataManager.PlayerInfo info = PlayerDataManager.Instance.GetPlayerInfo(OwnerClientId);
        // Removed the potentially noisy warning for default struct values if client ID is 0 (host before fully connected)
        return info.color;
    }
    
    // This is a client-side helper for initial visual placement.
    // It assumes myPawns list is populated.
    public Transform GetClientSideVisualBaseSlotForPawn(Pawn pawnToPlace)
    {
        if (!IsOwner) return null; // Only owner should manage its pawns' visual base slots this way.

        if (myPawnBaseSlots == null || myPawnBaseSlots.Length == 0)
        {
            Debug.LogError($"[PlayerController {OwnerClientId}] myPawnBaseSlots not configured for visual placement.");
            return null;
        }

        // Try to find a consistent slot based on the pawn's index in the myPawns list
        // This requires myPawns to be populated by RegisterSpawnedPawnsClientRpc first.
        int pawnIndex = -1;
        for (int i = 0; i < myPawns.Count; i++)
        {
            if (myPawns[i] == pawnToPlace)
            {
                pawnIndex = i;
                break;
            }
        }

        if (pawnIndex != -1 && pawnIndex < myPawnBaseSlots.Length && myPawnBaseSlots[pawnIndex] != null)
        {
            return myPawnBaseSlots[pawnIndex];
        }
        else if (myPawns.Count > 0 && myPawnBaseSlots.Length > 0 && myPawnBaseSlots[0] != null) // Fallback
        {
            Debug.LogWarning($"[PlayerController {OwnerClientId}] Could not find specific base slot for pawn {pawnToPlace.NetworkObjectId}, using first available slot as fallback.");
            // Fallback: try to find any "visually" empty slot or just return the first one.
            // This part could be more sophisticated by checking actual occupancy if needed,
            // but for initial placement, a consistent assignment is often enough.
            return myPawnBaseSlots[0];
        }

        Debug.LogError($"[PlayerController {OwnerClientId}] No suitable base slot found for visual placement of pawn {pawnToPlace.NetworkObjectId}.");
        return null;
    }
}