using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerPiece : MonoBehaviour, IPointerClickHandler
{
    public string color;
    public int currentStep = -1;
    public bool isSelected = false;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        PlayerManager.Instance.SelectPiece(this);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        spriteRenderer.color = selected ? Color.yellow : originalColor;
    }
    public void Move(int steps)
    {   
        StartCoroutine(MoveSteps(steps));
    }
    System.Collections.IEnumerator MoveSteps(int steps)
    {
    for (int i = 0; i < steps; i++)
    {
        currentStep++;
        Transform nextPos = BoardManager.Instance.GetStep(color, currentStep);
        if (nextPos != null)
            transform.position = nextPos.position;

        yield return new WaitForSeconds(0.2f);
    }

    PlayerManager.Instance.NextTurn();
    }
}
