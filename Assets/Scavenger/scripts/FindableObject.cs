using UnityEngine;

public class FindableObject : MonoBehaviour
{
    [SerializeField] private string itemName;
    [SerializeField] private GameObject checkmark;

    public string PersistentId => string.IsNullOrWhiteSpace(itemName) ? gameObject.name : itemName;

    public bool TryFind(out string foundName)
    {
        foundName = string.IsNullOrWhiteSpace(itemName)
            ? gameObject.name
            : itemName;

        if (!isActiveAndEnabled || !Badgewood.CampGameFlow.CanInteract)
            return false;

        if (checkmark != null)
            checkmark.SetActive(true);

        if (Badgewood.CampGameFlow.Instance != null) Badgewood.CampGameFlow.Instance.RegisterScavengerItem(PersistentId);
        gameObject.SetActive(false);
        return true;
    }
}