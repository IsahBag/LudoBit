using Unity.Netcode;
using UnityEngine;
using System.Collections; // Required for Coroutines
using System.Collections.Generic; // Required for Dictionary (for PlayerController cache)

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
    public NetworkVariable<int> CurrentPathIndex = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> CurrentGlobalTileId = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    // For client-side animation
    public float moveSpeed = 8f; // Tiles per second for animation
    private Coroutine _animationCoroutine;
    private PlayerController _cachedOwnerPlayerController;

    public NetworkVariable<PlayerDataManager.PlayerColor> OwnerPlayerColor =
        new NetworkVariable<PlayerDataManager.PlayerColor>(
            PlayerDataManager.PlayerColor.None, // Valor inicial padrão
            NetworkVariableReadPermission.Everyone, // Todos podem ler
            NetworkVariableWritePermission.Server // Apenas o servidor pode escrever
        );

    // Referência para o script que aplicará a skin
    private PawnSkinApplier _skinApplier;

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
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

        // === ADIÇÕES PARA SKIN ===
        _skinApplier = GetComponent<PawnSkinApplier>();
        if (_skinApplier == null)
        {
            Debug.LogError($"[Pawn.cs] ({gameObject.name}, ID: {NetworkObjectId}) _skinApplier (PawnSkinApplier component) NÃO FOI ENCONTRADO no OnNetworkSpawn! Verifique se o script PawnSkinApplier.cs está anexado ao prefab do peão e no mesmo GameObject que este script Pawn.cs.");
        }
        else
        {
            Debug.Log($"[Pawn.cs] ({gameObject.name}, ID: {NetworkObjectId}) _skinApplier encontrado. IsClient: {IsClient}, IsServer: {IsServer}");
        }

        // Subscreve ao evento de mudança da cor do peão (NetworkVariable)
        OwnerPlayerColor.OnValueChanged += OnPawnColorChanged_ClientSideSkinUpdate;

        // Se este script estiver rodando em um cliente E a cor do peão já estiver definida
        // (ex: o peão foi spawnado e a NetworkVariable OwnerPlayerColor já tem seu valor inicial sincronizado),
        // tenta aplicar a skin imediatamente.
        if (IsClient) 
        {
            if (OwnerPlayerColor.Value != PlayerDataManager.PlayerColor.None)
            {
                Debug.Log($"[Pawn.cs] ({gameObject.name}, ID: {NetworkObjectId}) Cor ({OwnerPlayerColor.Value}) já definida no OnNetworkSpawn do cliente. Notificando SkinApplier.");
                NotifySkinApplierIfReady();
            }
            else
            {
                Debug.Log($"[Pawn.cs] ({gameObject.name}, ID: {NetworkObjectId}) Cor do peão ainda é 'None' no OnNetworkSpawn do cliente. Aguardando OnValueChanged.");
            }
        }
        // === FIM DAS ADIÇÕES PARA SKIN ===

        // SUA LÓGICA EXISTENTE DE OnNetworkSpawn (Servidor)
        if (IsServer)
        {
            CurrentGlobalTileId.OnValueChanged += ServerHandleGlobalTileIdChange;
            // ... (resto da sua lógica de servidor que já estava aqui) ...
            Debug.Log($"[Pawn {NetworkObjectId} SERVER] Subscrito ao OnValueChanged de CurrentGlobalTileId. GID Atual: {CurrentGlobalTileId.Value}, Estado: {State.Value}");
            if (CurrentGlobalTileId.Value != -1 && (State.Value == PawnState.OnBoard || State.Value == PawnState.InHomeStretch))
            {
                // ... (sua lógica de registro de tile no servidor)
            }
        }

        // SUA LÓGICA EXISTENTE DE OnNetworkSpawn (Cliente - Visuals)
        if (IsClient)
        {
            State.OnValueChanged += OnStateChanged_Client;
            CurrentPathIndex.OnValueChanged += OnPathIndexChanged_Client;
            StartCoroutine(DelayedInitialVisualUpdate());
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            CurrentGlobalTileId.OnValueChanged -= ServerHandleGlobalTileIdChange;
            if (TileManager.Instance != null && CurrentGlobalTileId.Value != -1)
            {
                TileInfo lastKnownTile = TileManager.Instance.GetTileInfo(CurrentGlobalTileId.Value);
                lastKnownTile?.RemovePawnFromList(this);
            }
        }

        if (IsClient)
        {
            State.OnValueChanged -= OnStateChanged_Client;
            CurrentPathIndex.OnValueChanged -= OnPathIndexChanged_Client;
        }
        if (_animationCoroutine != null)
        {
            StopCoroutine(_animationCoroutine);
            _animationCoroutine = null;
        }

        // === ADIÇÃO PARA SKIN ===
        if (OwnerPlayerColor != null) // Boa prática checar se não é nulo
        {
            OwnerPlayerColor.OnValueChanged -= OnPawnColorChanged_ClientSideSkinUpdate;
        }
        base.OnNetworkDespawn();
    }

    public void InitializePawn(PlayerDataManager.PlayerColor color)
    {
        // Esta propriedade local 'PawnColor' pode se tornar redundante.
        // A cor principal agora será lida de OwnerPlayerColor.Value.
        // Se você ainda precisar de PawnColor por algum motivo interno que não seja sincronização,
        // você pode mantê-la e defini-la no OnValueChanged de OwnerPlayerColor.
        // PawnColor = color; // Se ainda precisar dela localmente por algum motivo não sincronizado.

        if (IsServer)
        {
            OwnerPlayerColor.Value = color; // Define a NetworkVariable que será sincronizada
            Debug.Log($"[Pawn.cs SERVER] ({gameObject.name}, ID: {NetworkObjectId}) InitializePawn - OwnerPlayerColor definida para: {color}");
        }
    }

    private void OnPawnColorChanged_ClientSideSkinUpdate(PlayerDataManager.PlayerColor previousValue, PlayerDataManager.PlayerColor newValue)
    {
        Debug.Log($"[Pawn.cs CLIENT] ({gameObject.name}, ID: {NetworkObjectId}) OnPawnColorChanged_ClientSideSkinUpdate EXECUTADO. Cor Anterior: {previousValue}, Nova Cor: {newValue}.");

        // A aplicação da skin é um efeito visual do cliente
        if (IsClient) // Redundante se o evento só é inscrito no cliente, mas seguro
        {
            NotifySkinApplierIfReady();
        }
    }

    private void NotifySkinApplierIfReady()
    {
        if (this == null || gameObject == null) return; // Objeto pode ter sido destruído

        // Atualiza o nome do GameObject para facilitar o debug na hierarquia
        if (OwnerPlayerColor.Value != PlayerDataManager.PlayerColor.None) {
            gameObject.name = $"Pawn_{OwnerPlayerColor.Value}_{NetworkObjectId}"; // Adiciona ID para unicidade
        }

        // Log para verificar o estado antes de chamar o applier
        Debug.Log($"[Pawn.cs] ({gameObject.name}) Em NotifySkinApplierIfReady. _skinApplier é nulo? {(_skinApplier == null)}. Cor do Peão: {OwnerPlayerColor.Value}. IsClient: {IsClient}");

        if (_skinApplier != null && OwnerPlayerColor.Value != PlayerDataManager.PlayerColor.None)
        {
            Debug.Log($"[Pawn.cs] ({gameObject.name}) >>> NOTIFICANDO _skinApplier.AttemptApplySkin(). Cor: {OwnerPlayerColor.Value}.");
            _skinApplier.AttemptApplySkin();
        }
        else
        {
            if (_skinApplier == null)
            {
                Debug.LogWarning($"[Pawn.cs] ({gameObject.name}) _skinApplier é NULO em NotifySkinApplierIfReady. Skin não será aplicada pelo Pawn.cs.");
            }
            // Não é necessariamente um aviso se a cor for None, pois OnValueChanged pode ser chamado com None inicialmente.
        }
    }

    private void ServerHandleGlobalTileIdChange(int previousGlobalId, int newGlobalId)
    {
        // Este método é chamado no servidor quando CurrentGlobalTileId.Value muda.
        if (!IsServer) return; // Segurança extra
        Debug.Log($"[Pawn {NetworkObjectId} SERVER] ServerHandleGlobalTileIdChange disparado. GID Anterior: {previousGlobalId}, GID Novo: {newGlobalId}, Estado Atual: {State.Value}");

        if (TileManager.Instance == null)
        {
            Debug.LogWarning($"[Pawn {NetworkObjectId}] TileManager.Instance é nulo. Não é possível atualizar as listas TileInfo.");
            return;
        }

        // Remove o peão da lista do tile antigo
        if (previousGlobalId != -1)
        {
            TileInfo oldTile = TileManager.Instance.GetTileInfo(previousGlobalId);
            if (oldTile != null)
            {
                Debug.Log($"[Pawn {NetworkObjectId} SERVER] Removendo do TileInfo '{oldTile.gameObject.name}' (GID: {previousGlobalId}).");
                oldTile.RemovePawnFromList(this);
            }
            else
            {
                Debug.LogWarning($"[Pawn {NetworkObjectId}] Não encontrou TileInfo para GID antigo: {previousGlobalId}");
            }
        }

        // Adiciona o peão à lista do novo tile, se aplicável (não está na base ou finalizado fora do tabuleiro)
        if (newGlobalId != -1 && (State.Value == PawnState.OnBoard || State.Value == PawnState.InHomeStretch))
        {
            TileInfo newTile = TileManager.Instance.GetTileInfo(newGlobalId);
            if (newTile != null)
            {
                Debug.Log($"[Pawn {NetworkObjectId} SERVER] Adicionando ao TileInfo '{newTile.gameObject.name}' (GID: {newGlobalId}). Estado: {State.Value}");
                newTile.AddPawnToList(this);
            }
            else
            {
                Debug.LogWarning($"[Pawn {NetworkObjectId}] Não encontrou TileInfo para GID novo: {newGlobalId}");
            }
        }
    }

    private IEnumerator DelayedInitialVisualUpdate()
    {
        // Wait a frame or two to give PlayerControllers a chance to spawn and initialize their paths
        yield return null; // Wait a frame for network variables to sync
        yield return null; // Wait another for PlayerController references to potentially establish
        if (IsClient) // Visual updates are client-side
    {
        if (State.Value == PawnState.InBase)
        {
            PlayerController pc = GetOwnerPlayerController();
            if (pc != null)
            {
                // This new method in PlayerController will find an appropriate base slot transform
                // This is for *initial* visual placement.
                Transform baseSlotTransform = pc.GetClientSideVisualBaseSlotForPawn(this);
                if (baseSlotTransform != null)
                {
                    transform.position = baseSlotTransform.position;
                    Debug.Log($"[Pawn {NetworkObjectId} Client] Initial visual placement in base slot: {transform.position}");
                }
                else
                {
                    Debug.LogWarning($"[Pawn {NetworkObjectId} Client] Could not get a visual base slot for initial placement.");
                }
            }
            else
            {
                Debug.LogWarning($"[Pawn {NetworkObjectId} Client] PlayerController not found for initial base placement. Retrying...");
                StartCoroutine(DelayedInitialVisualUpdate()); // Retry if PC not ready
                yield break;
            }
        }
        else
        {
            // If not in base, update based on path index as before
            UpdateVisualPositionBasedOnNetworkState();
        }
    }
    }


    private void OnStateChanged_Client(PawnState previousValue, PawnState newValue)
    {
        // If an animation is not running, update position.
        // Also handle 'Finished' state visually.
        if (_animationCoroutine == null)
        {
            UpdateVisualPositionBasedOnNetworkState();
        }
        if (newValue == PawnState.Finished)
        {
            // Optionally hide or change appearance
            // gameObject.SetActive(false); // This might be too abrupt if an animation was leading here
        }
    }

    private void OnPathIndexChanged_Client(int previousValue, int newValue)
    {
        // If an animation is not running, update position.
        if (_animationCoroutine == null)
        {
            UpdateVisualPositionBasedOnNetworkState();
        }
    }

    /// <summary>
    /// Updates the pawn's visual position directly based on its CurrentPathIndex and State.
    /// Call this when no animation is running or for initial setup.
    /// </summary>
    private void UpdateVisualPositionBasedOnNetworkState()
    {
        if (!IsClient) return;

        PlayerController pc = GetOwnerPlayerController();
        if (pc == null || pc.path == null || pc.path.Length == 0)
        {
            // Path not ready, or pawn is in base and doesn't use path index yet
            // If InBase, its position is handled by TeleportPawnVisualClientRpc with basePosition
            // If it's supposed to be on board but PC/path is missing, log error.
            if (State.Value != PawnState.InBase && State.Value != PawnState.Finished)
            {
                Debug.LogWarning($"[Pawn {NetworkObjectId}] Client: Trying to update visual based on network state, but PC or path is missing for Owner {OwnerClientId}. State: {State.Value}, PathIndex: {CurrentPathIndex.Value}");
            }
            return;
        }

        if (State.Value == PawnState.OnBoard || State.Value == PawnState.InHomeStretch)
        {
            if (CurrentPathIndex.Value >= 0 && CurrentPathIndex.Value < pc.path.Length)
            {
                transform.position = pc.path[CurrentPathIndex.Value].position;
                Debug.Log($"[Pawn {NetworkObjectId} Client] Snap updated position to PathIndex: {CurrentPathIndex.Value}, Pos: {transform.position}");
            }
            else if (CurrentPathIndex.Value != -1) // -1 is base, ignore
            {
                Debug.LogWarning($"[Pawn {NetworkObjectId} Client] Invalid CurrentPathIndex {CurrentPathIndex.Value} for visual update. Path Length: {pc.path.Length}");
            }
        }
        // If Finished, it might be hidden or placed on a special 'finished' spot.
        // If InBase, its position should have been set by a Teleport RPC to a specific base slot.
    }


    // Server authoritative method, sends pawn to its base slot
    public void ServerSendToBase(Vector3 basePosition)
    {
        if (!IsServer) return;

        // A mudança de CurrentGlobalTileId.Value para -1 acionará ServerHandleGlobalTileIdChange,
        // que removerá o peão do seu tile anterior.
        State.Value = PawnState.InBase;
        CurrentPathIndex.Value = -1;
        CurrentGlobalTileId.Value = -1; // Esta atribuição dispara o OnValueChanged [cite: 187]

        Debug.Log($"[Pawn {NetworkObjectId} - Server] Peão enviado para a base. Novo estado: {State.Value}, PathIndex: {CurrentPathIndex.Value}, GlobalTileID: {CurrentGlobalTileId.Value}.");
        TeleportPawnVisualClientRpc(basePosition, PawnState.InBase);
    }

    // Server authoritative method, moves pawn out of base
    public void ServerMoveOutOfBase(int initialPathIndex, int initialGlobalTileId)
    {
        if (!IsServer) return;
        if (State.Value == PawnState.InBase)
        {
            State.Value = PawnState.OnBoard;
            CurrentPathIndex.Value = initialPathIndex;
            // A mudança de CurrentGlobalTileId.Value (de -1 para initialGlobalTileId) acionará ServerHandleGlobalTileIdChange,
            // que adicionará o peão ao novo tile.
            CurrentGlobalTileId.Value = initialGlobalTileId; // Esta atribuição dispara o OnValueChanged [cite: 191]

            AnimateMoveOnPathClientRpc(-1, initialPathIndex, true, PawnState.OnBoard);
            Debug.Log($"[Pawn {NetworkObjectId} - Server] Movido da base para path index {CurrentPathIndex.Value}, GlobalTileID: {CurrentGlobalTileId.Value}.");
        }
    }

    // Server authoritative method, moves pawn N steps
    public void ServerMoveSteps(int steps, int newPathIndex, int newGlobalTileId)
    {
        if (!IsServer) return;
        if (State.Value != PawnState.OnBoard && State.Value != PawnState.InHomeStretch) return;

        int previousPathIndexOnServer = CurrentPathIndex.Value;
        //PawnState previousStateOnServer = State.Value; // Pode ser útil para lógica mais complexa

        CurrentPathIndex.Value = newPathIndex;
        // A mudança de CurrentGlobalTileId.Value acionará ServerHandleGlobalTileIdChange,
        // que removerá do tile antigo e adicionará ao novo.
        CurrentGlobalTileId.Value = newGlobalTileId; // Esta atribuição dispara o OnValueChanged [cite: 196]

        // Lógica para atualizar State para InHomeStretch ou Finished [cite: 201, 202]
        // (Ajuste os valores de homeStretchStartIndex e finishedPathIndex conforme seu path)
        int homeStretchStartIndex = 51; // Exemplo, ajuste ao seu path [cite: 199]
        int finishedPathIndex = 56;   // Exemplo, ajuste ao seu path [cite: 200]

        if (CurrentPathIndex.Value >= homeStretchStartIndex && CurrentPathIndex.Value < finishedPathIndex && State.Value == PawnState.OnBoard)
        {
            State.Value = PawnState.InHomeStretch;
        }
        if (CurrentPathIndex.Value == finishedPathIndex)
        {
            State.Value = PawnState.Finished;
            Debug.Log($"[Pawn {NetworkObjectId} - Server] CHEGOU AO FIM! PathIndex: {CurrentPathIndex.Value}");
            // Se finalizado, CurrentGlobalTileId.Value pode se tornar -1 ou um ID especial.
            // Se se tornar -1, ServerHandleGlobalTileIdChange o removerá do último tile.
            // Se você quiser que ele seja removido do tile final mesmo que GID não mude para -1:
            // if (TileManager.Instance != null && newGlobalId != -1)
            // {
            //      TileInfo finalTile = TileManager.Instance.GetTileInfo(newGlobalId);
            //      finalTile?.RemovePawnFromList(this);
            // }
        }
        AnimateMoveOnPathClientRpc(previousPathIndexOnServer, CurrentPathIndex.Value, false, State.Value);
        Debug.Log($"[Pawn {NetworkObjectId} - Server] Movido {steps} casas de {previousPathIndexOnServer} para path index {CurrentPathIndex.Value}, GlobalTileID: {CurrentGlobalTileId.Value}, Estado: {State.Value}");
    }

    [ClientRpc]
    private void TeleportPawnVisualClientRpc(Vector3 newPosition, PawnState serverState)
    {
        Debug.Log($"[Pawn {NetworkObjectId} (Cliente {NetworkManager.Singleton?.LocalClientId})] TeleportPawnVisualClientRpc. IsOwner: {IsOwner}, Nova Posição: {newPosition}, Estado Servidor: {serverState}");
        if (_animationCoroutine != null)
        {
            StopCoroutine(_animationCoroutine);
            _animationCoroutine = null;
        }
        transform.position = newPosition;

        if (serverState == PawnState.Finished)
        {
            gameObject.SetActive(false); // Or some other visual indication
            Debug.Log($"[Pawn {NetworkObjectId} Client] Teleported and set to Finished. Deactivating GameObject.");
        }
        else if (gameObject.activeSelf == false && serverState != PawnState.Finished)
        {
            gameObject.SetActive(true); // Re-activate if it was finished before
        }
    }

    [ClientRpc]
    private void AnimateMoveOnPathClientRpc(int serverPreviousPathIndex, int serverTargetPathIndex, bool isComingFromBase, PawnState serverFinalState)
    {
        Debug.Log($"[Pawn {NetworkObjectId} (Cliente {NetworkManager.Singleton?.LocalClientId})] AnimateMoveOnPathClientRpc. From: {serverPreviousPathIndex} To: {serverTargetPathIndex}, FromBase: {isComingFromBase}, FinalState: {serverFinalState}");
        if (_animationCoroutine != null)
        {
            StopCoroutine(_animationCoroutine);
        }

        PlayerController pc = GetOwnerPlayerController();
        if (pc == null || pc.path == null || pc.path.Length == 0)
        {
            Debug.LogError($"[Pawn {NetworkObjectId} Client] Cannot animate: PlayerController (for OwnerID {OwnerClientId}) or its path not found/ready. Teleporting to target if possible.");
            // Attempt to teleport to the final position as a fallback
            if (pc != null && pc.path != null && serverTargetPathIndex >= 0 && serverTargetPathIndex < pc.path.Length)
            {
                transform.position = pc.path[serverTargetPathIndex].position;
            }
            else if (serverTargetPathIndex == -1 && serverFinalState == PawnState.InBase)
            {
                // This RPC isn't meant for sending to base, TeleportPawnVisualClientRpc is.
                // However, if somehow invoked for a base scenario without a valid base position, log it.
                Debug.LogError($"[Pawn {NetworkObjectId} Client] Animation RPC fallback: Path index -1 (base) but no explicit base position. State: {serverFinalState}");
            }

            HandleFinishedStateVisuals(serverFinalState);
            return;
        }

        // Ensure pawn is active if it's not finished
        if (serverFinalState != PawnState.Finished && !gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        _animationCoroutine = StartCoroutine(AnimateMovementCoroutine(pc.path, serverPreviousPathIndex, serverTargetPathIndex, isComingFromBase, serverFinalState));
    }

    private void HandleFinishedStateVisuals(PawnState state)
    {
        if (state == PawnState.Finished)
        {
            Debug.Log($"[Pawn {NetworkObjectId} Client] Pawn has finished. Deactivating GameObject.");
            gameObject.SetActive(false);
        }
    }

    IEnumerator AnimateMovementCoroutine(Transform[] activePath, int startIdx, int endIdx, bool fromBase, PawnState finalServerState)
    {
        // If coming from base, the pawn is visually at a base slot.
        // The 'startIdx' from server is -1. 'endIdx' is its first spot on board.
        // The animation starts from current transform.position to activePath[endIdx].position
        if (fromBase)
        {
            if (endIdx < 0 || endIdx >= activePath.Length)
            {
                Debug.LogError($"[Pawn {NetworkObjectId} Client Anim] Invalid target index {endIdx} for 'fromBase' animation. Path length: {activePath.Length}. Teleporting.");
                if (endIdx >= 0 && endIdx < activePath.Length) transform.position = activePath[endIdx].position;
                else Debug.LogError($"[Pawn {NetworkObjectId} Client Anim] Cannot teleport, target index {endIdx} still invalid.");
                HandleFinishedStateVisuals(finalServerState);
                _animationCoroutine = null;
                yield break;
            }

            Vector3 animStartPosition = transform.position; // Current position (should be a base slot)
            Vector3 animTargetPosition = activePath[endIdx].position;

            // Debug.Log($"[Pawn {NetworkObjectId} Client Anim] FromBase: StartPos {animStartPosition}, TargetPos {animTargetPosition} (PathIndex {endIdx})");

            float journeyLength = Vector3.Distance(animStartPosition, animTargetPosition);
            if (journeyLength > 0.01f) // Only animate if there's a distance to cover
            {
                float startTime = Time.time;
                float distanceCovered;
                do
                {
                    distanceCovered = (Time.time - startTime) * moveSpeed;
                    float fractionOfJourney = Mathf.Clamp01(distanceCovered / journeyLength);
                    transform.position = Vector3.Lerp(animStartPosition, animTargetPosition, fractionOfJourney);
                    yield return null;
                } while (distanceCovered < journeyLength);
            }
            transform.position = animTargetPosition; // Ensure exact position
        }
        else // Moving along the path, from startIdx to endIdx
        {
            if (startIdx < 0 || startIdx >= activePath.Length)
            {
                Debug.LogError($"[Pawn {NetworkObjectId} Client Anim] Invalid start index {startIdx} for path animation. Path length: {activePath.Length}. Teleporting to target index {endIdx}.");
                if (endIdx >= 0 && endIdx < activePath.Length) transform.position = activePath[endIdx].position;
                else Debug.LogError($"[Pawn {NetworkObjectId} Client Anim] Cannot teleport, target index {endIdx} also invalid.");
                HandleFinishedStateVisuals(finalServerState);
                _animationCoroutine = null;
                yield break;
            }
            if (endIdx < 0 || endIdx >= activePath.Length)
            {
                Debug.LogError($"[Pawn {NetworkObjectId} Client Anim] Invalid end index {endIdx} for path animation. Path length: {activePath.Length}. Snapping to start index {startIdx}.");
                transform.position = activePath[startIdx].position; // Or handle error differently
                HandleFinishedStateVisuals(finalServerState);
                _animationCoroutine = null;
                yield break;
            }


            // Ensure pawn starts at the correct visual spot if somehow desynced before animation
            transform.position = activePath[startIdx].position;

            int stepDirection = (endIdx > startIdx) ? 1 : -1;
            // If Ludo path can make a pawn go "backwards" (e.g. overshooting home and needing to step back),
            // this direction handles it. Typically, it's always forward (stepDirection = 1).

            for (int currentAnimatedStepIndex = startIdx + stepDirection; ; currentAnimatedStepIndex += stepDirection)
            {
                if ((stepDirection == 1 && currentAnimatedStepIndex > endIdx) || (stepDirection == -1 && currentAnimatedStepIndex < endIdx) || currentAnimatedStepIndex < 0 || currentAnimatedStepIndex >= activePath.Length)
                {
                    //This condition means we've overshot the loop's intended segment for endIdx
                    //or gone out of bounds. The loop should break when currentAnimatedStepIndex is the one before the next segment's target.
                    //The actual break is handled inside the loop by comparing with endIdx.
                    //This is more of a safeguard.
                    Debug.LogWarning($"[Pawn {NetworkObjectId} Client Anim] Loop termination issue or OOB: currentAnimatedStepIndex={currentAnimatedStepIndex}, endIdx={endIdx}. Snapping to endIdx.");
                    transform.position = activePath[endIdx].position;
                    break;
                }


                Vector3 segmentStartPosition = transform.position; // From where it just arrived
                Vector3 segmentTargetPosition = activePath[currentAnimatedStepIndex].position;
                // Debug.Log($"[Pawn {NetworkObjectId} Client Anim] Segment: PathIndex {currentAnimatedStepIndex-stepDirection} -> {currentAnimatedStepIndex}. Pos: {segmentStartPosition} -> {segmentTargetPosition}");

                float journeyLength = Vector3.Distance(segmentStartPosition, segmentTargetPosition);
                if (journeyLength > 0.01f)
                {
                    float startTime = Time.time;
                    float distanceCovered;
                    do
                    {
                        distanceCovered = (Time.time - startTime) * moveSpeed;
                        float fractionOfJourney = Mathf.Clamp01(distanceCovered / journeyLength);
                        transform.position = Vector3.Lerp(segmentStartPosition, segmentTargetPosition, fractionOfJourney);
                        yield return null;
                    } while (distanceCovered < journeyLength);
                }
                transform.position = segmentTargetPosition; // Ensure exact position for this step

                if (currentAnimatedStepIndex == endIdx)
                {
                    break; // Reached the final target path index for this animation
                }
            }
        }

        // Animation finished
        Debug.Log($"[Pawn {NetworkObjectId} Client Anim] Animation to {endIdx} completed. Final server state: {finalServerState}. Final visual pos: {transform.position}");
        _animationCoroutine = null;
        HandleFinishedStateVisuals(finalServerState); // Apply final state visuals (e.g., hide if finished)
    }


    /// <summary>
    /// Helper to find the PlayerController of this pawn's owner on the client.
    /// Uses a static cache on PlayerController for efficiency.
    /// </summary>
    private PlayerController GetOwnerPlayerController()
    {
        if (_cachedOwnerPlayerController != null && _cachedOwnerPlayerController.OwnerClientId == OwnerClientId)
        {
            return _cachedOwnerPlayerController;
        }

        if (PlayerController.PlayerControllersByOwnerId.TryGetValue(OwnerClientId, out PlayerController pc))
        {
            _cachedOwnerPlayerController = pc;
            return pc;
        }
        // Debug.LogWarning($"[Pawn {NetworkObjectId}] GetOwnerPlayerController: PlayerController for OwnerID {OwnerClientId} not found in static cache. It might not have spawned/initialized yet.");
        return null;
    }


    public void SetSelected(bool isSelected)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = isSelected ? Color.yellow : originalColor;
        }
    }
}