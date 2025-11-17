using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds arena geometry for an encounter:
/// side walls, kill zones, hazards, platforms.
/// </summary>
public class ArenaBuilder : MonoBehaviour
{
    [Header("Config")]
    public ArenaConfig config;

    [Header("Roots")]
    public Transform boundariesRoot;
    public Transform hazardsRoot;
    public Transform platformsRoot;

    [Header("Prefabs")]
    public GameObject sideWallPrefab;
    public GameObject killZonePrefab;
    public GameObject hazardPrefab;
    public GameObject platformPrefab;

    private GameObject _leftWall;
    private GameObject _rightWall;
    private GameObject _topKillZone;
    private GameObject _bottomKillZone;

    private readonly List<GameObject> _spawnedHazards = new();
    private readonly List<GameObject> _spawnedPlatforms = new();

    private Vector3 _arenaCenter;
    private float _arenaWidth;

    public void BuildArena(Vector3 center, Transform fighterA, Transform fighterB)
    {
        if (config == null)
        {
            Debug.LogError("[ArenaBuilder] No ArenaConfig assigned!", this);
            return;
        }

        _arenaCenter = center;

        float fighterDistX = Mathf.Abs(fighterA.position.x - fighterB.position.x);
        _arenaWidth = Mathf.Max(config.minWidth, fighterDistX + config.horizontalPadding * 2f);

        BuildBoundaries();
        SpawnHazardsAndPlatforms();
    }

    public void ClearArena()
    {
        DestroySafe(_leftWall); _leftWall = null;
        DestroySafe(_rightWall); _rightWall = null;
        DestroySafe(_topKillZone); _topKillZone = null;
        DestroySafe(_bottomKillZone); _bottomKillZone = null;

        foreach (var h in _spawnedHazards) DestroySafe(h);
        foreach (var p in _spawnedPlatforms) DestroySafe(p);
        _spawnedHazards.Clear();
        _spawnedPlatforms.Clear();
    }

    private void BuildBoundaries()
    {
        float halfWidth = _arenaWidth * 0.5f;

        // LEFT WALL
        Vector3 leftPos = new(
            _arenaCenter.x - halfWidth - config.wallThickness * 0.5f,
            config.floorY + config.wallHeight * 0.5f,
            _arenaCenter.z
        );
        _leftWall = CreateOrReuse(_leftWall, "LeftWall", sideWallPrefab, boundariesRoot, leftPos);
        ConfigureWallCollider(_leftWall, config.wallThickness, config.wallHeight);

        // RIGHT WALL
        Vector3 rightPos = new(
            _arenaCenter.x + halfWidth + config.wallThickness * 0.5f,
            config.floorY + config.wallHeight * 0.5f,
            _arenaCenter.z
        );
        _rightWall = CreateOrReuse(_rightWall, "RightWall", sideWallPrefab, boundariesRoot, rightPos);
        ConfigureWallCollider(_rightWall, config.wallThickness, config.wallHeight);

        // TOP KILL ZONE
        Vector3 topPos = new(
            _arenaCenter.x,
            config.floorY + config.topKillZoneOffset,
            _arenaCenter.z
        );
        _topKillZone = CreateOrReuse(_topKillZone, "TopKillZone", killZonePrefab, boundariesRoot, topPos);
        ConfigureKillZoneCollider(_topKillZone, _arenaWidth, config.killZoneThickness);

        // BOTTOM KILL ZONE
        Vector3 bottomPos = new(
            _arenaCenter.x,
            config.floorY - config.bottomKillZoneOffset,
            _arenaCenter.z
        );
        _bottomKillZone = CreateOrReuse(_bottomKillZone, "BottomKillZone", killZonePrefab, boundariesRoot, bottomPos);
        ConfigureKillZoneCollider(_bottomKillZone, _arenaWidth, config.killZoneThickness);
    }

