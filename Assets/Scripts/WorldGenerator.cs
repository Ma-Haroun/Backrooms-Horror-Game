using System.Collections.Generic;
using UnityEngine;

public class WorldGenerator : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject floorPrefab;
    public GameObject ceilingPrefab;
    public GameObject wallPrefab;
    public GameObject doorwayPrefab;
    public GameObject pillarPrefab;
    public GameObject cornerPostPrefab;   // your Pillar prefab again
    public GameObject lightFixturePrefab;

    [Header("World")]
    public int seed = 12345;
    public bool randomizeSeed = false;    // tick for a new map every game
    public Transform player;              // optional, found by the Player tag if empty

    [Header("Chunks")]
    public int chunkCells = 8;            // cells per chunk side (8 = 32 m)
    public int loadRadius = 1;            // 1 = 3x3 chunks, 2 = 5x5 chunks

    [Header("Base chances")]
    [Range(0f, 1f)] public float wallChance = 0.12f;
    [Range(0f, 1f)] public float doorwayChance = 0.05f;
    [Range(0f, 1f)] public float pillarChance = 0.03f;

    [Header("Density variation")]
    public float noiseScale = 0.04f;
    public float openMultiplier = 0.2f;
    public float denseMultiplier = 2.5f;

    [Header("Corner posts")]
    public float cornerPostWidth = 0.2f;

    [Header("Cleanup")]
    public bool removeIsolated = true;

    [Header("Lights")]
    public int lightSpacing = 2;
    [Range(0f, 1f)] public float flickerChance = 0.15f;

    const float CellSize = 4f;
    float noiseOffsetX, noiseOffsetZ;

    readonly Dictionary<Vector2Int, GameObject> chunks = new Dictionary<Vector2Int, GameObject>();
    readonly Queue<Vector2Int> pending = new Queue<Vector2Int>();
    readonly HashSet<Vector2Int> queued = new HashSet<Vector2Int>();
    Vector2Int currentChunk = new Vector2Int(int.MinValue, int.MinValue);

    void Awake()
    {
        if (randomizeSeed) seed = Random.Range(1, 1000000);
        Debug.Log("World seed: " + seed);
    }

    void Start()
    {
        noiseOffsetX = Hash01(0, 0, 100) * 1000f;
        noiseOffsetZ = Hash01(0, 0, 101) * 1000f;

        FindPlayer();
        currentChunk = ChunkOf(player != null ? player.position : Vector3.zero);

        // first load: build everything around the player right away
        for (int dx = -loadRadius; dx <= loadRadius; dx++)
            for (int dz = -loadRadius; dz <= loadRadius; dz++)
                BuildChunk(new Vector2Int(currentChunk.x + dx, currentChunk.y + dz));
    }

    void Update()
    {
        if (player == null) { FindPlayer(); if (player == null) return; }

        Vector2Int c = ChunkOf(player.position);
        if (c != currentChunk)
        {
            currentChunk = c;
            RefreshChunks();
        }

        // build at most one chunk per frame
        if (pending.Count > 0)
        {
            Vector2Int next = pending.Dequeue();
            queued.Remove(next);
            if (!chunks.ContainsKey(next) && Distance(next) <= loadRadius)
                BuildChunk(next);
        }
    }

    // ---------- chunk management ----------

    void FindPlayer()
    {
        if (player != null) return;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    Vector2Int ChunkOf(Vector3 pos)
    {
        int cellX = Mathf.RoundToInt(pos.x / CellSize);
        int cellZ = Mathf.RoundToInt(pos.z / CellSize);
        return new Vector2Int(
            Mathf.FloorToInt((float)cellX / chunkCells),
            Mathf.FloorToInt((float)cellZ / chunkCells));
    }

    int Distance(Vector2Int c)
    {
        return Mathf.Max(Mathf.Abs(c.x - currentChunk.x), Mathf.Abs(c.y - currentChunk.y));
    }

    void RefreshChunks()
    {
        // queue missing chunks, nearest first
        List<Vector2Int> wanted = new List<Vector2Int>();
        for (int dx = -loadRadius; dx <= loadRadius; dx++)
            for (int dz = -loadRadius; dz <= loadRadius; dz++)
            {
                Vector2Int c = new Vector2Int(currentChunk.x + dx, currentChunk.y + dz);
                if (!chunks.ContainsKey(c) && !queued.Contains(c)) wanted.Add(c);
            }
        wanted.Sort((a, b) => (a - currentChunk).sqrMagnitude.CompareTo((b - currentChunk).sqrMagnitude));
        foreach (Vector2Int c in wanted)
        {
            pending.Enqueue(c);
            queued.Add(c);
        }

        // destroy chunks that are too far (one extra ring of margin, so walking
        // back and forth over a border doesn't rebuild chunks constantly)
        List<Vector2Int> toRemove = new List<Vector2Int>();
        foreach (var pair in chunks)
            if (Distance(pair.Key) > loadRadius + 1) toRemove.Add(pair.Key);

        foreach (Vector2Int c in toRemove)
        {
            Destroy(chunks[c]);
            chunks.Remove(c);
        }
    }

    void BuildChunk(Vector2Int c)
    {
        GameObject chunk = new GameObject("Chunk " + c.x + "," + c.y);
        chunk.transform.SetParent(transform, false);

        for (int x = c.x * chunkCells; x < (c.x + 1) * chunkCells; x++)
            for (int z = c.y * chunkCells; z < (c.y + 1) * chunkCells; z++)
                SpawnCell(x, z, chunk.transform);

        chunks[c] = chunk;
    }

    // ---------- cells ----------

    void SpawnCell(int x, int z, Transform parent)
    {
        Vector3 center = new Vector3(x * CellSize, 0f, z * CellSize);

        Instantiate(floorPrefab, center, Quaternion.identity, parent);

        if (ceilingPrefab != null)
            Instantiate(ceilingPrefab, center + new Vector3(0f, 3.1f, 0f), Quaternion.identity, parent);

        int spacing = Mathf.Max(1, lightSpacing);
        bool hasLight = lightFixturePrefab != null && Mod(x, spacing) == 0 && Mod(z, spacing) == 0;

        if (hasLight)
        {
            GameObject fixture = Instantiate(lightFixturePrefab, center + new Vector3(0f, 3f, 0f), Quaternion.identity, parent);
            FlickeringLight flicker = fixture.GetComponentInChildren<FlickeringLight>();
            if (flicker != null) flicker.flickers = Hash01(x, z, 3) < flickerChance;
        }

        if (!hasLight && pillarPrefab != null && Hash01(x, z, 2) < pillarChance)
            Instantiate(pillarPrefab, center, Quaternion.identity, parent);

        // north edge (side 0) and east edge (side 1)
        SpawnEdge(x, z, 0, center + new Vector3(0f, 0f, 2f), Quaternion.identity, parent);
        SpawnEdge(x, z, 1, center + new Vector3(2f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), parent);

        // corner post at this cell's north-east corner, if any wall touches it
        bool wallTouches =
            EdgeType(x, z, 0) != 0 ||
            EdgeType(x + 1, z, 0) != 0 ||
            EdgeType(x, z, 1) != 0 ||
            EdgeType(x, z + 1, 1) != 0;

        if (wallTouches && cornerPostPrefab != null)
        {
            Vector3 corner = center + new Vector3(2f, 0f, 2f);
            GameObject post = Instantiate(cornerPostPrefab, corner, Quaternion.identity, parent);
            float s = cornerPostWidth / 0.6f;
            post.transform.localScale = new Vector3(s, 1f, s);
        }
    }

    void SpawnEdge(int x, int z, int side, Vector3 position, Quaternion rotation, Transform parent)
    {
        int type = EdgeType(x, z, side);
        if (type == 1) Instantiate(wallPrefab, position, rotation, parent);
        else if (type == 2) Instantiate(doorwayPrefab, position, rotation, parent);
    }

    // ---------- edge decisions (unchanged) ----------

    // 0 = open, 1 = wall, 2 = doorway
    int RawEdgeType(int x, int z, int side)
    {
        Vector3 pos = side == 0
            ? new Vector3(x * CellSize, 0f, z * CellSize + 2f)
            : new Vector3(x * CellSize + 2f, 0f, z * CellSize);

        float mult = DensityAt(pos.x, pos.z);
        float wc = wallChance * mult;
        float dc = doorwayChance * mult;

        float r = Hash01(x, z, side);
        if (r < wc) return 1;
        if (r < wc + dc) return 2;
        return 0;
    }

    bool Solid(int x, int z, int side)
    {
        return RawEdgeType(x, z, side) != 0;
    }

    int EdgeType(int x, int z, int side)
    {
        int t = RawEdgeType(x, z, side);
        if (t == 0 || !removeIsolated) return t;

        bool connected;
        if (side == 0)
        {
            connected =
                Solid(x + 1, z, 0) || Solid(x, z, 1) || Solid(x, z + 1, 1) ||
                Solid(x - 1, z, 0) || Solid(x - 1, z, 1) || Solid(x - 1, z + 1, 1);
        }
        else
        {
            connected =
                Solid(x, z, 0) || Solid(x + 1, z, 0) || Solid(x, z + 1, 1) ||
                Solid(x, z - 1, 0) || Solid(x + 1, z - 1, 0) || Solid(x, z - 1, 1);
        }

        return connected ? t : 0;
    }

    float DensityAt(float wx, float wz)
    {
        float n = Mathf.PerlinNoise(noiseOffsetX + wx * noiseScale,
                                    noiseOffsetZ + wz * noiseScale);
        float t = Mathf.InverseLerp(0.3f, 0.7f, n);
        return Mathf.Lerp(openMultiplier, denseMultiplier, t);
    }

    // ---------- helpers ----------

    int Mod(int a, int n)
    {
        return ((a % n) + n) % n;
    }

    float Hash01(int x, int z, int side)
    {
        unchecked
        {
            uint h = (uint)seed;
            h = h * 374761393u + (uint)x * 668265263u;
            h = (h ^ (h >> 13)) * 1274126177u + (uint)z * 2246822519u;
            h = (h ^ (h >> 13)) * 3266489917u + (uint)side * 668265263u;
            h ^= h >> 16;
            h *= 2654435761u;
            h ^= h >> 15;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }
}