using UnityEngine;
using System.Collections.Generic;

public class DesertTerrainGenerator : MonoBehaviour
{
    [Header("Terrain Reference")]
    public Terrain desertTerrain;

    [Header("Generation Settings")]
    public int seed = 54321;
    public float baseHeight = 10f;
    public float sandVariation = 2f;

    [Header("Main Sludge Lake")]
    [Range(0.15f, 0.4f)]
    public float lakeCentre = 0.25f;

    public float lakeHalfWidth = 0.14f;
    public float lakeFloorHeight = 2.5f;
    public float sludgeSurfaceHeight = 5f;
    public float lakeBankWidth = 0.035f;
    public float lakeIrregularity = 0.035f;
    [Range(0.1f, 0.45f)]
    public float lakeHalfLength = 0.32f;

    [Header("Small Dunes")]
    public int smallDuneCount = 20;
    public float smallDuneMinHeight = 3f;
    public float smallDuneMaxHeight = 8f;

    [Header("Medium Dunes")]
    public int mediumDuneCount = 8;
    public float mediumDuneMinHeight = 10f;
    public float mediumDuneMaxHeight = 20f;

    [Header("Giant Dunes")]
    public int giantDuneCount = 3;
    public float giantDuneMinHeight = 35f;
    public float giantDuneMaxHeight = 45f;

    [Header("Secondary Sludge Pools")]
    public int poolCount = 18;
    public float minPoolWidth = 1.5f;
    public float maxPoolWidth = 8f;
    public float poolDepth = 2f;

    [Header("Island Shoreline")]
    public float oceanHeight = 0.7211f;
    public float shoreWidth = 12f;
    public float shoreIrregularity = 5f;

    [Header("Procedural Texture Painting")]
    public bool paintTextures = true;
    [Range(0.01f, 0.5f)]
    public float lakeContaminationWidth = 0.15f;
    [Range(0.1f, 2f)]
    public float poolContaminationWidth = 0.6f;
    [Range(0f, 0.3f)]
    public float contaminationIrregularity = 0.08f;
    public float contaminationNoiseScale = 0.12f;

    [Header("Sludge Surface Generation")]
    public bool generateSludge = true;
    public Material sludgeMaterial;
    [Range(32, 256)]
    public int sludgeMeshSegments = 128;
    [Range(1f, 1.5f)]
    public float sludgeSurfaceExpansion = 1.05f;

    private struct Dune
    {
        public Vector2 centre;
        public float height;
        public float width;
        public float length;
        public float angle;
    }

    [System.Serializable]
    public struct SludgePool
    {
        public Vector2 centre;
        public float radiusX;
        public float radiusZ;
        public float surfaceHeight;
    }

    [SerializeField]
    private List<SludgePool> generatedPools =
        new List<SludgePool>();

    private List<Dune> dunes = new List<Dune>();

    public IReadOnlyList<SludgePool> GeneratedPools
        => generatedPools;

