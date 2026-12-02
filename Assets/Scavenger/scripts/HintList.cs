using UnityEngine;
using UnityEngine.InputSystem;

public class HintList : MonoBehaviour
{
    [SerializeField] private GameObject hintOverlay;

    private void Update()
    {
        if (hintOverlay == null || Keyboard.current == null)
            return;

        if (Keyboard.current.qKey.wasPressedThisFrame)
            hintOverlay.SetActive(!hintOverlay.activeSelf);
    }
}