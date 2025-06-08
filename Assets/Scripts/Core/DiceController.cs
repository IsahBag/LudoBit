using Unity.Netcode;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System;

public class DiceController : NetworkBehaviour
{
    [Header("Configurações")]
    [SerializeField] private float rollAnimationSpeed = 0.1f;

    [Header("Efeito Hover")]
    [SerializeField] private Color hoverColor = new Color(1.2f, 1.2f, 1f);
    [SerializeField] private float hoverScaleFactor = 1.1f;

    [Header("Referências")]
    [SerializeField] private List<SpriteRenderer> faceRenderers = new List<SpriteRenderer>();

    [Header("Controle de Debug")]
    [Tooltip("Se marcado, o dado usará o valor definido em 'valorManualDoDado' em vez de um valor aleatório.")]
    [SerializeField] private bool ativarControleManual = false;

    [Tooltip("O valor que o dado terá quando o controle manual estiver ativo. Deve ser entre 1 e 6.")]
    [Range(1, 6)]
    [SerializeField] private int valorManualDoDado = 6;

    private NetworkVariable<int> currentValue = new NetworkVariable<int>(1);
    private NetworkVariable<bool> isRolling = new NetworkVariable<bool>(false);
    // private NetworkVariable<ulong> ownerClientId = new NetworkVariable<ulong>(); // This seems unused if OwnerClientId property is used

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
        diceCollider.enabled = IsOwner;

        LoadAndConfigureFaces();
        UpdateActiveFace(6); // Show face 6 initially

        currentValue.OnValueChanged += OnDiceValueChanged;
        isRolling.OnValueChanged += OnRollingStateChanged;
    }

    public override void OnNetworkDespawn()
    {
        currentValue.OnValueChanged -= OnDiceValueChanged;
        isRolling.OnValueChanged -= OnRollingStateChanged;
    }

    private void OnDiceValueChanged(int previousValue, int newValue)
    {
        UpdateActiveFace(newValue); // Update visual to the final dice value
    }

    private void OnRollingStateChanged(bool previousValue, bool newValue)
    {
        // When isRolling becomes true, clients (and server as client) start visual animation.
        // The server separately controls the actual roll logic and duration.
        if (newValue && IsClient) // newValue is true, meaning rolling has started
        {
            StartCoroutine(RollAnimationCoroutine_VisualOnly());
        }
    }

    private void LoadAndConfigureFaces()
    {
        if (!IsSpawned) return;

        // Uses the NetworkObject's OwnerClientId to fetch skin info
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
                Debug.LogWarning($"SpriteRenderer da face {i + 1} é nulo no DiceController de {gameObject.name}.");
            }
        }
    }

    private void Update()
    {
        if (!IsOwner) return;

        // Check if it's this player's turn AND they are not supposed to be moving a pawn
        if (LudoGameManager.Instance == null ||
            LudoGameManager.Instance.GetCurrentPlayerTurnId() != OwnerClientId ||
            LudoGameManager.Instance.needsToMovePawn.Value) // Player needs to act on a previous roll
        {
            return;
        }

        HandleHoverAndClick();

        // The DetectClickedObject2D logic seems for general debug, keeping it as is.
        if (Input.GetMouseButtonDown(0))
        {
            DetectClickedObject2D();
        }
    }

    void DetectClickedObject2D()
    {
        Vector2 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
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
        isRolling.Value = true; // This will trigger OnRollingStateChanged on all clients to start visual animation
        StartCoroutine(RollAnimationCoroutine_ServerLogic()); // Server starts its own logic coroutine
    }

    // Coroutine for visual animation on clients (and server acting as client)
    private IEnumerator RollAnimationCoroutine_VisualOnly()
    {
        float visualDuration = 1.5f; // Can be same as server or slightly different
        float elapsed = 0f;
        while (isRolling.Value && elapsed < visualDuration) // Stop if server finishes roll early
        {
            int randomFace = UnityEngine.Random.Range(0, 6);
            UpdateActiveFace(randomFace + 1);
            yield return new WaitForSeconds(rollAnimationSpeed);
            elapsed += rollAnimationSpeed;
        }
        // The final face will be set by currentValue.OnValueChanged
    }

    // Coroutine for server-side dice roll logic
    private IEnumerator RollAnimationCoroutine_ServerLogic()
    {
        float duration = 1.5f;

        yield return new WaitForSeconds(duration);
        
        PlayDiceRollSoundClientRpc();

        // --- INÍCIO DA LÓGICA DE DEBUG ---

        // Esta lógica só roda no servidor
        if (ativarControleManual)
        {
            // Se o controle manual estiver ativo, usa o valor que definimos
            currentValue.Value = valorManualDoDado;
            Debug.LogWarning($"[DADO DEBUG] Controle manual ATIVO. Forçando o valor: {currentValue.Value}");
        }
        else
        {
            // Se não, usa a lógica aleatória original
            currentValue.Value = UnityEngine.Random.Range(1, 7);
        }

        // --- FIM DA LÓGICA DE DEBUG ---

        // IMPORTANT: Call LGM to process result BEFORE setting isRolling to false,
        // so LGM knows the roll value that corresponds to this "action phase".
        LudoGameManager.Instance.ProcessDiceRollResult(currentValue.Value);
        isRolling.Value = false; // This will stop client animations & update dice via OnValueChanged.
    }

    [ClientRpc]
    private void PlayDiceRollSoundClientRpc()
    {
        SoundManager.Instance.PlaySomDeRolagemDoDado();
    }

    private void UpdateActiveFace(int faceIndex)
    {
        for (int i = 0; i < faceRenderers.Count; i++)
        {
            if (faceRenderers[i] == null) continue;
            bool isActive = (i == faceIndex - 1);
            faceRenderers[i].gameObject.SetActive(isActive);
            faceRenderers[i].color = originalColors[i]; // Reset color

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
            faceRenderers.AddRange(GetComponentsInChildren<SpriteRenderer>().Skip(1));
            if (faceRenderers.Count != 6)
            {
                Debug.LogWarning("A lista 'faceRenderers' não tem 6 elementos. Configure no Inspector!", gameObject);
            }
        }
        if (originalColors == null || originalColors.Length != 6)
        {
            originalColors = new Color[6];
        }
    }
#endif
}