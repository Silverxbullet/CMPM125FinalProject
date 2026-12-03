using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerDig : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Terrain digTerrain;
    [SerializeField] private TerrainLayer dirtLayer;

    [SerializeField, Min(0.1f)] private float digRange = 20f;
    [SerializeField, Min(0.1f)] private float holeRadius = 2.5f;
    [SerializeField, Min(0.1f)] private float digDepth = 0.6f;

    public void ConfigureFrom(PlayerDig template, Camera camera)
    {
        playerCamera = camera; digTerrain = template.digTerrain; dirtLayer = template.dirtLayer;
        digRange = template.digRange; holeRadius = template.holeRadius; digDepth = template.digDepth;
    }

    private TerrainData ownedData;
    private void OnDestroy(){if(ownedData!=null)Destroy(ownedData);}

    private void Awake()
    {
        if (digTerrain == null)
            return;

        // Clone the terrain data so digging only affects this play session.
        TerrainData runtimeData = Instantiate(digTerrain.terrainData);
        ownedData = runtimeData;
        digTerrain.terrainData = runtimeData;

        if (digTerrain.TryGetComponent(out TerrainCollider terrainCollider))
            terrainCollider.terrainData = runtimeData;
    }

    private void Update()
    {
        if (!Badgewood.CampGameFlow.CanInteract || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
            return;

        if (playerCamera == null || digTerrain == null)
            return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (!Physics.Raycast(ray, out RaycastHit hit, digRange,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return;

        if (!(hit.collider is TerrainCollider) ||
            hit.collider.gameObject != digTerrain.gameObject)
            return;

        Dig(hit.point);
    }

    private void Dig(Vector3 hitPoint)
    {
        TerrainData data = digTerrain.terrainData;
        Vector3 localPoint = hitPoint - digTerrain.transform.position;
        Vector2 center = new Vector2(localPoint.x, localPoint.z);

        LowerTerrain(data, center);
        PaintDirt(data, center);
    }

    private void LowerTerrain(TerrainData data, Vector2 center)
    {
        int last = data.heightmapResolution - 1;
        float stepX = data.size.x / last;
        float stepZ = data.size.z / last;

        int minX = Mathf.Clamp(Mathf.FloorToInt((center.x - holeRadius) / stepX), 0, last);
        int maxX = Mathf.Clamp(Mathf.CeilToInt((center.x + holeRadius) / stepX), 0, last);
        int minZ = Mathf.Clamp(Mathf.FloorToInt((center.y - holeRadius) / stepZ), 0, last);
        int maxZ = Mathf.Clamp(Mathf.CeilToInt((center.y + holeRadius) / stepZ), 0, last);

        float[,] heights = data.GetHeights(minX, minZ, maxX - minX + 1, maxZ - minZ + 1);
        float depth = digDepth / data.size.y;
        bool changed = false;

        for (int z = 0; z < heights.GetLength(0); z++)
        {
            for (int x = 0; x < heights.GetLength(1); x++)
            {
                Vector2 point = new Vector2((minX + x) * stepX, (minZ + z) * stepZ);
                float distance = Vector2.Distance(point, center);

                if (distance >= holeRadius)
                    continue;

                float strength = 1f - Mathf.SmoothStep(0f, 1f, distance / holeRadius);
                float original = heights[z, x];
                float lowered = Mathf.Max(0f, original - depth * strength);

                heights[z, x] = lowered;
                changed |= lowered < original;
            }
        }

        if (changed)
            data.SetHeights(minX, minZ, heights);
    }

    private void PaintDirt(TerrainData data, Vector2 center)
    {
        if (dirtLayer == null)
            return;

        int dirtIndex = System.Array.IndexOf(data.terrainLayers, dirtLayer);

        if (dirtIndex < 0)
            return;

        float stepX = data.size.x / data.alphamapWidth;
        float stepZ = data.size.z / data.alphamapHeight;

        int minX = Mathf.Clamp(Mathf.FloorToInt((center.x - holeRadius) / stepX),
            0, data.alphamapWidth - 1);
        int maxX = Mathf.Clamp(Mathf.FloorToInt((center.x + holeRadius) / stepX),
            0, data.alphamapWidth - 1);
        int minZ = Mathf.Clamp(Mathf.FloorToInt((center.y - holeRadius) / stepZ),
            0, data.alphamapHeight - 1);
        int maxZ = Mathf.Clamp(Mathf.FloorToInt((center.y + holeRadius) / stepZ),
            0, data.alphamapHeight - 1);

        float[,,] paint = data.GetAlphamaps(minX, minZ, maxX - minX + 1, maxZ - minZ + 1);
        float dirtRadius = holeRadius * 0.8f;

        for (int z = 0; z < paint.GetLength(0); z++)
        {
            for (int x = 0; x < paint.GetLength(1); x++)
            {
                Vector2 point = new Vector2(
                    (minX + x + 0.5f) * stepX,
                    (minZ + z + 0.5f) * stepZ);

                float distance = Vector2.Distance(point, center);

                if (distance >= dirtRadius)
                    continue;

                for (int layer = 0; layer < paint.GetLength(2); layer++)
                {
                    paint[z, x, layer] = layer == dirtIndex ? 1f : 0f;
                }
            }
        }

        data.SetAlphamaps(minX, minZ, paint);
    }
}