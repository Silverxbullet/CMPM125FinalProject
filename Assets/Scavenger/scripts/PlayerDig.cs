using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerDig : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Renderer grassRenderer;
    [SerializeField] private Collider grassCollider;
    [SerializeField, Min(0.1f)] private float digRange = 5f;
    [SerializeField, Min(0.1f)] private float holeRadius = 0.75f;

    private static readonly int HoleCenter = Shader.PropertyToID("_HoleCenter");
    private static readonly int HoleRadius = Shader.PropertyToID("_HoleRadius");

    private MaterialPropertyBlock grassProperties;

    private void Awake()
    {
        grassProperties = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (!Physics.Raycast(ray, out RaycastHit hit, digRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            hit.collider != grassCollider)
            return;

        grassRenderer.GetPropertyBlock(grassProperties);
        grassProperties.SetVector(
            HoleCenter, new Vector4(hit.point.x, hit.point.z, 0f, 0f));
        grassProperties.SetFloat(HoleRadius, holeRadius);
        grassRenderer.SetPropertyBlock(grassProperties);
    }
}