using UnityEngine;

namespace Badgewood
{
    /// <summary>Private font material for front-facing, depth-tested world lettering.</summary>
    [DisallowMultipleComponent]
    public sealed class CampWorldSign : MonoBehaviour
    {
        [Min(0f)] public float maximumViewingDistance;
        public Transform rangeAnchor;
        private static Shader worldShader;
        private TextMesh label;
        private Renderer textRenderer;
        private Material material;
        private Material originalMaterial;

        public static void Apply(TextMesh text, float distance = 0f, Transform anchor = null)
        {
            CampWorldSign sign = text.GetComponent<CampWorldSign>();
            if (sign == null) sign = text.gameObject.AddComponent<CampWorldSign>();
            sign.maximumViewingDistance = distance;
            sign.rangeAnchor = anchor;
            sign.InitializeMaterial(text);
            sign.RefreshMaterial();
        }

        private void OnEnable() { Font.textureRebuilt += FontRebuilt; }
        private void OnDisable() { Font.textureRebuilt -= FontRebuilt; }
        private void InitializeMaterial(TextMesh text)
        {
            if (material != null) return;
            label = text;
            textRenderer = text.GetComponent<Renderer>();
            if (textRenderer == null || text.font == null) return;
            if (worldShader == null) worldShader = Resources.Load<Shader>("CampWorldSign");
            if (worldShader == null) { Debug.LogError("Camp world-sign shader is missing.", this); return; }
            originalMaterial = textRenderer.sharedMaterial;
            material = new Material(worldShader) { name = text.name + " (world sign)" };
            textRenderer.sharedMaterial = material;
        }
        private void FontRebuilt(Font font) { if (label != null && font == label.font) RefreshMaterial(); }
        private void LateUpdate() { RefreshMaterial(); }
        private void RefreshMaterial()
        {
            if (material == null || label == null || label.font == null) return;
            material.mainTexture = label.font.material.mainTexture;
            Vector3 origin = rangeAnchor != null ? rangeAnchor.position : transform.position;
            material.SetVector("_VisibilityOrigin", new Vector4(origin.x, origin.y, origin.z, 1f));
            material.SetFloat("_MaxDistance", maximumViewingDistance);
        }
        private void OnDestroy()
        {
            Font.textureRebuilt -= FontRebuilt;
            if (textRenderer != null && textRenderer.sharedMaterial == material) textRenderer.sharedMaterial = originalMaterial;
            if (material != null) Destroy(material);
        }
    }
}
