using UnityEngine;

public class PopUp : MonoBehaviour
{
    public GameObject popupPrefab;

    public void ShowPopup()
    {
        Canvas sceneCanvas = FindObjectOfType<Canvas>();
        if (sceneCanvas == null)
        {
            Debug.LogError("No Canvas found in the scene!");
            return;
        }

        GameObject popup = Instantiate(popupPrefab, sceneCanvas.transform);
        popup.transform.SetAsLastSibling();

        //NormalizeRectTransform(popup.transform);
    }
}
/*private void NormalizeRectTransform(Transform parent)
{
    foreach (RectTransform rt in parent.GetComponentsInChildren<RectTransform>(true))
    {
        rt.localScale = Vector3.one;
        if (rt != parent)
        {
            rt.anchoredPosition3D = Vector3.zero;
            rt.localRotation = Quaternion.identity;

            if (rt.sizeDelta == Vector2.zero)
            {
                rt.sizeDelta = new Vector2(1920, 1080);
            }
        }
    }
}
}*/