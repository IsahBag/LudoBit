using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.VersionControl;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerPiece : MonoBehaviour, IPointerClickHandler
{
    public string color;
    public int currentStep = -1;
    public bool isSelected = false;
    public string skinName;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalColor = spriteRenderer.color;
        SetSkin();
    }

    void SetSkin()
    {
      #if UNITY_EDITOR
      spriteRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Peoes/" + this.skinName);
      #endif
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

    public Vector3 GetStartPosition()
    {
        return transform.parent.position;
    }

    System.Collections.IEnumerator MoveSteps(int steps)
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
        PlayerManager.Instance.NextTurn();
    }
}