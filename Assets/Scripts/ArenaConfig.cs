using UnityEngine;

[CreateAssetMenu(menuName = "Combat/Arena Config", fileName = "ArenaConfig")]
public class ArenaConfig : ScriptableObject
{
    [Header("Arena Size")]
    public float minWidth = 12f;
    public float horizontalPadding = 2f;
    public float wallHeight = 8f;
    public float wallThickness = 0.5f;
    public float floorY = 0f;

    [Header("Kill Zones")]
    public float topKillZoneOffset = 6f;
    public float bottomKillZoneOffset = 8f;
    public float killZoneThickness = 1f;

    [Header("Hazards & Platforms")]
    public int hazardsPerEncounter = 2;
    public int platformsPerEncounter = 1;
    public float spawnHorizontalRange = 4f;
    public Vector2 spawnHeightRange = new Vector2(1f, 4f);

    [Header("Debug")]
    public bool drawGizmos = true;
    public Color arenaBoundsColor = new Color(0.3f, 0.8f, 1f, 0.25f);
}