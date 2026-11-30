using UnityEngine;

public class FindableObject : MonoBehaviour
{
    [SerializeField] private string itemName;
    [SerializeField] private GameObject checkmark;

    public bool TryFind(out string foundName)
    {
        foundName = string.IsNullOrWhiteSpace(itemName)
            ? gameObject.name
            : itemName;

        if (!isActiveAndEnabled)
            return false;

        if (checkmark != null)
            checkmark.SetActive(true);

        gameObject.SetActive(false);
        return true;
    }
}