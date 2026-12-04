using System;
using UnityEngine;
using FMODUnity;
using FMOD.Studio;

public class PlayerFootstepSystem : MonoBehaviour
{
    [Serializable]
    private class SurfaceData
    {
        public string parameterLabel;

        public Texture[] textures = Array.Empty<Texture>();
        public Material[] materials = Array.Empty<Material>();

        public bool ContainsTexture(Texture texture)
        {
            return texture != null && Array.IndexOf(textures, texture) >= 0;
        }

        public bool ContainsMaterial(Material material)
        {
            return material != null && Array.IndexOf(materials, material) >= 0;
        }
    }

    [Header("FMOD")]
    [SerializeField] private EventReference footstepEvent;
    [SerializeField] private string parameterName = "Intensidade";

    [Header("Footstep Settings")]
    [SerializeField, Min(0.01f)]
    private float stepInterval = 0.45f;

    [SerializeField, Min(0.01f)]
    private float minMovementSpeed = 0.2f;

    [Header("Surface Detection")]
    [SerializeField] private LayerMask groundMask = ~0;

    [SerializeField, Min(0.01f)]
    private float raycastDistance = 1f;

    [SerializeField] private CapsuleCollider playerCollider;

    [SerializeField, Min(0f)]
    private float raycastOriginOffset = 0.02f;

    [Header("Surface Configuration")]
    [SerializeField] private SurfaceData dirt = new SurfaceData
    {
        parameterLabel = "Fraco"
    };

    [SerializeField] private SurfaceData snow = new SurfaceData
    {
        parameterLabel = "Médio"
    };

    [SerializeField] private SurfaceData wood = new SurfaceData
    {
        parameterLabel = "Forte"
    };

    [Header("Debug")]
    [SerializeField] private bool debugMode = false;

    private float stepCooldown;

    private Vector3 previousPosition;
    private bool hasPreviousPosition;

    [SerializeField, Min(0.01f)]
    private float debugLogInterval = 1f;

    private float debugLogTimer;

    private void Awake()
    {
        if (playerCollider == null)
        {
            playerCollider = GetComponent<CapsuleCollider>();
        }
    }

    private void OnEnable()
    {
        ResetTracking();
    }

    public void ResetTracking()
    {
        stepCooldown = 0f;
        debugLogTimer = 0f;
        hasPreviousPosition = false;
    }

    public void Tick( Vector3 playerPosition,bool isGrounded, bool hasMovementInput)
    {
        if (!isActiveAndEnabled)
            return;

        UpdateSurfaceDebug(isGrounded);

        stepCooldown = Mathf.Max(
            0f,
            stepCooldown - Time.fixedDeltaTime
        );

        if (!hasPreviousPosition)
        {
            previousPosition = playerPosition;
            hasPreviousPosition = true;
            return;
        }

        Vector3 displacement = playerPosition - previousPosition;

        previousPosition = playerPosition;

        displacement.y = 0f;

        float horizontalSpeed =
            displacement.magnitude / Time.fixedDeltaTime;

        if (!isGrounded ||
            !hasMovementInput ||
            horizontalSpeed < minMovementSpeed)
        {
            return;
        }

        if (stepCooldown > 0f)
            return;

        stepCooldown = stepInterval;

        TryPlayFootstep();
    }

    private void TryPlayFootstep()
    {
        if (!TryRaycastGround(out RaycastHit hit))
            return;

        SurfaceData surface = DetectSurface(hit);

        if (surface == null)
            return;

        PlayFootstep(surface, hit.point);
    }

    private SurfaceData DetectSurface(RaycastHit hit)
    {
        if (hit.collider is TerrainCollider terrainCollider)
        {
            Texture texture = GetDominantTerrainTexture(
                terrainCollider,
                hit.point
            );

            return FindSurface(null, texture);
        }

        Material material = GetHitMaterial(hit);

        if (material == null)
            return null;

        return FindSurface(material, material.mainTexture);
    }

    private SurfaceData FindSurface(Material material, Texture texture)
    {
        if (dirt.ContainsMaterial(material))
            return dirt;

        if (snow.ContainsMaterial(material))
            return snow;

        if (wood.ContainsMaterial(material))
            return wood;

        if (dirt.ContainsTexture(texture))
            return dirt;

        if (snow.ContainsTexture(texture))
            return snow;

        if (wood.ContainsTexture(texture))
            return wood;

        return null;
    }

