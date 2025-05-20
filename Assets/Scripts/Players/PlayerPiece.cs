using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerPiece : MonoBehaviour, IPointerClickHandler
{
    public string color;
    public int currentStep = -1;
    public bool isSelected = false;

    public Vector3 startPosition;
    public BonusSystem bonusSystem;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    void Start()
    {
        startPosition = transform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;
    }

    public void SetSkin(string skinName = "Standard")
    {
        var sprite = SkinManager.LoadPawnSprite(skinName, color);
        if (sprite != null)
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            spriteRenderer.sprite = sprite;
        }
        else
        {
            Debug.LogError($"Não foi possível carregar o sprite para skin '{skinName}' e cor '{color}'.");
        }
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        Debug.Log("Clicou na peça");
        PlayerManager.Instance.SelectPiece(this);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        spriteRenderer.color = selected ? Color.yellow : originalColor;
    }

    public void Move(int steps, string next = null)
    {
        StartCoroutine(MoveSteps(bonusSystem.applyExtraStepForPawn(steps), next));
    }

    public Vector3 GetStartPosition()
    {
        Debug.Log("Parent Position = " + transform.parent.position);
        return transform.parent.position;
    }

    System.Collections.IEnumerator MoveSteps(int steps, string next = null)
    {
        for (int i = 0; i < steps; i++)
        {
            int nextStep = currentStep + 1;
            Transform nextPos = BoardManager.Instance.GetStep(color, nextStep);

            if (nextPos == null) break;

            if (PlayerManager.Instance.IsBlockedByEnemy(nextPos, color))
            {
                Debug.Log("Movimento bloqueado por inimigos!");
                break;
            }

            currentStep++;
            transform.position = nextPos.position;
            yield return new WaitForSeconds(0.2f);
        }

        PlayerManager.Instance.CheckCapture(this);
        PlayerManager.Instance.NextTurn(next);
    }
}