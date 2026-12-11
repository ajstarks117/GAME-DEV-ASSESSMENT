using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

/// <summary>
/// Generates a cinematic background map using Perlin Noise.
/// Respects the existing Gameplay Map by leaving a "Safe Zone" around it.
/// Usage: Attach to an empty object, assign references, right-click component -> "Generate Map".
/// </summary>
public class CinematicMapGenerator : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The NEW Tilemap where the background/cave will be drawn.")]
    public Tilemap targetTilemap;

    [Tooltip("The EXISTING Level Tilemap (Ground). Used to calculate safe zones.")]
    public Tilemap gameplayTilemap;

    [Tooltip("The Tile asset to fill the background with.")]
    public TileBase fillTile;

    [Header("Generation Settings")]
    [Tooltip("Width of the generated area (centered on 0,0).")]
    public int mapWidth = 200;
    
    [Tooltip("Height of the generated area.")]
    public int mapHeight = 100;

    [Tooltip("Scale of the noise. Smaller = larger chunks. Try 0.1 to 0.2.")]
    public float noiseScale = 0.15f;

    [Tooltip("Threshold for placing a tile. Higher = more empty space. Try 0.4 to 0.6.")]
    [Range(0f, 1f)]
    public float fillThreshold = 0.5f;

    [Tooltip("Offset for Perlin Noise to get different random seeds.")]
    public Vector2 noiseOffset;

    [Header("Randomness")]
    [Tooltip("If true, a new random seed is picked every time you click Generate.")]
    public bool randomizeOnGenerate = true;

    [Tooltip("How much to fade the noise at the edges to make it look organic (0 = square, 1 = fade to nothing).")]
    [Range(0f, 1f)]
    public float edgeFadeStrength = 0.5f;

    [Header("Safety")]
    [Tooltip("Number of tiles to leave empty around any existing gameplay tile.")]
    public int safeZonePadding = 3;

    [ContextMenu("Generate Map")]
    public void GenerateMap()
    {
        if (targetTilemap == null || gameplayTilemap == null || fillTile == null)
        {
            Debug.LogError("CinematicMapGenerator: Missing references!");
            return;
        }

        if (randomizeOnGenerate)
        {
            noiseOffset = new Vector2(Random.Range(-10000f, 10000f), Random.Range(-10000f, 10000f));
        }

        Debug.Log("CinematicMapGenerator: Starting generation...");
        targetTilemap.ClearAllTiles();

        // 1. Calculate Safe Zones (Positions to SKIP)
        HashSet<Vector3Int> safeSpots = new HashSet<Vector3Int>();
        
        // Optimisation: Only scan the bounds of the gameplay map
        gameplayTilemap.CompressBounds();
        BoundsInt bounds = gameplayTilemap.cellBounds;

        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);

                // If this is a gameplay block...
                if (gameplayTilemap.HasTile(pos))
                {
                    // Mark it and its neighbors as SAFE (Do not fill)
                    for (int dx = -safeZonePadding; dx <= safeZonePadding; dx++)
                    {
                        for (int dy = -safeZonePadding; dy <= safeZonePadding; dy++)
                        {
                            safeSpots.Add(new Vector3Int(x + dx, y + dy, 0));
                        }
                    }
                }
            }
        }

        Debug.Log($"CinematicMapGenerator: Found {safeSpots.Count} safe spots to avoid.");

        // 2. Generate Noise Map
        int startX = -(mapWidth / 2);
        int endX = (mapWidth / 2);
        int startY = -(mapHeight / 2);
        int endY = (mapHeight / 2);

        int tilesPlaced = 0;
        
        // Use consistent center for distance calc
        Vector2 center = new Vector2(0, 0); 
        float maxDist = Mathf.Sqrt((mapWidth/2f)*(mapWidth/2f) + (mapHeight/2f)*(mapHeight/2f));

        for (int x = startX; x < endX; x++)
        {
            for (int y = startY; y < endY; y++)
            {
                Vector3Int currentPos = new Vector3Int(x, y, 0);

                // SKIP if this spot is in the Safe Zone
                if (safeSpots.Contains(currentPos))
                    continue;

                // Sample Perlin Noise
                float xCoord = (float)x * noiseScale + noiseOffset.x;
                float yCoord = (float)y * noiseScale + noiseOffset.y;
                float sample = Mathf.PerlinNoise(xCoord, yCoord);
                
                // ORGANIZE EDGES: Fade out noise probability based on distance from center
                if (edgeFadeStrength > 0)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float normalizedDist = dist / maxDist; // 0 at center, 1 at corner
                    // Penalize sample value as we get further out
                    sample -= (normalizedDist * edgeFadeStrength);
                }

                // Place tile if noise is above threshold
                if (sample > fillThreshold)
                {
                    targetTilemap.SetTile(currentPos, fillTile);
                    tilesPlaced++;
                }
            }
        }

        Debug.Log($"CinematicMapGenerator: Complete! Placed {tilesPlaced} tiles.");
    }

    [ContextMenu("Clear Map")]
    public void ClearMap()
    {
        if (targetTilemap != null)
        {
            targetTilemap.ClearAllTiles();
            Debug.Log("CinematicMapGenerator: Map Cleared.");
        }
    }
}
