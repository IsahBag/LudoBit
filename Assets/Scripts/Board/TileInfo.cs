using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class TileInfo : MonoBehaviour
{
    public bool isSafeSquare = false;
    public int globalTileId = -1;

    [Header("Debug")]
    [Tooltip("Peões atualmente nesta casa. Atualizado em tempo de execução (servidor) para fins de depuração.")]
    public List<Pawn> pawnsOnThisTile = new List<Pawn>();

    IEnumerator Start() // Mude Start para IEnumerator
    {
        // Espera até que TileManager.Instance não seja mais nulo
        while (TileManager.Instance == null)
        {
            // Loga apenas uma vez ou com menos frequência para não poluir o console
            // Debug.LogWarning($"[TileInfo GID: {globalTileId}] Esperando TileManager.Instance ficar disponível...");
            yield return null; // Espera pelo próximo frame
        }

        // Agora TileManager.Instance deve estar disponível
        Debug.Log($"[TileInfo] Tentando registrar tile '{gameObject.name}' com GID: {globalTileId}. TileManager.Instance NÃO é nulo (após espera).");
        TileManager.Instance.RegisterTile(this);
    }

    void OnDestroy()
    {
        // É importante verificar se Instance ainda existe, especialmente durante o fechamento do jogo/cena
        if (TileManager.Instance != null)
        {
            TileManager.Instance.UnregisterTile(this);
        }
        // ... resto do seu código OnDestroy ...
        for (int i = pawnsOnThisTile.Count - 1; i >= 0; i--)
        {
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