    [ContextMenu("Generate Desert")]
    public void GenerateDesert()
    {
        if (desertTerrain == null)
        {
            Debug.LogError("Assign DesertTerrain first.");
            return;
        }

        TerrainData data = desertTerrain.terrainData;

#if UNITY_EDITOR
        UnityEditor.Undo.RegisterCompleteObjectUndo(
            data, "Generate Desert V2");

        UnityEditor.Undo.RecordObject(
            this, "Generate Desert V2");
#endif

        System.Random random = new System.Random(seed);

        dunes.Clear();
        generatedPools.Clear();

        CreateDunes(
            random, data.size,
            smallDuneCount,
            smallDuneMinHeight,
            smallDuneMaxHeight,
            5f, 12f, 9f, 20f);

        CreateDunes(
            random, data.size,
            mediumDuneCount,
            mediumDuneMinHeight,
            mediumDuneMaxHeight,
            14f, 24f, 22f, 38f);

        CreateDunes(
            random, data.size,
            giantDuneCount,
            giantDuneMinHeight,
            giantDuneMaxHeight,
            30f, 42f, 40f, 60f);

        CreatePools(random, data.size);

        int resolution = data.heightmapResolution;

        float[,] heights =
            new float[resolution, resolution];

        float localOceanHeight =
            oceanHeight - desertTerrain.transform.position.y;

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float u = x / (float)(resolution - 1);
                float v = z / (float)(resolution - 1);

                Vector2 point = new Vector2(
                    u * data.size.x,
                    v * data.size.z);

                float height = GetSandHeight(point);

                // Carve the main sludge lake.
                float lakeX = (u - 0.5f) / lakeHalfLength;

                float lakeZ =
                    (v - GetLakeCentre(u)) / lakeHalfWidth;

                float lakeDistance = Mathf.Sqrt(
                    lakeX * lakeX + lakeZ * lakeZ);

                float lakeBlend = Mathf.SmoothStep(
                    0f, 1f,
                    Mathf.InverseLerp(
                        1f,
                        1f + lakeBankWidth / lakeHalfWidth,
                        lakeDistance));

                height = Mathf.Lerp(
                    lakeFloorHeight,
                    height,
                    lakeBlend);

                // Carve smaller sludge pools.
                foreach (SludgePool pool in generatedPools)
                {
                    float dx =
                        (point.x - pool.centre.x)
                        / pool.radiusX;

                    float dz =
                        (point.y - pool.centre.y)
                        / pool.radiusZ;

                    float distance =
                        Mathf.Sqrt(dx * dx + dz * dz);

                    if (distance < 1.4f)
                    {
                        float blend = Mathf.SmoothStep(
                            0f, 1f,
                            Mathf.InverseLerp(
                                0.65f, 1.4f, distance));

                        float floor =
                            pool.surfaceHeight - poolDepth;

                        height = Mathf.Lerp(
                            floor, height, blend);
                    }
                }

                // Flatten safe entrance and exit areas.
                height = FlattenArea(
                    point, height,
                    new Vector2(
                        data.size.x * 0.5f,
                        data.size.z * 0.07f),
                    8f, 14f, baseHeight);

                height = FlattenArea(
                    point, height,
                    new Vector2(
                        data.size.x * 0.5f,
                        data.size.z * 0.92f),
                    8f, 14f, baseHeight);

                // Shape the island shoreline.
                float edgeDistance = Mathf.Min(
                    Mathf.Min(point.x,
                        data.size.x - point.x),
                    Mathf.Min(point.y,
                        data.size.z - point.y));

                float edgeNoise = Mathf.PerlinNoise(
                    u * 7f + seed * 0.01f,
                    v * 7f + seed * 0.01f);

                float coastWidth = shoreWidth
                    + edgeNoise * shoreIrregularity;

                float coastBlend = Mathf.SmoothStep(
                    0f, 1f,
                    Mathf.InverseLerp(
                        0f, coastWidth, edgeDistance));

                height = Mathf.Lerp(
                    Mathf.Max(0f, localOceanHeight - 0.5f),
                    height,
                    coastBlend);

                heights[z, x] = Mathf.Clamp01(
                    height / data.size.y);
            }
        }

        data.SetHeights(0, 0, heights);
        if (paintTextures)
        {
            PaintDesertTextures(data);
        }
        if (generateSludge)
        {
            GenerateSludgeSurfaces(data);
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(data);
        UnityEditor.EditorUtility.SetDirty(this);
#endif

        Debug.Log(
            "Desert V2 generated. Dunes: "
            + dunes.Count
            + ", Sludge pools: "
            + generatedPools.Count);
    }

    private void CreateDunes(
    System.Random random,
    Vector3 size,
    int count,
    float minHeight,
    float maxHeight,
    float minWidth,
    float maxWidth,
    float minLength,
    float maxLength)
    {
        bool isSmallDune = maxHeight <= 8f;

        int created = 0;
        int attempts = 0;

        while (created < count && attempts < count * 100)
        {
            attempts++;

            float u = RandomRange(random, 0.12f, 0.88f);

            float v = isSmallDune
                ? RandomRange(random, 0.08f, 0.88f)
                : RandomRange(random, 0.48f, 0.86f);

            Vector2 centre = new Vector2(
                u * size.x,
                v * size.z);

            float height = RandomRange(
                random, minHeight, maxHeight);

            float width = RandomRange(
                random, minWidth, maxWidth);

            float length = RandomRange(
                random, minLength, maxLength);

            float angle = RandomRange(
                random, -40f, 40f) * Mathf.Deg2Rad;

            // Keep dune centres away from the main lake.
            float lakeX =
                (u - 0.5f) / lakeHalfLength;

            float lakeZ =
                (v - GetLakeCentre(u)) / lakeHalfWidth;

            float lakeDistance = Mathf.Sqrt(
                lakeX * lakeX + lakeZ * lakeZ);

            if (lakeDistance < 1.4f)
                continue;

            // Protect the entrance and exit areas.
            Vector2 entrance = new Vector2(
                size.x * 0.5f, size.z * 0.07f);

            Vector2 exit = new Vector2(
                size.x * 0.5f, size.z * 0.92f);

            if (Vector2.Distance(centre, entrance) < 18f ||
                Vector2.Distance(centre, exit) < 18f)
                continue;

            // Prevent excessive clustering.
            bool overlaps = false;

            foreach (Dune existing in dunes)
            {
                float spacing =
                    (width + existing.width) * 0.65f;

                if (Vector2.Distance(
                    centre, existing.centre) < spacing)
                {
                    overlaps = true;
                    break;
                }
            }

            if (overlaps)
                continue;

            dunes.Add(new Dune
            {
                centre = centre,
                height = height,
                width = width,
                length = length,
                angle = angle
            });

            created++;
        }
    }

    private float GetSandHeight(Vector2 point)
    {
        float offset = seed * 0.013f;

        float noise = Mathf.PerlinNoise(
            point.x * 0.035f + offset,
            point.y * 0.035f + offset);

        float height = baseHeight
            + noise * sandVariation;

        float highestDune = 0f;

        foreach (Dune dune in dunes)
        {
            Vector2 delta = point - dune.centre;

            float cos = Mathf.Cos(dune.angle);
            float sin = Mathf.Sin(dune.angle);

            float across =
                delta.x * cos - delta.y * sin;

            float along =
                delta.x * sin + delta.y * cos;

            // Curve the dune ridge.
            across += Mathf.Sin(
                along / dune.length * Mathf.PI)
                * dune.width * 0.2f;

            // Create a gradual windward slope
            // and a steeper opposite slope.
            float slopeWidth = across < 0f
                ? dune.width * 1.3f
                : dune.width * 0.65f;

            float distance = Mathf.Sqrt(
                Mathf.Pow(across / slopeWidth, 2f)
                + Mathf.Pow(along / dune.length, 2f));

            float influence =
                Mathf.Clamp01(1f - distance);

            influence = Mathf.SmoothStep(
                0f, 1f, influence);

            highestDune = Mathf.Max(
                highestDune,
                influence * dune.height);
        }

        return height + highestDune;
    }

    private void CreatePools(
        System.Random random, Vector3 size)
    {
        int attempts = 0;

        while (generatedPools.Count < poolCount
            && attempts < poolCount * 100)
        {
            attempts++;

            Vector2 centre = new Vector2(
                RandomRange(random, 0.12f, 0.88f)
                    * size.x,
                RandomRange(random, 0.48f, 0.85f)
                    * size.z);

            float radiusX = RandomRange(
                random, minPoolWidth, maxPoolWidth)
                * 0.5f;

            float radiusZ = radiusX
                * RandomRange(random, 0.8f, 1.4f);

            float radius = Mathf.Max(radiusX, radiusZ);

            // Avoid the main lake.
            float u = centre.x / size.x;
            float v = centre.y / size.z;

            float expandedLength =
                lakeHalfLength *
                (1f + lakeBankWidth / lakeHalfWidth)
                + radius * 1.4f / size.x;

            float expandedWidth =
                lakeHalfWidth + lakeBankWidth
                + radius * 1.4f / size.z;

            float lakeX = (u - 0.5f) / expandedLength;

            float lakeZ =
                (v - GetLakeCentre(u)) / expandedWidth;

            if (lakeX * lakeX + lakeZ * lakeZ < 1f)
                continue;

            // Avoid the exit portal area.
            Vector2 exit = new Vector2(
                size.x * 0.5f, size.z * 0.92f);

            if (Vector2.Distance(centre, exit)
                < 14f + radius * 1.4f)
                continue;

            // Prefer valleys rather than dune summits.
            float height = GetSandHeight(centre);

            if (height > baseHeight + 3f)
                continue;

            // Avoid steep surrounding terrain.
            bool steep = false;

            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;

                Vector2 sample = centre
                    + new Vector2(
                        Mathf.Cos(angle),
                        Mathf.Sin(angle))
                    * radius * 1.4f;

                if (Mathf.Abs(
                    GetSandHeight(sample) - height) > 1.5f)
                {
                    steep = true;
                    break;
                }
            }

            if (steep)
                continue;

            bool overlaps = false;

            foreach (SludgePool existing in generatedPools)
            {
                float existingRadius = Mathf.Max(
                    existing.radiusX, existing.radiusZ);

                if (Vector2.Distance(
                    centre, existing.centre)
                    < (radius + existingRadius) * 1.4f + 3f)
                {
                    overlaps = true;
                    break;
                }
            }

            if (overlaps)
                continue;

            generatedPools.Add(new SludgePool
            {
                centre = centre,
                radiusX = radiusX,
                radiusZ = radiusZ,
                surfaceHeight = height - 0.75f
            });
        }
    }

    private void GenerateSludgeSurfaces(TerrainData data)
    {
        if (sludgeMaterial == null)
        {
            Debug.LogWarning("Assign the ToxicSludge material.");
            return;
        }

        // Remove previously generated sludge surfaces.
        Transform existing = desertTerrain.transform.Find(
            "GeneratedSludge");

        if (existing != null)
        {
            existing.gameObject.SetActive(false);

            if (Application.isPlaying)
                Destroy(existing.gameObject);
            else
                DestroyImmediate(existing.gameObject);
        }

        // Create a parent for all sludge surfaces.
        GameObject sludgeParent =
            new GameObject("GeneratedSludge");

        sludgeParent.transform.SetParent(
            desertTerrain.transform, false);

        // Calculate the main lake dimensions.
        float bankExpansion =
            1f + lakeBankWidth / lakeHalfWidth;

        float mainRadiusX =
            lakeHalfLength * data.size.x
            * bankExpansion * sludgeSurfaceExpansion;

        float mainRadiusZ =
            lakeHalfWidth * data.size.z
            * bankExpansion * sludgeSurfaceExpansion;

        Vector2 mainCentre = new Vector2(
            data.size.x * 0.5f,
            GetLakeCentre(0.5f) * data.size.z);

        // Generate the main sludge lake.
        CreateSludgeMesh(
            "MainSludgeLake",
            sludgeParent.transform,
            mainCentre,
            mainRadiusX,
            mainRadiusZ,
            sludgeSurfaceHeight,
            data.size,
            true);

        // Generate the secondary sludge pools.
        for (int i = 0; i < generatedPools.Count; i++)
        {
            SludgePool pool = generatedPools[i];

            CreateSludgeMesh(
                "SludgePool_" + (i + 1),
                sludgeParent.transform,
                pool.centre,
                pool.radiusX * 1.4f
                    * sludgeSurfaceExpansion,
                pool.radiusZ * 1.4f
                    * sludgeSurfaceExpansion,
                pool.surfaceHeight,
                data.size,
                false);
        }

        Debug.Log(
            "Sludge surfaces generated: "
            + (generatedPools.Count + 1));
    }

    private void CreateSludgeMesh(
    string objectName,
    Transform parent,
    Vector2 centre,
    float radiusX,
    float radiusZ,
    float surfaceHeight,
    Vector3 terrainSize,
    bool isMainLake)
    {
        int segments = Mathf.Max(3, sludgeMeshSegments);

        Vector3[] vertices =
            new Vector3[segments + 1];

        Vector2[] uv =
            new Vector2[segments + 1];

        int[] triangles =
            new int[segments * 3];

        // Centre vertex.
        vertices[0] = Vector3.zero;
        uv[0] = new Vector2(0.5f, 0.5f);

        // Generate vertices around the boundary.
        for (int i = 0; i < segments; i++)
        {
            float angle =
                i * Mathf.PI * 2f / segments;

            float x = Mathf.Cos(angle) * radiusX;
            float z = Mathf.Sin(angle) * radiusZ;

            // Follow the curved shape of the main lake.
            if (isMainLake)
            {
                float u =
                    (centre.x + x) / terrainSize.x;

                float curvedCentre =
                    GetLakeCentre(u) * terrainSize.z;

                z += curvedCentre - centre.y;
            }

            vertices[i + 1] =
                new Vector3(x, 0f, z);

            uv[i + 1] = new Vector2(
                x / (radiusX * 2f) + 0.5f,
                z / (radiusZ * 2f) + 0.5f);

            // Connect each boundary vertex to the centre.
            triangles[i * 3] = 0;

            triangles[i * 3 + 1] =
                ((i + 1) % segments) + 1;

            triangles[i * 3 + 2] = i + 1;
        }

        // Construct the mesh.
        Mesh mesh = new Mesh();
        mesh.name = objectName + "_Mesh";

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;

        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();

        // Create the sludge GameObject.
        GameObject sludge = new GameObject(objectName);

        sludge.transform.SetParent(parent, false);

        sludge.transform.localPosition = new Vector3(
            centre.x,
            surfaceHeight,
            centre.y);

        MeshFilter filter =
            sludge.AddComponent<MeshFilter>();

        filter.sharedMesh = mesh;

        MeshRenderer renderer =
            sludge.AddComponent<MeshRenderer>();

        renderer.sharedMaterial = sludgeMaterial;
    }
    private void PaintDesertTextures(TerrainData data)
    {
        // Ensure the required terrain layers exist.
        if (data.terrainLayers.Length != 2)
        {
            Debug.LogWarning(
                "Assign Sand and Black Sand terrain layers.");
            return;
        }

        int width = data.alphamapWidth;
        int height = data.alphamapHeight;

        float[,,] textures =
            new float[height, width, 2];

        float offset = seed * 0.013f;

        for (int z = 0; z < height; z++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1);
                float v = z / (float)(height - 1);

                Vector2 point = new Vector2(
                    u * data.size.x,
                    v * data.size.z);

                // Create irregular contamination edges.
                float noise = Mathf.PerlinNoise(
                    point.x * contaminationNoiseScale + offset,
                    point.y * contaminationNoiseScale + offset);

                float irregularity =
                    (noise * 2f - 1f)
                    * contaminationIrregularity;

                // Main sludge lake contamination.
                float lakeX =
                    (u - 0.5f) / lakeHalfLength;

                float lakeZ =
                    (v - GetLakeCentre(u)) / lakeHalfWidth;

                float lakeDistance = Mathf.Sqrt(
                    lakeX * lakeX + lakeZ * lakeZ);

                float lakeOuterEdge =
                    1f + lakeBankWidth / lakeHalfWidth
                    + lakeContaminationWidth;

                float contamination = 1f - Mathf.SmoothStep(
                    0f, 1f,
                    Mathf.InverseLerp(
                        1f,
                        lakeOuterEdge,
                        lakeDistance + irregularity));

                // Secondary sludge pool contamination.
                foreach (SludgePool pool in generatedPools)
                {
                    float dx =
                        (point.x - pool.centre.x)
                        / pool.radiusX;

                    float dz =
                        (point.y - pool.centre.y)
                        / pool.radiusZ;

                    float distance = Mathf.Sqrt(
                        dx * dx + dz * dz);

                    float poolContamination =
                        1f - Mathf.SmoothStep(
                            0f, 1f,
                            Mathf.InverseLerp(
                                0.9f,
                                1.4f + poolContaminationWidth,
                                distance + irregularity));

                    contamination = Mathf.Max(
                        contamination,
                        poolContamination);
                }

                contamination = Mathf.Clamp01(contamination);

                // Layer 0: Regular sand.
                textures[z, x, 0] = 1f - contamination;

                // Layer 1: Black sand.
                textures[z, x, 1] = contamination;
            }
        }

        data.SetAlphamaps(0, 0, textures);

        Debug.Log("Desert textures painted successfully.");
    }

    private float GetLakeCentre(float u)
    {
        return lakeCentre
            + Mathf.Sin(u * Mathf.PI * 3f)
                * lakeIrregularity
            + Mathf.Sin(u * Mathf.PI * 7f)
                * lakeIrregularity * 0.35f;
    }

    private float FlattenArea(
        Vector2 point,
        float currentHeight,
        Vector2 centre,
        float innerRadius,
        float outerRadius,
        float targetHeight)
    {
        float distance = Vector2.Distance(point, centre);

        float blend = Mathf.SmoothStep(
            0f, 1f,
            Mathf.InverseLerp(
                innerRadius, outerRadius, distance));

        return Mathf.Lerp(
            targetHeight, currentHeight, blend);
    }

    private float RandomRange(
        System.Random random, float min, float max)
    {
        return min
            + (float)random.NextDouble() * (max - min);
    }
}
