using UnityEditor;
using UnityEngine;

public class BonusBackground : MonoBehaviour
{
    public static BonusBackground instance;

    public Sprite[] spriteArray;

    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = gameObject.GetComponent<SpriteRenderer>();
    }

    public void changeSprite(int sprite)
    {
        spriteRenderer.sprite = spriteArray[sprite];
    }
}
