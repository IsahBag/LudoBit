using UnityEngine;

public class PopOut : MonoBehaviour
{
    public GameObject popupRoot;

    public void Fechar()
    {
        Destroy(popupRoot);
    }
}
