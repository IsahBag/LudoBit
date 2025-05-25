using System.Net;
using Unity.Netcode;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    [Header("Caminho do Tabuleiro")]
    [SerializeField] private Transform[] path; // Array com os 60 pontos do caminho
    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            Debug.Log($"Player {OwnerClientId} spawned (Color: {PlayerDataManager.Instance.GetPlayerInfo(OwnerClientId).color})");
            // Ativa a UI do jogador local (ex: botões de movimento)
        }
    }
}