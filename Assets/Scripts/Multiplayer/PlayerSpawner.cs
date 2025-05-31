using Unity.Netcode;
using UnityEngine;

public class PlayerSpawner : NetworkBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private NetworkObject bluePlayerPrefab;
    [SerializeField] private NetworkObject redPlayerPrefab;
    [SerializeField] private NetworkObject greenPlayerPrefab;
    [SerializeField] private NetworkObject yellowPlayerPrefab;
    [SerializeField] private NetworkObject dicePrefab;
    [SerializeField] private GameObject boardPrefab;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            SpawnRegisteredPlayers();
        }
    }

    private void SpawnRegisteredPlayers()
    {
        // Verifica se o PlayerDataManager está carregado
        if (PlayerDataManager.Instance == null)
        {
            Debug.LogError("PlayerDataManager não encontrado!");
            return;
        }

        // Itera sobre os jogadores registrados
        foreach (var player in PlayerDataManager.Instance.GetAllPlayers())
        {
            NetworkObject playerPrefab = GetPrefabByColor(player.Value.color);

            if (playerPrefab != null)
            {
                SpawnPlayerForClient(playerPrefab, player.Value.clientId);
            }
        }
    }

    private void SpawnPlayerForClient(NetworkObject playerPrefab, ulong clientId)
    {
        // 1. Spawn do jogador
        NetworkObject playerInstance = Instantiate(playerPrefab);
        Debug.Log($"[PlayerSpawner] Spawning player {playerInstance.name} (NetworkId: {playerInstance.NetworkObjectId}) for client {clientId}");
        playerInstance.SpawnWithOwnership(clientId);

        // 2. Spawn do dado (apenas se for o prefab novo)
        if (dicePrefab != null && dicePrefab.GetComponentInChildren<SpriteRenderer>() != null)
        {
            NetworkObject diceInstance = Instantiate(
                dicePrefab,
                playerInstance.transform.position + Vector3.right * 2f,
                Quaternion.identity
            );

            diceInstance.SpawnWithOwnership(clientId);

            // DEBUG
            Debug.Log($"[PlayerSpawner] Dado spawnado (NetworkId: {diceInstance.NetworkObjectId}) para cliente {clientId}. " +
                      $"Tipo: {(diceInstance.GetComponentInChildren<SpriteRenderer>() != null ? "NOVO" : "ANTIGO")}");
        }
        else
        {
            Debug.LogError("Prefab do dado não configurado corretamente!");
        }
    }

    private NetworkObject GetPrefabByColor(PlayerDataManager.PlayerColor color)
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
}