    private void SpawnHazardsAndPlatforms()
    {
        foreach (var h in _spawnedHazards) DestroySafe(h);
        foreach (var p in _spawnedPlatforms) DestroySafe(p);
        _spawnedHazards.Clear();
        _spawnedPlatforms.Clear();

        if (hazardPrefab != null)
        {
            for (int i = 0; i < config.hazardsPerEncounter; i++)
            {
                Vector3 pos = GetRandomSpawnPosition();
                var hazard = Instantiate(hazardPrefab, pos, Quaternion.identity,
                    hazardsRoot != null ? hazardsRoot : transform);
                hazard.name = $"Hazard_{i + 1}";
                _spawnedHazards.Add(hazard);
            }
        }

        if (platformPrefab != null)
        {
            for (int i = 0; i < config.platformsPerEncounter; i++)
            {
                Vector3 pos = GetRandomSpawnPosition();
                var platform = Instantiate(platformPrefab, pos, Quaternion.identity,
                    platformsRoot != null ? platformsRoot : transform);
                platform.name = $"Platform_{i + 1}";
                _spawnedPlatforms.Add(platform);
            }
        }
    }

    private GameObject CreateOrReuse(GameObject existing, string name, GameObject prefab, Transform parent, Vector3 position)
    {
        if (existing == null)
        {
            existing = prefab != null
                ? Instantiate(prefab, position, Quaternion.identity, parent)
                : new GameObject(name);

            existing.name = name;
        }

        existing.transform.SetPositionAndRotation(position, Quaternion.identity);
        if (parent != null)
            existing.transform.SetParent(parent, true);

        return existing;
    }

    private void ConfigureWallCollider(GameObject wall, float thickness, float height)
    {
        if (wall == null) return;

        var box = wall.GetComponent<BoxCollider>();
        if (box != null)
        {
            box.size = new Vector3(thickness, height, 1f);
            box.center = Vector3.zero;
            return;
        }

        var box2D = wall.GetComponent<BoxCollider2D>();
        if (box2D != null)
        {
            box2D.size = new Vector2(thickness, height);
            box2D.offset = Vector2.zero;
        }
    }

    private void ConfigureKillZoneCollider(GameObject killZone, float width, float thickness)
    {
        if (killZone == null) return;

        var box = killZone.GetComponent<BoxCollider>();
        if (box != null)
        {
            box.size = new Vector3(width, thickness, 1f);
            box.center = Vector3.zero;
            box.isTrigger = true;
            return;
        }

        var box2D = killZone.GetComponent<BoxCollider2D>();
        if (box2D != null)
        {
            box2D.size = new Vector2(width, thickness);
            box2D.offset = Vector2.zero;
            box2D.isTrigger = true;
        }
    }

    private Vector3 GetRandomSpawnPosition()
    {
        float halfWidth = _arenaWidth * 0.5f;
        float x = Random.Range(
            _arenaCenter.x - Mathf.Min(config.spawnHorizontalRange, halfWidth),
            _arenaCenter.x + Mathf.Min(config.spawnHorizontalRange, halfWidth)
        );

        float y = config.floorY + Random.Range(config.spawnHeightRange.x, config.spawnHeightRange.y);
        float z = _arenaCenter.z;

        return new Vector3(x, y, z);
    }

    private void DestroySafe(GameObject go)
    {
        if (go != null) Destroy(go);
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null || !config.drawGizmos) return;

        Gizmos.color = config.arenaBoundsColor;

        float halfWidth = _arenaWidth > 0f ? _arenaWidth * 0.5f : config.minWidth * 0.5f;
        Vector3 center = _arenaCenter == Vector3.zero ? transform.position : _arenaCenter;
        Vector3 size = new(halfWidth * 2f, config.wallHeight, 1f);

        Gizmos.DrawCube(
            new Vector3(center.x, config.floorY + config.wallHeight * 0.5f, center.z),
            size
        );
    }
}
