using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class PlayerDataManager : NetworkBehaviour
{
    public static PlayerDataManager Instance;

    public struct PlayerInfo : INetworkSerializable
    {
        public ulong clientId;  // Mudamos para ulong para consistência com NGO
        public PlayerColor color;
        public string skin;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref clientId);
            serializer.SerializeValue(ref color);
            serializer.SerializeValue(ref skin);
        }
    }

    public enum PlayerColor
    {
        None,
        red,
        blue,
        green,
        yellow,
    }

    private Dictionary<ulong, PlayerInfo> allPlayers = new();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Chamada pelo cliente para se registrar
    public void RequestPlayerRegistration(PlayerColor color, string skin = "Standard")
    {
        RegisterPlayerServerRpc(color, skin);
    }

    [ServerRpc(RequireOwnership = false)]
    private void RegisterPlayerServerRpc(PlayerColor color, string skin, ServerRpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;

        if (allPlayers.Count >= 4)
        {
            Debug.LogError($"Servidor recusou registro: limite de jogadores atingido (Client {clientId})");
            return;
        }

        if (color == PlayerColor.None)
        {
            Debug.LogError($"Servidor recusou registro: cor inválida (Client {clientId})");
            return;
        }

        foreach (var player in allPlayers.Values)
        {
            if (player.color == color)
            {
                Debug.LogError($"Servidor recusou registro: cor {color} já em uso (Client {clientId})");
                return;
            }
        }

        string finalSkin = string.IsNullOrEmpty(skin) ? "Standard" : skin; // Usar a skin fornecida ou "Standard" se estiver vazia

        // Adicionada a lógica para definir a skin do player 1 como "HarryPotter"
        //if (clientId == 1)
        //{
            //finalSkin = "HarryPotter";
        //}

        PlayerInfo newPlayer = new PlayerInfo
        {
            clientId = clientId,
            color = color,
            skin = finalSkin
        };

        allPlayers[clientId] = newPlayer;
        Debug.Log($"Servidor registrou: Client {clientId} ({color}, {newPlayer.skin})");

        // Opcional: Notificar todos os clientes sobre o novo jogador
        SyncPlayerDataClientRpc(newPlayer);
    }

    [ClientRpc]
    private void SyncPlayerDataClientRpc(PlayerInfo playerInfo)
    {
        // Atualiza dados localmente em todos os clientes
        if (!IsServer) // Servidor já tem os dados
        {
            allPlayers[playerInfo.clientId] = playerInfo;
        }
    }

    // Métodos Get (exemplo)
    public PlayerInfo GetPlayerInfo(ulong clientId)
    {
        if (allPlayers.TryGetValue(clientId, out PlayerInfo info))
        {
            return info;
        }

        Debug.LogWarning($"Client {clientId} não encontrado!");
        return new PlayerInfo { clientId = clientId, color = PlayerColor.red, skin = "Standard" };
    }
    public void ResetPlayers()
    {
        allPlayers.Clear();
        Debug.Log("[SERVER] Registros de players resetados.");
    }

    public Dictionary<ulong, PlayerInfo> GetAllPlayers()
    {
        return new Dictionary<ulong, PlayerInfo>(allPlayers);
    }

    public List<PlayerColor> GetAvailableColors()
    {
        // Pega todas as cores possíveis exceto "None"
        var allColors = System.Enum.GetValues(typeof(PlayerColor))
                          .Cast<PlayerColor>()
                          .Where(c => c != PlayerColor.None)
                          .ToList();

        // Remove cores já em uso
        var usedColors = allPlayers.Values.Select(p => p.color).ToList();
        return allColors.Except(usedColors).ToList();
    }
}