using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic; // Para List

public class PlayerSpawner : NetworkBehaviour
{
    [Header("Prefabs do Jogador")]
    [SerializeField] private NetworkObject bluePlayerPrefab;
    [SerializeField] private NetworkObject redPlayerPrefab;
    [SerializeField] private NetworkObject greenPlayerPrefab;
    [SerializeField] private NetworkObject yellowPlayerPrefab;

    [Header("Prefabs dos Peões")]
    [SerializeField] private NetworkObject bluePawnPrefab;
    [SerializeField] private NetworkObject redPawnPrefab;
    [SerializeField] private NetworkObject greenPawnPrefab;
    [SerializeField] private NetworkObject yellowPawnPrefab;

    [Header("Prefab do Dado")]
    [SerializeField] private NetworkObject dicePrefab;
    // [SerializeField] private GameObject boardPrefab; // Mantido se usado em outro lugar, senão pode remover

    // Coordenadas relativas para o spawn inicial dos peões
    private readonly List<Vector3> pawnSpawnOffsets = new List<Vector3>
    {
        new Vector3(0, 0, 0),
        new Vector3(1, 0, 0), // Ajuste estas unidades conforme o tamanho da sua grade/base
        new Vector3(0, 1, 0),
        new Vector3(1, 1, 0)
    };

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            SpawnRegisteredPlayers();
        }
    }

    private void SpawnRegisteredPlayers()
    {
        if (PlayerDataManager.Instance == null)
        {
            Debug.LogError("[PlayerSpawner] PlayerDataManager não encontrado!");
            return;
        }

        Debug.Log($"[PlayerSpawner] Registrando {PlayerDataManager.Instance.GetAllPlayers().Count} jogadores...");
        foreach (var playerEntry in PlayerDataManager.Instance.GetAllPlayers())
        {
            PlayerDataManager.PlayerInfo playerInfo = playerEntry.Value;
            NetworkObject playerControllerPrefab = GetPlayerPrefabByColor(playerInfo.color);

            if (playerControllerPrefab != null)
            {
                SpawnPlayerAndPawnsForClient(playerControllerPrefab, playerInfo.clientId, playerInfo.color);
            }
            else
            {
                Debug.LogWarning($"[PlayerSpawner] Prefab de Jogador não encontrado para a cor {playerInfo.color}.");
            }
        }
    }

    private void SpawnPlayerAndPawnsForClient(NetworkObject playerControllerPrefab, ulong clientId, PlayerDataManager.PlayerColor playerColor)
    {
        // 1. Spawn do PlayerController
        NetworkObject playerControllerInstance = Instantiate(playerControllerPrefab);
        // Posição inicial do PlayerController (pode ser um spawn point específico da cor)
        // playerControllerInstance.transform.position = GetPlayerSpawnPoint(playerColor); 
        playerControllerInstance.SpawnWithOwnership(clientId);
        Debug.Log($"[PlayerSpawner] Spawnado PlayerController '{playerControllerInstance.name}' (ID: {playerControllerInstance.NetworkObjectId}) para Cliente {clientId}.");

        if (!playerControllerInstance.IsSpawned)
        {
            Debug.LogError($"[PlayerSpawner] FALHA AO SPAWNAR PlayerController '{playerControllerInstance.name}' para Cliente {clientId}!");
            Destroy(playerControllerInstance.gameObject); // Limpa a instância local se o spawn de rede falhar
            return;
        }

        PlayerController pcScript = playerControllerInstance.GetComponent<PlayerController>();
        if (pcScript == null)
        {
             Debug.LogError($"[PlayerSpawner] PlayerController '{playerControllerInstance.name}' não possui o script PlayerController.cs!");
             return;
        }


        // 2. Spawn dos Peões para este jogador
        NetworkObject pawnToSpawnPrefab = GetPawnPrefabByColor(playerColor);
        if (pawnToSpawnPrefab != null)
        {
            List<ulong> spawnedPawnIds = new List<ulong>(); // Para enviar ao cliente

            for (int i = 0; i < 4; i++) // Spawnar 4 peões
            {
                Vector3 spawnPosition = playerControllerInstance.transform.position + pawnSpawnOffsets[i];
                NetworkObject pawnInstance = Instantiate(pawnToSpawnPrefab, spawnPosition, Quaternion.identity);

                // Peões são spawnados com propriedade do cliente, e destruídos com o pai (PlayerController)
                pawnInstance.SpawnWithOwnership(clientId, false); 

                if (pawnInstance.IsSpawned)
                {
                    Pawn pawnScript = pawnInstance.GetComponent<Pawn>();
                    if (pawnScript != null)
                    {
                        // Inicializa o estado do peão no servidor
                        pawnScript.InitializePawnColor(playerColor);
                        pawnScript.State.Value = Pawn.PawnState.InBase;
                        pawnScript.CurrentPathIndex.Value = -1;
                        // Poderia também definir o parentesco na hierarquia do servidor para organização, se desejado
                        // pawnInstance.transform.SetParent(playerControllerInstance.transform); // A NGO pode não gostar disso para NetworkObjects separados
                    }
                    spawnedPawnIds.Add(pawnInstance.NetworkObjectId);
                    Debug.Log($"[PlayerSpawner] Spawnado Peão '{pawnInstance.name}' (ID: {pawnInstance.NetworkObjectId}) para Cliente {clientId} na posição {spawnPosition}");
                }
                else
                {
                    Debug.LogError($"[PlayerSpawner] FALHA AO SPAWNAR Peão '{pawnInstance.name}' para Cliente {clientId}!");
                    Destroy(pawnInstance.gameObject);
                }
            }

            // Envia os IDs dos peões spawnados para o PlayerController do cliente relevante
            if (spawnedPawnIds.Count > 0)
            {
                ClientRpcParams clientRpcParams = new ClientRpcParams
                {
                    Send = new ClientRpcSendParams
                    {
                        TargetClientIds = new ulong[] { clientId }
                    }
                };
                pcScript.RegisterSpawnedPawnsClientRpc(spawnedPawnIds.ToArray(), clientRpcParams);
            }
        }
        else
        {
            Debug.LogWarning($"[PlayerSpawner] Prefab de Peão não encontrado para a cor {playerColor}.");
        }

        // 3. Spawn do Dado
        if (dicePrefab != null)
        {
            NetworkObject diceInstance = Instantiate(
                dicePrefab,
                playerControllerInstance.transform.position + Vector3.right * 2f + Vector3.up * 2f, // Posição ajustada
                Quaternion.identity
            );
            diceInstance.SpawnWithOwnership(clientId);
            Debug.Log($"[PlayerSpawner] Dado (ID: {diceInstance.NetworkObjectId}) spawnado para cliente {clientId}.");
        }
    }

    private NetworkObject GetPlayerPrefabByColor(PlayerDataManager.PlayerColor color)
    {
        return color switch
        {
            PlayerDataManager.PlayerColor.blue => bluePlayerPrefab,
            PlayerDataManager.PlayerColor.red => redPlayerPrefab,
            PlayerDataManager.PlayerColor.green => greenPlayerPrefab,
            PlayerDataManager.PlayerColor.yellow => yellowPlayerPrefab,
            _ => null
        };
    }

    private NetworkObject GetPawnPrefabByColor(PlayerDataManager.PlayerColor color)
    {
        return color switch
        {
            PlayerDataManager.PlayerColor.blue => bluePawnPrefab,
            PlayerDataManager.PlayerColor.red => redPawnPrefab,
            PlayerDataManager.PlayerColor.green => greenPawnPrefab,
            PlayerDataManager.PlayerColor.yellow => yellowPawnPrefab,
            _ => null
        };
    }
}