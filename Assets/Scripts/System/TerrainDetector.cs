using UnityEngine;
using UnityEngine.Tilemaps;

public class TerrainDetector : MonoBehaviour
{
    [SerializeField] private Tilemap tilemap;

    public TerrainType CurrentTerrain { get; private set; }

    private TerrainType previousTerrain;

    private void Update()
    {
        Vector3Int position =
            tilemap.WorldToCell(transform.position);

        TileBase tile = tilemap.GetTile(position);

        if (tile is TileData data)
        {
            CurrentTerrain = data.terrainType;
        }
        else
        {
            CurrentTerrain = TerrainType.Ground;
        }

        if (CurrentTerrain != previousTerrain)
        {
            if (CurrentTerrain == TerrainType.Water)
            {
                Debug.Log("player sedang berada di air");
            }

            previousTerrain = CurrentTerrain;
        }
    }
}
