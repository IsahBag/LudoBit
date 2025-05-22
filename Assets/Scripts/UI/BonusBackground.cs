using UnityEngine;
using UnityEngine.UI;

public class BonusBackground : MonoBehaviour
{
    public static BonusBackground instance;

    public Sprite[] spriteArray;

    private Image imageBase;

    void Start()
    {
        imageBase = gameObject.GetComponent<Image>();
    }

    public void changeSprite(int imageIndex)
    {
        imageBase.sprite = spriteArray[imageIndex];
    }
}
