using UnityEngine;
using System.Collections.Generic;

public class TileInfo : MonoBehaviour
{
    public bool isSafeSquare = false;
    public int globalTileId = -1;

    [Header("Debug")]
    [Tooltip("Peões atualmente nesta casa. Atualizado em tempo de execução (servidor) para fins de depuração.")]
    public List<Pawn> pawnsOnThisTile = new List<Pawn>();

    void Start()
    {
        if (TileManager.Instance != null)
        {
            Debug.Log($"[TileInfo] Tentando registrar tile '{gameObject.name}' com GID: {globalTileId}. TileManager.Instance NÃO é nulo.");
            TileManager.Instance.RegisterTile(this);
        }
        else
        {
            Debug.LogError($"[TileInfo GID: {globalTileId}] TileManager.Instance é nulo. Não foi possível registrar o tile {gameObject.name}.", this);
        }
    }

    void OnDestroy()
    {
        if (TileManager.Instance != null)
        {
            TileManager.Instance.UnregisterTile(this);
        }
        // Limpar referências se o tile for destruído (embora peões devam ser movidos antes)
        for (int i = pawnsOnThisTile.Count - 1; i >= 0; i--)
        {
            // Esta é uma limpeza local; o estado do peão é gerenciado pelo servidor.
            // Apenas remove da lista deste tile se ele for destruído.
            pawnsOnThisTile.RemoveAt(i);
        }
    }

    // Estes métodos devem ser chamados pelo servidor
    public void AddPawnToList(Pawn pawn)
    {
        if (pawn != null && !pawnsOnThisTile.Contains(pawn))
        {
            pawnsOnThisTile.Add(pawn);
            Debug.Log($"[TileInfo GID: {globalTileId}] Peão {pawn.NetworkObjectId} ADICIONADO à lista. Total: {pawnsOnThisTile.Count}", gameObject);
        }
        else if (pawn != null && pawnsOnThisTile.Contains(pawn))
        {
            Debug.LogWarning($"[TileInfo GID: {globalTileId}] Tentativa de ADICIONAR Peão {pawn.NetworkObjectId} que já está na lista.", gameObject);
        }
    }

    public void RemovePawnFromList(Pawn pawn)
    {
        if (pawn != null && pawnsOnThisTile.Contains(pawn))
        {
            pawnsOnThisTile.Remove(pawn);
            Debug.Log($"[TileInfo GID: {globalTileId}] Peão {pawn.NetworkObjectId} REMOVIDO da lista. Total: {pawnsOnThisTile.Count}", gameObject);
        }
        else if (pawn != null && !pawnsOnThisTile.Contains(pawn))
        {
            Debug.LogWarning($"[TileInfo GID: {globalTileId}] Tentativa de REMOVER Peão {pawn.NetworkObjectId} que não está na lista.", gameObject);
        }
    }
}