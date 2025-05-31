using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneValidator : NetworkBehaviour
{
    private bool isInitialized = false;

    private void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("[SceneValidator] NetworkManager não encontrado!");
            enabled = false; // Desativa o script
            return;
        }

        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnSceneLoaded;
        isInitialized = true;
        Debug.Log("[SceneValidator] Inicializado com sucesso");
    }


    private void OnSceneLoaded(string sceneName, LoadSceneMode loadSceneMode, 
        System.Collections.Generic.List<ulong> clientsCompleted, 
        System.Collections.Generic.List<ulong> clientsTimedOut)
    {
        if (!isInitialized || !IsServer) return;

        Debug.Log($"[SceneValidator] Cena carregada: {sceneName}");

        if (sceneName == "Ludo")
        {
            ValidatePlayers(clientsCompleted);
        }
    }

    private void ValidatePlayers(System.Collections.Generic.List<ulong> clientsCompleted)
    {
        if (PlayerDataManager.Instance == null)
        {
            Debug.LogError("[SceneValidator] PlayerDataManager não encontrado!");
            return;
        }

        var registeredPlayers = PlayerDataManager.Instance.GetAllPlayers();

        foreach (ulong clientId in clientsCompleted)
        {
            if (!registeredPlayers.ContainsKey(clientId))
            {
                Debug.LogWarning($"[SceneValidator] Kickando cliente não registrado: {clientId}");
                NetworkManager.Singleton.DisconnectClient(clientId);
            }
        }
    }

    private void OnDestroy()
    {
        if (isInitialized && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnSceneLoaded;
        }
    }
}