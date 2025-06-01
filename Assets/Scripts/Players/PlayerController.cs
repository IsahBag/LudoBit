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

    private string currentSkin = "Standard";
    public List<Pawn> myPawns = new List<Pawn>();

    private Pawn selectedPawnForMove = null;
    private bool acaoDeMovimentoAnunciada = false;

    // Static cache for easy lookup of PlayerControllers by their OwnerClientId
    public static Dictionary<ulong, PlayerController> PlayerControllersByOwnerId = new Dictionary<ulong, PlayerController>();

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        // Register this PlayerController instance in the static dictionary
        // This is crucial for Pawns on clients to find their owner's path
        PlayerControllersByOwnerId[OwnerClientId] = this;

        Debug.Log($"[PlayerController {OwnerClientId}] OnNetworkSpawn. IsOwner: {IsOwner}, IsServer: {IsServer}, IsClient: {IsClient}. Cor: {(PlayerDataManager.Instance != null ? GetPlayerColor().ToString() : "PDM NULO")}, Skin: {currentSkin}");
        InstantiatePath(); // Called by all (owner, other clients, server)

        if (IsOwner)
        {
            // Client specific logic
        }
        // Server specific logic for initializing pawns could also go here if needed
        // e.g. ensuring pawns are correctly parented or references are set up.
    }

    public override void OnNetworkDespawn()
    {
        // Unregister from the static dictionary
        PlayerControllersByOwnerId.Remove(OwnerClientId);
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
                    ApplySkinToPawn(pawnScript);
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

    public void SetSkin(string skin)
    {
        currentSkin = skin;
        if (IsOwner && IsSpawned && myPawns.Count > 0)
        {
            foreach (Pawn pawn in myPawns)
            {
                ApplySkinToPawn(pawn);
            }
        }
    }

    private void ApplySkinToPawn(Pawn pawn)
    {
        if (pawn == null) return;
        SpriteRenderer renderer = pawn.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            // The pawn's own PawnColor should be used, which is set by the spawner.
            // PlayerDataManager.PlayerColor colorForPawn = pawn.PawnColor;
            // If pawn.PawnColor isn't reliably set yet, fallback to this PC's color
            PlayerDataManager.PlayerColor colorForPawn = PlayerDataManager.Instance.GetPlayerInfo(pawn.OwnerClientId).color;


            if (colorForPawn == PlayerDataManager.PlayerColor.None)
            {
                Debug.LogWarning($"[PlayerController {OwnerClientId}] Tentando aplicar skin mas a cor do peão {pawn.NetworkObjectId} (dono {pawn.OwnerClientId}) é 'None'. Skin: {currentSkin}");
                return;
            }
            renderer.sprite = SkinManager.LoadPawnSprite(currentSkin, colorForPawn.ToString());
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
        if (myPawns.Count == 0 || path == null || path.Length == 0 || LudoGameManager.Instance == null || !LudoGameManager.Instance.needsToMovePawn.Value) return;

        Vector2 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mousePosition, Vector2.zero);

        if (hit.collider != null)
        {
            Pawn clickedPawn = hit.collider.GetComponent<Pawn>();
            int diceResult = LudoGameManager.Instance.lastDiceRollResult.Value;
            List<Pawn> movablePawns = GetMovablePawns(diceResult);

            if (clickedPawn != null && myPawns.Contains(clickedPawn) && movablePawns.Contains(clickedPawn))
            {
                selectedPawnForMove = clickedPawn;
                Debug.Log($"[PlayerController {OwnerClientId}] Peão {selectedPawnForMove.NetworkObjectId} clicado e confirmado para ação. Dado: {diceResult}");

                acaoDeMovimentoAnunciada = false; // Reset for next potential action
                foreach (Pawn p in myPawns) { if (p != null && p.gameObject.activeSelf) p.SetSelected(false); }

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
            }
            else if (clickedPawn != null && myPawns.Contains(clickedPawn))
            {
                Debug.LogWarning($"[PlayerController {OwnerClientId}] Peão {clickedPawn.NetworkObjectId} clicado, mas não pode ser movido com o dado atual ({diceResult}).");
                // Optionally provide feedback to the player (e.g., shake pawn, play sound)
            }
        }
    }

    // IsMoveValidOnBoard remains largely the same, ensure your path length logic is correct
    private bool IsMoveValidOnBoard(Pawn pawn, int steps)
    {
        if (pawn == null || (pawn.State.Value != Pawn.PawnState.OnBoard && pawn.State.Value != Pawn.PawnState.InHomeStretch))
            return false;

        // Example: path has 61 elements (indices 0-60).
        // 0-50 common, 51-55 home stretch (total 5 spots), 60 is the FINISH_SPOT_INDEX.
        // So lastPathTileIndexBeforeFinish for logic might be 60.
        // The Pawn's ServerMoveSteps will use its own constants for state changes.
        // This check is purely about not falling off the path array.
        const int lastPathArrayIndex = 60; // ADJUST TO YOUR PATH LENGTH - 1
        // Or better:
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
        if (LudoGameManager.Instance == null) return;
        if (rpcParams.Receive.SenderClientId != this.OwnerClientId ||
           LudoGameManager.Instance.GetCurrentPlayerTurnId() != OwnerClientId) // Extra check
        {
            Debug.LogWarning($"[Server PC {this.OwnerClientId}] RequestMovePawnOnBoardServerRpc de client não autorizado: {rpcParams.Receive.SenderClientId}");
            LudoGameManager.Instance?.PlayerActionCompleted(); // Penalize/force end turn
            return;
        }

        Pawn movingPawn = GetPawnFromNetworkId(pawnNetworkId);
        if (movingPawn == null || movingPawn.OwnerClientId != this.OwnerClientId ||
            (movingPawn.State.Value != Pawn.PawnState.OnBoard && movingPawn.State.Value != Pawn.PawnState.InHomeStretch) ||
            steps <= 0 || steps > 6 || // Basic dice roll validation
            steps != LudoGameManager.Instance.lastDiceRollResult.Value)
        {
            Debug.LogError($"[Server PC {this.OwnerClientId}] RequestMovePawnOnBoardServerRpc: Validação falhou. Peão: {pawnNetworkId}, Estado: {movingPawn?.State.Value}, Steps: {steps}, Dado Sincronizado: {LudoGameManager.Instance.lastDiceRollResult.Value}");
            LudoGameManager.Instance.PlayerActionCompleted(); // Invalid action
            return;
        }

        int targetPathIndex = movingPawn.CurrentPathIndex.Value + steps;

        // Path validation (ensure targetPathIndex is within the bounds of this player's specific path array)
        // This uses path.Length from THIS PlayerController, which is correct.
        if (this.path == null || targetPathIndex < 0 || targetPathIndex >= this.path.Length || this.path[targetPathIndex] == null)
        {
            Debug.LogError($"[Server PC {this.OwnerClientId}] Caminho inválido ou targetPathIndex ({targetPathIndex}) fora dos limites ({this.path?.Length ?? -1}) para mover no tabuleiro.");
            // This implies rules like "must roll exact number to finish" might have failed on client or path is too short.
            LudoGameManager.Instance.PlayerActionCompleted(); // Movement is invalid as it falls off the path
            return;
        }
        Transform targetSquareTransform = this.path[targetPathIndex]; // Transform of the tile on this player's path
        TileInfo targetTileInfo = targetSquareTransform.GetComponent<TileInfo>();

        if (targetTileInfo == null)
        {
            Debug.LogError($"[Server PC {this.OwnerClientId}] Tile de destino ({targetSquareTransform.name} at PathIndex {targetPathIndex}) não possui TileInfo. Abortando movimento.");
            LudoGameManager.Instance.PlayerActionCompleted();
            return;
        }
        int targetGlobalTileId = targetTileInfo.globalTileId;
        bool isTargetSafeSquare = targetTileInfo.isSafeSquare;

        // --- BLOCKADE LOGIC (using GlobalTileId) ---
        List<Pawn> pawnsOnTargetGlobalTile = GetAllPawnsOnGlobalTile(targetGlobalTileId, movingPawn.NetworkObjectId); // Exclude self from initial check
        Dictionary<ulong, int> opponentPawnCountsOnTarget = new Dictionary<ulong, int>();
        foreach (Pawn p_on_square in pawnsOnTargetGlobalTile)
        {
            if (p_on_square.OwnerClientId != movingPawn.OwnerClientId) // Opponent pawn
            {
                if (!opponentPawnCountsOnTarget.ContainsKey(p_on_square.OwnerClientId))
                    opponentPawnCountsOnTarget[p_on_square.OwnerClientId] = 0;
                opponentPawnCountsOnTarget[p_on_square.OwnerClientId]++;
            }
        }
        foreach (var entry in opponentPawnCountsOnTarget)
        {
            if (entry.Value >= 2) // 2 or more pawns of the SAME opponent form a blockade
            {
                Debug.Log($"[Server PC {this.OwnerClientId}] Movimento para GlobalTileID {targetGlobalTileId} BLOQUEADO por {entry.Value} peões do oponente {entry.Key}.");
                LudoGameManager.Instance.PlayerActionCompleted(); // Action completed (move failed due to blockade)
                return;
            }
        }

        // --- CAPTURE LOGIC (using GlobalTileId) ---
        if (!isTargetSafeSquare)
        {
            // Re-fetch pawns on target tile, this time it's okay if movingPawn is "on it" conceptually before others are removed.
            // The key is that pawnsOnTargetGlobalTile here is for *other* pawns.
            // IfGetAllPawnsOnGlobalTile was already called, pawnsToCapture will be from that list.
            List<Pawn> pawnsToCapture = new List<Pawn>();
            foreach (Pawn otherPawnOnSquare in pawnsOnTargetGlobalTile) // Using the list from blockade check
            {
                // Ensure it's an opponent and not the moving pawn itself (though GetAllPawnsOnGlobalTile should handle exclusion if NetworkID is passed)
                if (otherPawnOnSquare.OwnerClientId != movingPawn.OwnerClientId && otherPawnOnSquare.NetworkObjectId != movingPawn.NetworkObjectId)
                {
                    // No blockade by this opponent (checked above), so it's a single pawn eligible for capture.
                    pawnsToCapture.Add(otherPawnOnSquare);
                }
            }

            foreach (Pawn capturedPawn in pawnsToCapture)
            {
                Debug.Log($"[Server PC {this.OwnerClientId}] Capturando peão {capturedPawn.NetworkObjectId} (Dono: {capturedPawn.OwnerClientId}, Cor: {capturedPawn.PawnColor}) no GlobalTileID {targetGlobalTileId}.");
                PlayerController capturedPawnOwnerPC = GetPlayerControllerForOwner(capturedPawn.OwnerClientId);
                if (capturedPawnOwnerPC == null)
                {
                    Debug.LogError($"[Server PC {this.OwnerClientId}] Falha ao encontrar PlayerController para o dono do peão capturado ({capturedPawn.OwnerClientId}). Captura abortada para peão {capturedPawn.NetworkObjectId}.");
                    continue;
                }
                Vector3 basePos = capturedPawnOwnerPC.GetNextAvailableBaseSlotPositionForPawn(capturedPawn.NetworkObjectId); // Pass pawnId to allow finding its current spot if already in base
                if (basePos == Vector3.negativeInfinity)
                {
                    Debug.LogError($"[Server PC {this.OwnerClientId}] Falha ao obter posição da base para peão {capturedPawn.NetworkObjectId} do jogador {capturedPawn.OwnerClientId}. Captura abortada para este peão.");
                    continue;
                }
                capturedPawn.ServerSendToBase(basePos);
            }
        }

        // If no issues, proceed with the move. ServerMoveSteps doesn't need playerPath array.
        movingPawn.ServerMoveSteps(steps, targetPathIndex, targetGlobalTileId);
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
}