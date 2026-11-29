using UnityEngine;
using UnityEngine.Tilemaps;

public class TerrainDetector : MonoBehaviour
{
    [SerializeField] private Tilemap tilemap;

    public Transform target;

    public TerrainType CurrentTerrain { get; private set; }
    public bool IsInWater => CurrentTerrain == TerrainType.Water;

    private TerrainType previousTerrain;

    private void Update()
    {
        if (tilemap == null)
            return;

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
            if (IsInWater)
            {
                Debug.Log("player sedang berada di air");
            }

            previousTerrain = CurrentTerrain;
        }
    }
}
