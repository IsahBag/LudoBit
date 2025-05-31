using Unity.Netcode;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class DiceController : NetworkBehaviour
{
    [Header("Configurações")]
    [SerializeField] private float rollAnimationSpeed = 0.1f;

    [Header("Efeito Hover")]
    [SerializeField] private Color hoverColor = new Color(1.2f, 1.2f, 1f);
    [SerializeField] private float hoverScaleFactor = 1.1f;

    [Header("Referências")]
    [SerializeField] private List<SpriteRenderer> faceRenderers = new List<SpriteRenderer>();

    private NetworkVariable<int> currentValue = new NetworkVariable<int>(1);
    private NetworkVariable<bool> isRolling = new NetworkVariable<bool>(false);
    private NetworkVariable<ulong> ownerClientId = new NetworkVariable<ulong>();

    private Collider2D diceCollider;
    private Vector3 originalScale;
    private Color[] originalColors = new Color[6];

    private void Awake()
    {
        diceCollider = GetComponent<Collider2D>();
        originalScale = transform.localScale;

        if (faceRenderers.Count != 6)
        {
            Debug.LogError("Configure exatamente 6 SpriteRenderers no Inspector!", gameObject);
        }
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log($"[DiceController] OnNetworkSpawn called for {gameObject.name} (NetworkId: {NetworkObjectId}) on client {NetworkManager.Singleton.LocalClientId}. IsOwner: {IsOwner}, IsServer: {IsServer}, OwnerClientId: {OwnerClientId}");

        diceCollider.enabled = IsOwner;

        LoadAndConfigureFaces(); // Chamado para todos os clientes
        UpdateActiveFace(6); // Exibir a face 6 inicialmente
        //UpdateVisibility(); // Removido: a visibilidade é controlada por UpdateActiveFace

        ownerClientId.OnValueChanged += OnOwnerClientIdChanged;
        currentValue.OnValueChanged += OnDiceValueChanged;
        isRolling.OnValueChanged += OnRollingStateChanged;
    }

    public override void OnNetworkDespawn()
    {
        ownerClientId.OnValueChanged -= OnOwnerClientIdChanged;
        currentValue.OnValueChanged -= OnDiceValueChanged;
        isRolling.OnValueChanged -= OnRollingStateChanged;
    }

    private void OnOwnerClientIdChanged(ulong previousValue, ulong newValue)
    {
        //UpdateVisibility(); // Removido: a visibilidade é controlada por UpdateActiveFace
    }

    private void OnDiceValueChanged(int previousValue, int newValue)
    {
        UpdateActiveFace(newValue);
    }

    private void OnRollingStateChanged(bool previousValue, bool newValue)
    {
        if (newValue)
        {
            StartCoroutine(RollAnimationCoroutine());
        }
    }

    private void UpdateVisibility()
    {
        // REMOVIDO: Este método não é mais necessário, pois a visibilidade das faces é controlada por UpdateActiveFace.
        // bool shouldBeVisible = NetworkManager.Singleton.LocalClientId == ownerClientId.Value;
        // foreach (var renderer in faceRenderers)
        // {
        //     if (renderer != null)
        //     {
        //         renderer.enabled = shouldBeVisible;
        //     }
        // }
    }

    private void LoadAndConfigureFaces()
    {
        if (!IsSpawned) return;

        string skinName = PlayerDataManager.Instance?.GetPlayerInfo(OwnerClientId).skin ?? "Standard";
        for (int i = 0; i < faceRenderers.Count; i++)
        {
            if (faceRenderers[i] != null)
            {
                faceRenderers[i].sprite = SkinManager.LoadDiceSprite((i + 1).ToString(), skinName);
                originalColors[i] = faceRenderers[i].color;
                faceRenderers[i].gameObject.SetActive(false);
            }
            else
            {
                Debug.LogWarning($"SpriteRenderer da face {i + 1} é nulo no DiceController de {gameObject.name}. Verifique o prefab.");
            }
        }
    }

    private void Update()
    {
        if (!IsOwner) return;
        if (LudoGameManager.Instance.GetCurrentPlayerTurnId() != OwnerClientId) return;
        HandleHoverAndClick();
    }

    private void HandleHoverAndClick()
    {
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        bool isHovering = diceCollider.OverlapPoint(mousePos);

        transform.localScale = isHovering ? originalScale * hoverScaleFactor : originalScale;

        if (isHovering && Input.GetMouseButtonDown(0) && !isRolling.Value)
        {
            RollDiceServerRpc();
        }
    }

    [ServerRpc]
    private void RollDiceServerRpc()
    {
        if (isRolling.Value) return;

        isRolling.Value = true;
        StartRollAnimationClientRpc();
        StartCoroutine(RollAnimationCoroutine());
    }

    [ClientRpc]
    private void StartRollAnimationClientRpc()
    {
        StartCoroutine(RollAnimationCoroutine()); // Chamado em todos os clientes, incluindo o servidor
    }

    private IEnumerator RollAnimationCoroutine()
    {
        float duration = 1.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            int randomFace = UnityEngine.Random.Range(0, 6);
            UpdateActiveFace(randomFace + 1); // Chamada local
            yield return new WaitForSeconds(rollAnimationSpeed);
            elapsed += rollAnimationSpeed;
        }

        if (IsServer)
        {
            currentValue.Value = UnityEngine.Random.Range(1, 7);
            isRolling.Value = false;
        }
        LudoGameManager.Instance.SetNextTurn();
    }

    private void UpdateActiveFace(int faceIndex)
    {
        for (int i = 0; i < faceRenderers.Count; i++)
        {
            if (faceRenderers[i] == null) continue;

            bool isActive = (i == faceIndex - 1);
            faceRenderers[i].gameObject.SetActive(isActive);

            // A lógica de hover deve ser aplicada apenas quando o mouse está sobre o dado, não durante a animação
            faceRenderers[i].color = originalColors[i]; // Resetar a cor para a original
            if (isActive && IsOwner && !isRolling.Value && diceCollider.OverlapPoint(Camera.main.ScreenToWorldPoint(Input.mousePosition)))
            {
                faceRenderers[i].color = hoverColor;
            }
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (faceRenderers == null || faceRenderers.Count != 6)
        {
            faceRenderers = new List<SpriteRenderer>();
            faceRenderers.AddRange(GetComponentsInChildren<SpriteRenderer>().Skip(1)); // Pula o primeiro (o próprio dado)
            if (faceRenderers.Count != 6)
            {
                Debug.LogWarning("A lista 'faceRenderers' não tem 6 elementos após OnValidate. Configure os SpriteRenderers no Inspector ou verifique a hierarquia do prefab!", gameObject);
            }
        }
        if (originalColors == null || originalColors.Length != 6)
        {
            originalColors = new Color[6];
        }
    }
#endif
}