using Unity.Netcode;
 using UnityEngine;
 using System.Collections.Generic;
 using System.Linq;

 public class PlayerController : NetworkBehaviour
 {
    [Header("Caminho do Tabuleiro")]
    [SerializeField] private GameObject pathPrefab; // Alterado para GameObject e adicionado SerializeField
    private Transform[] path; // Alterado para private
     private string currentSkin = "Standard";

     public override void OnNetworkSpawn()
     {
         if (IsOwner)
         {
             Debug.Log($"Player {OwnerClientId} spawned (Color: {PlayerDataManager.Instance.GetPlayerInfo(OwnerClientId).color}) with skin: {currentSkin}");
             ApplySkin(); // Aplicar a skin inicial
             InstantiatePath();
         }
     }

     public void SetSkin(string skin)
     {
         currentSkin = skin;
     }

     private void ApplySkin()
     {
         // Lógica para aplicar a skin aos peões
         // Supondo que você tenha uma forma de acessar os SpriteRenderers dos peões
         SpriteRenderer[] pawnRenderers = GetComponentsInChildren<SpriteRenderer>(); // Exemplo: Pegar todos os renderers filhos
         foreach (SpriteRenderer renderer in pawnRenderers)
         {
             if (renderer.CompareTag("Pawn")) // Supondo que os peões tenham a tag "Pawn"
             {
                 string pawnColor = PlayerDataManager.Instance.GetPlayerInfo(OwnerClientId).color.ToString();
                 renderer.sprite = SkinManager.LoadPawnSprite(currentSkin, pawnColor);
             }
         }
     }

     private void InstantiatePath()
     {
         GameObject pathInstance = Instantiate(pathPrefab, Vector3.zero, Quaternion.identity, this.transform);
         path = new Transform[pathInstance.transform.childCount];
         for (int i = 0; i < path.Length; i++)
         {
             path[i] = pathInstance.transform.GetChild(i);
         }
     }

     public Transform GetPathPoint(int index) // Adicionado para acessar o Transform
     {
         return path[index];
     }

     public PlayerDataManager.PlayerColor GetPlayerColor()
     {
         return PlayerDataManager.Instance.GetPlayerInfo(OwnerClientId).color;
     }
 }