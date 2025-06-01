using UnityEngine;
using System.Collections.Generic;

public class TileManager : MonoBehaviour
{
    public static TileManager Instance { get; private set; }
    private Dictionary<int, TileInfo> tileRegistry = new Dictionary<int, TileInfo>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Debug.Log("[TileManager] Instância criada e atribuída.");

        }
        else
        {
            Debug.LogError("[TileManager] Múltiplas instâncias detectadas. Destruindo esta.", gameObject);
            Destroy(gameObject);
        }
    }

    public void RegisterTile(TileInfo tileInfo)
    {
        if (tileInfo != null && tileInfo.globalTileId != -1)
        {
            if (!tileRegistry.ContainsKey(tileInfo.globalTileId))
            {
                tileRegistry.Add(tileInfo.globalTileId, tileInfo);
                Debug.Log($"[TileManager] Tile '{tileInfo.gameObject.name}' registrado com GID: {tileInfo.globalTileId}. Total registrado: {tileRegistry.Count}");

            }
            else
            {
                Debug.LogWarning($"[TileManager] Tentativa de registrar Tile com GlobalTileId {tileInfo.globalTileId} que já existe. Objeto: {tileInfo.gameObject.name}");
            }
        }
    }

    public void UnregisterTile(TileInfo tileInfo)
    {
        if (tileInfo != null && tileInfo.globalTileId != -1 && tileRegistry.ContainsKey(tileInfo.globalTileId))
        {
            tileRegistry.Remove(tileInfo.globalTileId);
        }
    }

    public TileInfo GetTileInfo(int globalTileId)
    {
        if (tileRegistry.TryGetValue(globalTileId, out TileInfo tileInfo))
        {
            Debug.Log($"[TileManager] GetTileInfo para GID: {globalTileId} - Encontrado: {tileInfo.gameObject.name}");
            return tileInfo;
        }
        Debug.LogWarning($"[TileManager] GetTileInfo para GID: {globalTileId} - NÃO ENCONTRADO.");
        return null;
    }

}