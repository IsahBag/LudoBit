using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;
using System.Linq; // Adicionado para o caso de usar LINQ no futuro, embora não usado agora.

public class PlayerController : NetworkBehaviour
{
    [Header("Caminho do Tabuleiro")]
    [SerializeField] private GameObject pathPrefab;
    private Transform[] path;
    private string currentSkin = "Standard";

    public List<Pawn> myPawns = new List<Pawn>(); // Será populada pelo ClientRpc
    private Pawn selectedPawnForMove = null;
    private bool acaoDeMovimentoAnunciada = false;

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            Debug.Log($"[PlayerController {OwnerClientId}] Spawned. Cor: {GetPlayerColor()}, Skin: {currentSkin}");
            InstantiatePath();
            // A inicialização/registro dos peões agora acontece via RegisterSpawnedPawnsClientRpc
            // A aplicação da skin também será tratada lá ou após.
        }
    }

    // MÉTODO RPC QUE PRECISA ESTAR DEFINIDO NO PLAYERCONTROLLER.CS:
    [ClientRpc]
    public void RegisterSpawnedPawnsClientRpc(ulong[] pawnNetIds, ClientRpcParams clientRpcParams = default)
    {
        if (!IsOwner) return; // Garante que só o cliente dono processe isso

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
                    // A cor do peão já foi inicializada no servidor (Pawn.InitializePawnColor)
                    // Aplicar a skin aqui para cada peão individualmente
                    ApplySkinToPawn(pawnScript);
                    Debug.Log($"[PlayerController {OwnerClientId}] Peão {pawnScript.NetworkObjectId} (Nome: {pawnScript.gameObject.name}) registrado e skin aplicada.");
                    Debug.Log($"Pawn State: {pawnScript.State}");
                }
                else
                {
                    Debug.LogError($"[PlayerController {OwnerClientId}] NetworkObject com ID {pawnId} encontrado, mas não possui o script Pawn.cs.");
                }
            }
            else
            {
                Debug.LogError($"[PlayerController {OwnerClientId}] Falha ao encontrar o NetworkObject do Peão com ID {pawnId} no cliente.");
            }
        }
        
        if (myPawns.Count == 4) // Ou o número esperado de peões
        {
            Debug.Log($"[PlayerController {OwnerClientId}] Todos os {myPawns.Count} peões registrados com sucesso.");
        }
    }

    public void SetSkin(string skin)
    {
        currentSkin = skin;
        if (IsOwner && IsSpawned) // Verifica se já foi spawnado e se temos peões
        {
            // Reaplica a skin para todos os peões já registrados se a skin mudar em runtime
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
            string pawnColorString = GetPlayerColor().ToString(); 
            if (pawnColorString == PlayerDataManager.PlayerColor.None.ToString())
            {
                Debug.LogWarning($"[PlayerController {OwnerClientId}] Tentando aplicar skin mas a cor do jogador é 'None'. Peão: {pawn.name}");
                return;
            }
            renderer.sprite = SkinManager.LoadPawnSprite(currentSkin, pawnColorString);
        }
    }

    private void InstantiatePath()
    {
        if (pathPrefab == null)
        {
            Debug.LogError($"[PlayerController {OwnerClientId}] Path Prefab não está atribuído!");
            return;
        }
        GameObject pathInstance = Instantiate(pathPrefab, Vector3.zero, Quaternion.identity, this.transform);
        path = new Transform[pathInstance.transform.childCount];
        for (int i = 0; i < path.Length; i++)
        {
            path[i] = pathInstance.transform.GetChild(i);
        }
        Debug.Log($"[PlayerController {OwnerClientId}] Caminho instanciado com {path.Length} pontos.");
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
                if(selectedPawnForMove != null) 
                {
                    selectedPawnForMove.SetSelected(false);
                    selectedPawnForMove = null;
                }
            }
        }
        else
        {
            acaoDeMovimentoAnunciada = false;
        }
    }

    private void HandleMyTurnActions(int diceResult)
    {
        List<Pawn> movablePawns = GetMovablePawns(diceResult);

        foreach (Pawn p in myPawns) 
        {
             if (p != null) p.SetSelected(false);
        }
        if (selectedPawnForMove != null)
        {
            selectedPawnForMove.SetSelected(false); 
            selectedPawnForMove = null;
        }

        if (movablePawns.Count == 0 && myPawns.Count > 0) 
        {
            Debug.LogWarning($"[PlayerController {OwnerClientId}] Nenhum peão pode ser movido com o resultado {diceResult}. Passando a vez automaticamente.");
            RequestNoValidMoveServerRpc(); 
        }
        else if (movablePawns.Count > 0)
        {
            Debug.Log($"[PlayerController {OwnerClientId}] Minha vez de mover! Dado: {diceResult}. Selecione um peão.");
            foreach (Pawn p_movable in movablePawns)  
            {
                if (p_movable != null) p_movable.SetSelected(true);
            }
        }
        // Se myPawns.Count == 0, significa que o ClientRpc de registro de peões ainda não rodou ou falhou.
        // Não faz nada, espera os peões serem registrados.
    }

    private void TrySelectPawn()
    {
        // Garante que temos peões e um caminho antes de processar o clique
        if (myPawns.Count == 0 || path == null || path.Length == 0) return;

        Vector2 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mousePosition, Vector2.zero);

        if (hit.collider != null)
        {
            Pawn clickedPawn = hit.collider.GetComponent<Pawn>();
            List<Pawn> movablePawns = GetMovablePawns(LudoGameManager.Instance.lastDiceRollResult.Value);
            
            if (clickedPawn != null && myPawns.Contains(clickedPawn) && movablePawns.Contains(clickedPawn))
            {
                if (selectedPawnForMove != null && selectedPawnForMove != clickedPawn)
                {
                    selectedPawnForMove.SetSelected(false);
                }
                selectedPawnForMove = clickedPawn;
                // A seleção visual já é feita em HandleMyTurnActions ao destacar todos os moviveis
                // Se quiser um destaque adicional ao clicar especificamente, pode chamar SetSelected(true) aqui.

                int diceResult = LudoGameManager.Instance.lastDiceRollResult.Value;
                Debug.Log($"[PlayerController {OwnerClientId}] Peão {selectedPawnForMove.NetworkObjectId} confirmado para ação. Dado: {diceResult}");
                
                // Desabilita a flag para que HandleMyTurnActions não seja chamado novamente até o próximo needsToMovePawn
                acaoDeMovimentoAnunciada = false; 
                // Limpa o destaque de todos os peões, pois uma ação será tomada
                foreach(Pawn p in myPawns) { if(p != null) p.SetSelected(false); }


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
            else if(clickedPawn != null && myPawns.Contains(clickedPawn))
            {
                 Debug.LogWarning($"[PlayerController {OwnerClientId}] Peão {clickedPawn.NetworkObjectId} clicado, mas não pode ser movido com o dado atual.");
            }
        }
    }
    
    private bool IsMoveValidOnBoard(Pawn pawn, int steps)
    {
        if (pawn == null || (pawn.State.Value != Pawn.PawnState.OnBoard && pawn.State.Value != Pawn.PawnState.InHomeStretch))
            return false;
        const int totalTilesToWin = 60; 
        int targetBoardPos = pawn.CurrentPathIndex.Value + steps;
        if (pawn.State.Value == Pawn.PawnState.InHomeStretch)
        {
            return targetBoardPos <= totalTilesToWin;
        }
        return targetBoardPos <= totalTilesToWin;
    }

    public List<Pawn> GetMovablePawns(int diceResult)
    {
        List<Pawn> movable = new List<Pawn>();
        if (myPawns.Count == 0 && IsOwner) 
        {
            return movable; 
        }

        foreach (Pawn pawn in myPawns)
        {
            if (pawn == null || pawn.State.Value == Pawn.PawnState.Finished) continue;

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
    private void RequestMovePawnFromBaseServerRpc(ulong pawnNetworkId, ServerRpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
        if (LudoGameManager.Instance.lastDiceRollResult.Value != 6)
        {
            Debug.LogError($"[Server] Jogador {rpcParams.Receive.SenderClientId} tentou mover da base sem tirar 6.");
            LudoGameManager.Instance.PlayerActionCompleted(); 
            return; 
        }
        Pawn pawn = GetPawnFromNetworkId(pawnNetworkId);
        if (pawn != null && pawn.State.Value == Pawn.PawnState.InBase)
        {
            pawn.ServerMoveOutOfBase(this.path);
            LudoGameManager.Instance.PlayerActionCompleted();
        }
        else
        {
            Debug.LogError($"[Server] Peão {pawnNetworkId} para mover da base não encontrado/estado inválido. Jogador: {rpcParams.Receive.SenderClientId}");
            LudoGameManager.Instance.PlayerActionCompleted();
        }
    }

    [ServerRpc]
    private void RequestMovePawnOnBoardServerRpc(ulong pawnNetworkId, int steps, ServerRpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
        Pawn pawn = GetPawnFromNetworkId(pawnNetworkId);
        if (pawn != null && 
            (pawn.State.Value == Pawn.PawnState.OnBoard || pawn.State.Value == Pawn.PawnState.InHomeStretch) &&
            IsMoveValidOnBoard(pawn, steps)) 
        {
            if (steps != LudoGameManager.Instance.lastDiceRollResult.Value)
            {
                 Debug.LogError($"[Server] Tentativa de mover peão com {steps} passos, mas o dado foi {LudoGameManager.Instance.lastDiceRollResult.Value}. Jogador: {rpcParams.Receive.SenderClientId}");
                 LudoGameManager.Instance.PlayerActionCompleted(); 
                 return; 
            }
            pawn.ServerMoveSteps(steps, this.path);
            LudoGameManager.Instance.PlayerActionCompleted();
        }
        else
        {
            Debug.LogError($"[Server] Peão {pawnNetworkId} para mover no tabuleiro não encontrado/movimento inválido. Steps: {steps}. Estado do Peão: {pawn?.State.Value}. Jogador: {rpcParams.Receive.SenderClientId}");
            LudoGameManager.Instance.PlayerActionCompleted(); 
        }
    }
    
    [ServerRpc]
    private void RequestNoValidMoveServerRpc(ServerRpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId) return; 
        Debug.Log($"[Server] Jogador {rpcParams.Receive.SenderClientId} ({PlayerDataManager.Instance.GetPlayerInfo(rpcParams.Receive.SenderClientId).color}) reportou nenhum movimento válido com o dado {LudoGameManager.Instance.lastDiceRollResult.Value}.");
        LudoGameManager.Instance.PlayerActionCompleted(); 
    }

    private Pawn GetPawnFromNetworkId(ulong networkId)
    {
        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(networkId, out NetworkObject netObj))
        {
            return netObj.GetComponent<Pawn>();
        }
        Debug.LogError($"[GetPawnFromNetworkId] Peão com Network ID {networkId} não encontrado.");
        return null;
    }

    public Transform GetPathPoint(int index)
    {
        if (path == null) {
            Debug.LogError($"[PlayerController {OwnerClientId}] Tentativa de GetPathPoint mas o array 'path' é nulo. O caminho foi instanciado?");
            return null;
        }
        if (index >= 0 && index < path.Length)
        {
            return path[index];
        }
        // Não logar erro aqui para não floodar se GetMovablePawns chamar com índice inválido temporariamente.
        // A validação de índice deve ocorrer antes de chamar GetPathPoint se houver risco.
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
        // A condição original aqui "(info.color == PlayerDataManager.PlayerColor.None && info.clientId != OwnerClientId)"
        // poderia ser simplificada se GetPlayerInfo sempre retorna uma struct válida (mesmo que com cor None se não achou)
        // Se o OwnerClientId é o mesmo que o info.clientId, então a info é válida para este jogador.
        // Se info.color é None, então realmente é None.
        if (info.color == PlayerDataManager.PlayerColor.None && info.clientId == 0 && OwnerClientId != 0) // Uma heurística melhor: se GetPlayerInfo retornou um "default" vazio.
        {
            Debug.LogWarning($"[PlayerController {OwnerClientId}] Não foi possível obter informações válidas do jogador {OwnerClientId} do PlayerDataManager. Cor retornada como 'None'.");
            // Isso pode acontecer no início se o PlayerDataManager ainda não tiver os dados ou se OwnerClientId for inesperado.
        }
        return info.color;
    }
}