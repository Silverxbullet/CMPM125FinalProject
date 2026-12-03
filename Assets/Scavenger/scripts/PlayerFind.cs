using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFind : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField, Min(0.1f)] private float findRange = 3f;

    public float FindRange => findRange;
    public void Configure(Camera camera, float range) { playerCamera = camera; findRange = range; }

    public int FoundCount { get; private set; }

    private void Update()
    {
        if (!Badgewood.CampGameFlow.CanInteract || playerCamera == null ||
            Keyboard.current == null ||
            !Keyboard.current.eKey.wasPressedThisFrame)
        {
            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (!Physics.Raycast(ray, out RaycastHit hit, findRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            return;
        }

        FindableObject item = hit.collider.GetComponentInParent<FindableObject>();

        if (item == null || !item.TryFind(out string itemName))
            return;

        FoundCount++;
        Debug.Log($"Found {itemName}! Total found: {FoundCount}");
    }
}