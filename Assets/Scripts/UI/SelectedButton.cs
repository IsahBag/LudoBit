using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class LockSelectedButton : MonoBehaviour
{
    private GameObject lastSelected;
    public GameObject defaultButton;

    void Start()
    {
        if (defaultButton != null)
        {
            EventSystem.current.SetSelectedGameObject(defaultButton);
            lastSelected = defaultButton;
        }
    }

    void Update()
    {
        if (EventSystem.current.currentSelectedGameObject != null)
        {
            lastSelected = EventSystem.current.currentSelectedGameObject;
        }
        else if (lastSelected != null)
        {
            // Restore selection if it was cleared by clicking outside
            EventSystem.current.SetSelectedGameObject(lastSelected);
        }
    }
}