    private Texture GetDominantTerrainTexture( TerrainCollider terrainCollider, Vector3 worldPosition)
    {
        TerrainData terrainData = terrainCollider.terrainData;

        if (terrainData == null)
            return null;

        TerrainLayer[] terrainLayers = terrainData.terrainLayers;

        if (terrainLayers == null || terrainLayers.Length == 0)
            return null;

        Vector3 localPosition = terrainCollider.transform.InverseTransformPoint(
                worldPosition
            );

        float normalizedX = localPosition.x / terrainData.size.x;
        float normalizedZ = localPosition.z / terrainData.size.z;

        int x = Mathf.Clamp( Mathf.FloorToInt( normalizedX * terrainData.alphamapWidth ), 0, terrainData.alphamapWidth - 1);

        int z = Mathf.Clamp(Mathf.FloorToInt( normalizedZ * terrainData.alphamapHeight), 0, terrainData.alphamapHeight - 1 );

        float[,,] alphamaps = terrainData.GetAlphamaps(x, z, 1, 1);

        int dominantLayer = -1;
        float highestWeight = 0f;

        for (int i = 0; i < alphamaps.GetLength(2); i++)
        {
            float weight = alphamaps[0, 0, i];

            if (weight > highestWeight)
            {
                highestWeight = weight;
                dominantLayer = i;
            }
        }

        if (dominantLayer < 0 ||
            dominantLayer >= terrainLayers.Length)
        {
            return null;
        }

        TerrainLayer layer = terrainLayers[dominantLayer];

        return layer != null ? layer.diffuseTexture : null;
    }

    private Vector3 GetRaycastOrigin()
    {
        Bounds bounds = playerCollider.bounds;

        return new Vector3(
            bounds.center.x,
            bounds.min.y + raycastOriginOffset,
            bounds.center.z
        );
    }

    private bool TryRaycastGround(out RaycastHit hit)
    {
        hit = default;

        if (playerCollider == null)
            return false;

        Vector3 origin = GetRaycastOrigin();

        bool hasHit = Physics.Raycast(
            origin,
            Vector3.down,
            out hit,
            raycastDistance,
            groundMask,
            QueryTriggerInteraction.Ignore
        );

        if (debugMode)
        {
            Debug.DrawRay(
                origin,
                Vector3.down * raycastDistance,
                hasHit ? Color.green : Color.red,
                stepInterval
            );
        }

        return hasHit;
    }

    private Material GetHitMaterial(RaycastHit hit)
    {
        Renderer surfaceRenderer = hit.collider.GetComponentInParent<Renderer>();

        if (surfaceRenderer == null)
            return null;

        Material[] materials = surfaceRenderer.sharedMaterials;

        if (materials.Length == 0)
            return null;

        // Objetos que possuem apenas um material.
        if (materials.Length == 1)
            return materials[0];

        // Objetos com múltiplos materiais e MeshCollider.
        if (hit.collider is not MeshCollider meshCollider || meshCollider.convex ||
            hit.triangleIndex < 0)
        {
            return null;
        }

        Mesh mesh = meshCollider.sharedMesh;

        MeshFilter meshFilter =
            surfaceRenderer.GetComponent<MeshFilter>();

        if (mesh == null || meshFilter == null || meshFilter.sharedMesh != mesh)
        {
            return null;
        }

        int triangleIndex = hit.triangleIndex;

        for (int i = 0; i < mesh.subMeshCount; i++)
        {
            if (mesh.GetTopology(i) != MeshTopology.Triangles)
                return null;

            int triangleCount =
                (int)mesh.GetIndexCount(i) / 3;

            if (triangleIndex < triangleCount)
            {
                return i < materials.Length ? materials[i] : null;
            }

            triangleIndex -= triangleCount;
        }

        return null;
    }

    private string GetSurfaceName(SurfaceData surface)
    {
        if (surface == dirt)
            return "Terra";

        if (surface == snow)
            return "Neve";

        if (surface == wood)
            return "Madeira";

        return "Desconhecida";
    }

    private void UpdateSurfaceDebug(bool isGrounded)
    {
        if (!debugMode)
            return;

        debugLogTimer += Time.fixedDeltaTime;

        if (debugLogTimer < debugLogInterval)
            return;

        debugLogTimer -= debugLogInterval;

        if (!isGrounded)
        {
            Debug.Log("[Footstep] Player fora do chão.");
            return;
        }

        if (!TryRaycastGround(out RaycastHit hit))
        {
            Debug.Log("[Footstep] Nenhuma superfície atingida.");
            return;
        }

        SurfaceData surface = DetectSurface(hit);

        if (surface == null)
        {
            Debug.Log(
                $"[Footstep] Superfície desconhecida | " +
                $"Objeto: {hit.collider.name}"
            );

            return;
        }

        Debug.Log(
            $"[Footstep] Superfície: {GetSurfaceName(surface)} | " +
            $"Intensidade: {surface.parameterLabel} | " +
            $"Objeto: {hit.collider.name}"
        );
    }

    private void PlayFootstep( SurfaceData surface, Vector3 position)
    {
        if (footstepEvent.IsNull)
            return;

        EventInstance instance =  RuntimeManager.CreateInstance(footstepEvent);

        instance.set3DAttributes(
            RuntimeUtils.To3DAttributes(position)
        );

        FMOD.RESULT result =
            instance.setParameterByNameWithLabel(
                parameterName,
                surface.parameterLabel,
                true
            );

        if (result != FMOD.RESULT.OK)
        {
            Debug.LogWarning(
                $"Footstep: erro ao configurar parâmetro " +
                $"'{parameterName}' com valor " +
                $"'{surface.parameterLabel}': {result}"
            );

            instance.release();
            return;
        }

        instance.start();
        instance.release();

        if (debugMode)
        {
            Debug.Log($"Footstep: {surface.parameterLabel}");
        }
    }


}