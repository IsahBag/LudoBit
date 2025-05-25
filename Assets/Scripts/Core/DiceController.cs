using Unity.Netcode;
using UnityEngine;
using System.Collections;

public class DiceController : NetworkBehaviour
{
    [Header("Configurações")]
    [SerializeField] private float rollAnimationSpeed = 0.1f;
    
    [Header("Efeito Hover")]
    [SerializeField] private Color hoverColor = new Color(1.2f, 1.2f, 1f);
    [SerializeField] private float hoverScaleFactor = 1.1f;
    
    [Header("Referências")]
    [SerializeField] private SpriteRenderer[] faceRenderers = new SpriteRenderer[6];

    private NetworkVariable<int> currentValue = new NetworkVariable<int>(1);
    private NetworkVariable<bool> isRolling = new NetworkVariable<bool>(false);
    private NetworkVariable<ulong> ownerClientId = new NetworkVariable<ulong>();
    private Collider2D diceCollider;
    private Vector3 originalScale;
    private Color[] originalColors;

    private void Awake()
    {
        diceCollider = GetComponent<Collider2D>();
        originalScale = transform.localScale;
        originalColors = new Color[6];

        if (faceRenderers.Length != 6)
        {
            Debug.LogError("Configure exatamente 6 SpriteRenderers no Inspector!", gameObject);
            return;
        }

        LoadAndConfigureFaces();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            ownerClientId.Value = OwnerClientId;
        }
        
        diceCollider.enabled = IsOwner;
        
        if (IsOwner)
        {
            LoadAndConfigureFaces();
        }

        UpdateVisibility();
        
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
        UpdateVisibility();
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
        bool shouldBeVisible = NetworkManager.Singleton.LocalClientId == ownerClientId.Value;
        
        foreach (var renderer in faceRenderers)
        {
            renderer.enabled = shouldBeVisible;
        }
    }

    private void LoadAndConfigureFaces()
    {
        string skinName = PlayerDataManager.Instance?.GetPlayerInfo(OwnerClientId).skin ?? "Standard";
        
        for (int i = 0; i < 6; i++)
        {
            faceRenderers[i].sprite = SkinManager.LoadDiceSprite((i+1).ToString(), skinName);
            originalColors[i] = faceRenderers[i].color;
            faceRenderers[i].gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsOwner) return;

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
        if (!IsServer) // O servidor já inicia a animação localmente
        {
            StartCoroutine(RollAnimationCoroutine());
        }
    }

    private IEnumerator RollAnimationCoroutine()
    {
        float duration = 1.5f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            int randomFace = Random.Range(0, 6);
            UpdateActiveFaceClientRpc(randomFace + 1);
            yield return new WaitForSeconds(rollAnimationSpeed);
            elapsed += rollAnimationSpeed;
        }

        if (IsServer)
        {
            currentValue.Value = Random.Range(1, 7);
            isRolling.Value = false;
        }
    }

    [ClientRpc]
    private void UpdateActiveFaceClientRpc(int faceIndex)
    {
        for (int i = 0; i < 6; i++)
        {
            bool isActive = (i == faceIndex - 1);
            faceRenderers[i].gameObject.SetActive(isActive);
            
            if (isActive)
            {
                faceRenderers[i].color = hoverColor;
            }
            else
            {
                faceRenderers[i].color = originalColors[i];
            }
        }
    }

    private void UpdateActiveFace(int faceIndex)
    {
        for (int i = 0; i < 6; i++)
        {
            bool isActive = (i == faceIndex - 1);
            faceRenderers[i].gameObject.SetActive(isActive);
            faceRenderers[i].color = isActive ? hoverColor : originalColors[i];
        }
    }

    #if UNITY_EDITOR
    private void OnValidate()
    {
        if (faceRenderers.Length != 6)
        {
            System.Array.Resize(ref faceRenderers, 6);
            Debug.LogWarning("Redimensionado para 6 faces. Configure os SpriteRenderers!", gameObject);
        }
    }
    #endif
}