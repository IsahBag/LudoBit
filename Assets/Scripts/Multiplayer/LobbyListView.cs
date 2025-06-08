using System;
using System.Collections.Generic;
using TMPro;
using Unity.Services.Lobbies.Models;
using UnityEditor.Search;
using UnityEngine;
using UnityEngine.UI;

public class LobbyListManager : MonoBehaviour
{
  public static LobbyListManager Instance;

  [SerializeField] private TextMeshProUGUI LobbyName;
  [SerializeField] private TextMeshProUGUI NumberOfPlayers;
  [SerializeField] private Transform lobbySingleTemplate;
  [SerializeField] private Transform container;
  [SerializeField] private Button refreshButton;
  [SerializeField] private Button createLobbyButton;


  private void Start()
  {
    LobbyManager.Instance.OnLobbyListChanged += LobbyManager_OnLobbyListChanged;
    LobbyManager.Instance.OnJoinedLobby += LobbyManager_OnJoinedLobby;
    LobbyManager.Instance.OnLeftLobby += LobbyManager_OnLeftLobby;
    LobbyManager.Instance.OnKickedFromLobby += LobbyManager_OnKickedFromLobby;
  }

  private void LobbyManager_OnKickedFromLobby(object sender, LobbyManager.LobbyEventArgs e)
  {
    /*     Show();
     */
  }

  private void LobbyManager_OnLeftLobby(object sender, EventArgs e)
  {
    /*     Show();
     */
  }

  private void LobbyManager_OnJoinedLobby(object sender, LobbyManager.LobbyEventArgs e)
  {
    Hide();
  }
  private void LobbyManager_OnLobbyListChanged(object sender, LobbyManager.OnLobbyListChangedEventArgs e)
  {
    UpdateLobbyList(e.lobbyList);

  }

  private void UpdateLobbyList(List<Lobby> lobbyList)
  {
    foreach (Transform child in container)
    {
      if (child == lobbySingleTemplate) continue;

      Destroy(child.gameObject);
    }

    foreach (Lobby lobby in lobbyList)
    {
      Transform lobbySingleTransform = Instantiate(lobbySingleTemplate, container);
      lobbySingleTransform.gameObject.SetActive(true);
      LobbyListManager lobbyListManager = lobbySingleTransform.GetComponent<LobbyListManager>();
    }
  }

  private void RefreshButtonClick()
  {
    LobbyManager.Instance.RefreshLobbyList();
  }

  private void CreateLobbyButtonClick()
  {
  }

  private void Hide()
  {
    gameObject.SetActive(false);
  }
}
